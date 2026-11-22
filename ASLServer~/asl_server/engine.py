"""Per-connection frame pipeline. Only the detector of the active mode runs.
Alphabet: Hands on the selfie frame (as D:\\Do_An\\src\\demo.py) -> alphabet_v2 features/ensemble;
Words reproduces D:\\Do_An\\words_v4\\infer\\realtime_words.py."""
import time

import cv2
import mediapipe as mp
import numpy as np

from .alphabet_v2 import game_points
from .resources import resource_path
from .segmenting import LOWER_FRAMES, FrameRateMeter, GameSegmenter
from .words_v4.features import raw_to_feats
from .words_v4.layout import to_layout
from .words_v4.parallel_landmarks import ParallelLandmarker

MODES = ("alphabet", "words")
TOP_K = 3
# While a sign is being recorded, score the frames so far every this many frames (from min_frames on),
# so the game can accept a word before the segment ends. ~18 ms per score.
EARLY_EVERY = 4
# Alphabet probabilities are smoothed over frames: p = (1 - a) * previous + a * current, reset when the hand
# leaves. Stops the label flickering between look-alike letters, which would break Unity's 0.4 s hold.
ALPHABET_SMOOTHING = 0.6
# Print a timing summary every this many frames (shows up as [ASLServer] lines in the Unity Console).
STATS_EVERY = 100
# words_v4/config.yaml extract.holistic: the settings the training landmarks were extracted with.
HOLISTIC_CONFIG = {"model_complexity": 1, "refine_face_landmarks": False, "static_image_mode": False}
# Words landmarks: "parallel" = hand / pose / face Tasks landmarkers on 3 threads (~36 ms per 640x480 frame vs
# ~49 ms for Holistic, which runs its models one after another); "holistic" = the original extractor.
WORDS_DETECTOR = "parallel"


def _xy(landmarks, mirror=False):
    """Display points for Unity: normalized, origin top-left, on the mirrored (selfie) frame."""
    return [[round(1.0 - lm.x if mirror else lm.x, 4), round(lm.y, 4)] for lm in landmarks.landmark]


def _xy_array(points, mirror=False):
    """_xy for an (n, 3) array of normalized landmarks."""
    return [[round(1.0 - float(x) if mirror else float(x), 4), round(float(y), 4)] for x, y in points[:, :2]]


def _result(mode, label, confidence, hand_present, buffer_fill, hands, pose):
    return {
        "mode": mode,
        "label": label,
        "confidence": round(float(confidence), 4),
        "hand_present": hand_present,
        "buffer_fill": buffer_fill,
        "hands": hands,
        "pose": pose,
    }


class Detectors:
    """The MediaPipe detectors of both modes. Creating one (and its first frame) takes a while, so the
    server makes and warms both before it reports ready; otherwise the first switch to the other mode
    stalls in the middle of a fight."""

    def __init__(self, words_detector=WORDS_DETECTOR):
        self.words_detector = words_detector
        self._hands = None
        self._holistic = None
        self._parallel = None

    @property
    def hands(self):
        if self._hands is None:
            self._hands = mp.solutions.hands.Hands(max_num_hands=1, min_detection_confidence=0.5)
        return self._hands

    @property
    def holistic(self):
        if self._holistic is None:
            self._holistic = mp.solutions.holistic.Holistic(**HOLISTIC_CONFIG)
        return self._holistic

    @property
    def parallel(self):
        if self._parallel is None:
            self._parallel = ParallelLandmarker("full", task_dir=resource_path("models", "mp_tasks"))
        return self._parallel

    def warm_up(self):
        """Creates both detectors and runs one blank frame through each; returns the seconds it took."""
        start = time.perf_counter()
        blank = np.zeros((480, 640, 3), dtype=np.uint8)
        self.hands.process(blank)
        if self.words_detector == "parallel":
            self.parallel.process(blank)
        else:
            self.holistic.process(blank)
        return time.perf_counter() - start

    def close(self):
        for detector in (self._hands, self._holistic, self._parallel):
            if detector is not None:
                detector.close()
        self._hands = self._holistic = self._parallel = None


