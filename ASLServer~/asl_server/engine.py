"""Per-connection frame pipeline. Reproduces D:\\Do_An\\src\\demo.py exactly,
except that only the detector of the active mode runs."""
import time
from collections import deque

import cv2
import mediapipe as mp
import numpy as np

from .features import (HAND_COUNT, POSE_COUNT, SEQUENCE_LENGTH,
                       build_word_frame, normalize_alphabet_hand)

MODES = ("alphabet", "words")


def _points(landmarks, count):
    if landmarks is None:
        return np.zeros((count, 3), dtype=np.float32)
    return np.array([[lm.x, lm.y, lm.z] for lm in landmarks.landmark], dtype=np.float32)


def _xy(landmarks):
    return [[round(lm.x, 4), round(lm.y, 4)] for lm in landmarks.landmark]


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


class AslSession:
    def __init__(self, models):
        self._models = models
        self._mode = "alphabet"
        self._buffer = deque(maxlen=SEQUENCE_LENGTH)
        self._hands = None
        self._holistic = None

    @property
    def mode(self):
        return self._mode

    def set_mode(self, mode):
        if mode not in MODES:
            raise ValueError(f"unknown mode: {mode}")
        self._mode = mode
        self._buffer.clear()

    def process_jpeg(self, data):
        frame = cv2.imdecode(np.frombuffer(data, dtype=np.uint8), cv2.IMREAD_COLOR)
        if frame is None:
            raise ValueError("invalid JPEG frame")
        return self.process_bgr(frame)

    def process_bgr(self, frame):
        start = time.perf_counter()
        frame = cv2.flip(frame, 1)  # demo.py processes the mirrored (selfie) frame
        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        if self._mode == "alphabet":
            result = self._process_alphabet(rgb)
        else:
            result = self._process_words(rgb)
        result["latency_ms"] = round((time.perf_counter() - start) * 1000.0, 1)
        return result

    def _process_alphabet(self, rgb):
        if self._hands is None:
            self._hands = mp.solutions.hands.Hands(max_num_hands=1, min_detection_confidence=0.5)
        res = self._hands.process(rgb)
        if not res.multi_hand_landmarks:
            # No hand -> 'nothing' directly, without running the model (as in demo.py)
            return _result("alphabet", "nothing", 1.0, False, 0, [], None)

        hand = res.multi_hand_landmarks[0]
        pts = np.array([[lm.x, lm.y, lm.z] for lm in hand.landmark])
        if res.multi_handedness[0].classification[0].label == "Left":
            pts[:, 0] = 1.0 - pts[:, 0]  # mirror to match right-hand training data
        probs = self._models.predict_alphabet(normalize_alphabet_hand(pts))
        idx = int(np.argmax(probs))
        return _result("alphabet", self._models.alphabet_labels[idx], probs[idx],
                       True, 0, [_xy(hand)], None)

    def _process_words(self, rgb):
        if self._holistic is None:
            self._holistic = mp.solutions.holistic.Holistic(
                min_detection_confidence=0.5, min_tracking_confidence=0.5)
        res = self._holistic.process(rgb)
        self._buffer.append(build_word_frame(
            _points(res.pose_landmarks, POSE_COUNT),
            _points(res.left_hand_landmarks, HAND_COUNT),
            _points(res.right_hand_landmarks, HAND_COUNT),
        ))

        hands = [_xy(h) for h in (res.left_hand_landmarks, res.right_hand_landmarks) if h]
        pose = _xy(res.pose_landmarks) if res.pose_landmarks else None
        fill = len(self._buffer)
        if fill < SEQUENCE_LENGTH:
            return _result("words", None, 0.0, bool(hands), fill, hands, pose)

        probs = self._models.predict_words(np.stack(self._buffer))
        idx = int(np.argmax(probs))
        return _result("words", self._models.words_labels[idx], probs[idx],
                       bool(hands), fill, hands, pose)

    def close(self):
        for detector in (self._hands, self._holistic):
            if detector is not None:
                detector.close()
        self._hands = self._holistic = None
