"""Copied from Game_ASL words_v4/speed/parallel_landmarks.py. Keep identical except the imports.

Thay MediaPipe Holistic (4 mạng chạy NỐI TIẾP) bằng 3 landmarker Tasks chạy SONG SONG: tay (2 tay), cơ thể,
mặt. Đầu ra cùng định dạng infer/realtime_words.to_layout: (N, 3) pixel theo layout landmarks.py + hip_y.

Ghép tay: Holistic trả tay TRÁI/PHẢI của người ký → ở đây gán mỗi tay cho cổ tay pose (15 trái, 16 phải) gần
nhất; không có pose thì dùng nhãn handedness (Tasks giả định ảnh selfie → với khung gốc, nhãn bị đảo).
"""
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np

from . import landmarks as L

TASKS = Path(__file__).resolve().parents[2] / "models" / "mp_tasks"   # ASLServer~/models/mp_tasks
_ROWS = {}
for _j, (_k, _i) in enumerate(L.LAYOUT):
    _ROWS.setdefault(_k, ([], []))[0].append(_j)
    _ROWS[_k][1].append(_i)


class ParallelLandmarker:
    def __init__(self, pose="full", task_dir=TASKS, parallel=True):
        import mediapipe as mp
        from mediapipe.tasks.python import BaseOptions, vision
        video = vision.RunningMode.VIDEO
        # model_asset_buffer: trên Windows, model_asset_path tuyệt đối bị nối sai vào thư mục site-packages
        base = lambda name: BaseOptions(model_asset_buffer=(Path(task_dir) / name).read_bytes())  # noqa: E731
        self.hand = vision.HandLandmarker.create_from_options(vision.HandLandmarkerOptions(
            base_options=base("hand_landmarker.task"), running_mode=video, num_hands=2))
        self.pose = vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
            base_options=base(f"pose_landmarker_{pose}.task"), running_mode=video, num_poses=1))
        self.face = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(
            base_options=base("face_landmarker.task"), running_mode=video, num_faces=1))
        self._mp = mp
        self._pool = ThreadPoolExecutor(3) if parallel else None
        self._ts = 0
        self.last_hands, self.last_pose = [], None

    def close(self):
        for m in (self.hand, self.pose, self.face):
            m.close()
        if self._pool:
            self._pool.shutdown()

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()

    def process(self, rgb, ts_ms=None):
        """rgb (H, W, 3) uint8 → (pts (N, 3) pixel, NaN nếu không thấy; hip_y)."""
        H, W = rgb.shape[:2]
        self._ts = max(self._ts + 1, int(ts_ms if ts_ms is not None else time.monotonic() * 1000))
        img = self._mp.Image(image_format=self._mp.ImageFormat.SRGB, data=np.ascontiguousarray(rgb))
        jobs = ((self.hand.detect_for_video, img, self._ts), (self.pose.detect_for_video, img, self._ts),
                (self.face.detect_for_video, img, self._ts))
        if self._pool:
            hr, pr, fr = [f.result() for f in [self._pool.submit(*j) for j in jobs]]
        else:
            hr, pr, fr = [j[0](*j[1:]) for j in jobs]
        return self._layout(hr, pr, fr, W, H)

    @staticmethod
    def _arr(lms):
        return np.array([(p.x, p.y, p.z) for p in lms], np.float32)

    def _layout(self, hr, pr, fr, W, H):
        p = np.full((L.N, 3), np.nan, np.float32)
        hip_y = np.nan
        pose = None
        if pr.pose_landmarks:
            pose = self._arr(pr.pose_landmarks[0])
            dst, src = _ROWS["pose"]
            p[dst] = pose[src]
            hip_y = (pose[23, 1] + pose[24, 1]) / 2 * H
        if fr.face_landmarks:
            face = self._arr(fr.face_landmarks[0])
            dst, src = _ROWS["face"]
            p[dst] = face[src]
        hands = [self._arr(h) for h in hr.hand_landmarks]
        assigned = self._assign(hands, hr.handedness, pose, W, H) if hands else {}
        for kind, h in assigned.items():
            dst, src = _ROWS[kind]
            p[dst] = h[src]
        # toạ độ chuẩn hoá cho phần vẽ (như res.left_hand_landmarks / right_hand_landmarks / pose_landmarks)
        self.last_hands = [assigned[k] for k in ("left_hand", "right_hand") if k in assigned]
        self.last_pose = pose
        p *= np.array([W, H, W], np.float32)
        return p, hip_y

    @staticmethod
    def _assign(hands, handedness, pose, W, H):
        out = {}
        if pose is not None:
            scale = np.array([W, H])
            wr = {"left_hand": pose[15, :2] * scale, "right_hand": pose[16, :2] * scale}
            cost = [(np.linalg.norm(h[0, :2] * scale - wr[k]), i, k) for i, h in enumerate(hands) for k in wr]
            used = set()
            for _, i, k in sorted(cost):
                if i not in used and k not in out:
                    out[k] = hands[i]
                    used.add(i)
            return out
        for h, hd in zip(hands, handedness):
            # ảnh không lật: nhãn 'Left' của Tasks = tay PHẢI của người ký
            k = "right_hand" if hd[0].category_name == "Left" else "left_hand"
            out.setdefault(k, h)
        return out