class AslSession:
    def __init__(self, models, lower_frames=LOWER_FRAMES, early_every=EARLY_EVERY, detectors=None,
                 adapt_to_fps=True):
        """lower_frames=None, early_every=None and adapt_to_fps=False reproduce realtime_words.py exactly.
        detectors: shared, already warmed detectors (the server's); the session then does not close them.
        adapt_to_fps: rescale the segmenter's frame counts to the measured frame rate (see segmenting.py)."""
        self._models = models
        self._mode = "alphabet"
        self._segmenter = GameSegmenter(lower_frames=lower_frames)
        self._early_every = early_every
        self._adapt_to_fps = adapt_to_fps
        self._meter = FrameRateMeter()
        self._segment_id = 0
        self._was_active = False
        self._alphabet_probs = None
        self._timing = {}
        self._stats = []
        self._last_end = None
        self._owns_detectors = detectors is None
        self._detectors = detectors if detectors is not None else Detectors()

    @property
    def mode(self):
        return self._mode

    def set_mode(self, mode):
        if mode not in MODES:
            raise ValueError(f"unknown mode: {mode}")
        self._mode = mode
        self._segmenter.reset()
        self._meter = FrameRateMeter()   # the other mode's detector runs at another rate
        self._was_active = False
        self._alphabet_probs = None

    def process_jpeg(self, data):
        start = time.perf_counter()
        frame = cv2.imdecode(np.frombuffer(data, dtype=np.uint8), cv2.IMREAD_COLOR)
        if frame is None:
            raise ValueError("invalid JPEG frame")
        self._timing["decode"] = (time.perf_counter() - start) * 1000.0
        return self.process_bgr(frame)

    def process_bgr(self, frame):
        start = time.perf_counter()
        self._track_frame(start)
        if self._mode == "alphabet":
            # demo.py processes the mirrored (selfie) frame
            result = self._process_alphabet(cv2.cvtColor(cv2.flip(frame, 1), cv2.COLOR_BGR2RGB))
        else:
            # words_v4 was trained on, and realtime_words.py feeds, the original (unmirrored) frame
            result = self._process_words(cv2.cvtColor(frame, cv2.COLOR_BGR2RGB))
        end = time.perf_counter()
        result["latency_ms"] = round((end - start) * 1000.0, 1)
        self._record_stats(frame.shape, start, end)
        return result

    def _track_frame(self, t):
        self._meter.tick(t)
        if self._adapt_to_fps:
            self._segmenter.set_fps(self._meter.fps)

    def _record_stats(self, shape, start, end):
        t = self._timing
        idle = (start - self._last_end) * 1000.0 if self._last_end is not None else np.nan
        self._last_end = end
        self._stats.append((t.pop("decode", np.nan), t.pop("detector", np.nan), (end - start) * 1000.0, idle))
        if len(self._stats) < STATS_EVERY:
            return
        decode, detector, total, idle = np.nanmedian(np.array(self._stats, dtype=float), axis=0)
        self._stats.clear()
        # idle = time between finishing a frame and starting the next one (Unity encode + send + wait).
        fps = self._meter.fps
        line = (f"[stats] {self._mode} {shape[1]}x{shape[0]}, median of {STATS_EVERY} frames: decode {decode:.1f} ms, "
                f"mediapipe {detector:.1f} ms, total {total:.1f} ms, idle between frames {idle:.1f} ms, "
                f"stream {fps or 0:.1f} fps")
        if self._mode == "words":
            seg = self._segmenter
            line += (f", segmenter rise/lost/still/min/lower = {seg.rise_frames}/{seg.lost_frames}/"
                     f"{seg.still_frames}/{seg.min_frames}/{seg.lower_frames} frames")
        print(line, flush=True)

    def _process_alphabet(self, rgb):
        hands = self._detectors.hands
        t = time.perf_counter()
        res = hands.process(rgb)
        self._timing["detector"] = (time.perf_counter() - t) * 1000.0
        if not res.multi_hand_landmarks:
            # No hand -> 'nothing' directly, without running the model (as in demo.py)
            self._alphabet_probs = None
            return _result("alphabet", "nothing", 1.0, False, 0, [], None)

        hand = res.multi_hand_landmarks[0]
        h, w = rgb.shape[:2]
        pts = game_points(np.array([[lm.x, lm.y, lm.z] for lm in hand.landmark]),
                          res.multi_handedness[0].classification[0].label == "Left", (w, h))
        probs = self._models.predict_alphabet(pts)
        if self._alphabet_probs is not None:
            probs = (1.0 - ALPHABET_SMOOTHING) * self._alphabet_probs + ALPHABET_SMOOTHING * probs
        self._alphabet_probs = probs
        idx = int(np.argmax(probs))
        return _result("alphabet", self._models.alphabet_labels[idx], probs[idx],
                       True, 0, [_xy(hand)], None)

    def _process_words(self, rgb):
        if self._detectors.words_detector == "parallel":
            lm = self._detectors.parallel
            t = time.perf_counter()
            pts, hip_y = lm.process(rgb)
            self._timing["detector"] = (time.perf_counter() - t) * 1000.0
            hands = [_xy_array(h, mirror=True) for h in lm.last_hands]
            pose = _xy_array(lm.last_pose, mirror=True) if lm.last_pose is not None else None
            return self._words_step(pts, hip_y, hands, pose)
        holistic = self._detectors.holistic
        t = time.perf_counter()
        res = holistic.process(rgb)
        self._timing["detector"] = (time.perf_counter() - t) * 1000.0
        # Pixel coordinates of this frame (the realtime script resizes to 640x360 first; Unity sends the
        # camera's own aspect, which keeps the geometry undistorted).
        h, w = rgb.shape[:2]
        pts, hip_y = to_layout(res, w, h)
        hands = [_xy(lm, mirror=True) for lm in (res.left_hand_landmarks, res.right_hand_landmarks) if lm]
        pose = _xy(res.pose_landmarks, mirror=True) if res.pose_landmarks else None
        return self._words_step(pts, hip_y, hands, pose)

    def _words_step(self, pts, hip_y, hands, pose):
        """One frame through the segmenter; runs the ensemble when a segment ends, and early on the
        frames recorded so far every EARLY_EVERY frames (word["partial"] = True)."""
        seg = self._segmenter
        segment = seg.push(pts, hip_y)
        active = seg.state == "ACTIVE"
        if active and not self._was_active:
            self._segment_id += 1
        self._was_active = active

        word = None
        if segment is not None:
            word = self._score(segment, partial=False)
        elif active and self._early_every and len(seg.frames) >= seg.min_frames                 and (len(seg.frames) - seg.min_frames) % self._early_every == 0 and seg.motion >= seg.min_motion:
            word = self._score(np.stack(seg.frames), partial=True)
        label, confidence = (word["top"][0][0], word["top"][0][1]) if word else (None, 0.0)
        result = _result("words", label, confidence, bool(hands),
                         len(self._segmenter.frames) if active else 0, hands, pose)
        result["segment_active"] = active
        result["word"] = word
        return result

    def _score(self, frames, partial):
        # No resampling to 30 fps: realtime_words.py found it lowers confidence on real webcam clips.
        logits = self._models.predict_words(raw_to_feats(frames, None))
        probs = np.exp(logits - logits.max())
        probs /= probs.sum()
        top = np.argsort(-probs)[:TOP_K]
        labels = self._models.words_labels
        return {"logits": [round(float(v), 5) for v in logits],
                "top": [[labels[i], round(float(probs[i]), 4)] for i in top],
                "frames": int(len(frames)),
                "partial": partial,
                "segment": self._segment_id}

    def close(self):
        if self._owns_detectors:
            self._detectors.close()
