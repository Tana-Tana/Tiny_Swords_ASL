"""Regenerates tests/fixtures/words_v4_golden.npz from the ORIGINAL words_v4 code in D:\\Do_An.

    python tools/make_words_v4_fixture.py [D:\\Do_An]

Only reads D:\\Do_An. The fixture pins the outputs of the copied pipeline (segmenter, features,
ONNX ensemble) so tests/test_words_v4.py catches any drift from the training repo.
Re-run it whenever the words_v4 files in asl_server/ or models/words_v4/ are re-copied.
"""
import onnxruntime  # noqa: F401  (import before cv2/pandas: avoids a DLL clash on Windows)
import sys
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True   # do not leave __pycache__ behind in the training repo
REPO = Path(sys.argv[1] if len(sys.argv) > 1 else r"D:\Do_An")
sys.path.insert(0, str(REPO / "words_v4"))
import landmarks as L  # noqa: E402
from data.features import raw_to_feats  # noqa: E402
from disk_guard import load_config  # noqa: E402
from infer.realtime_words import Ensemble, to_layout  # noqa: E402
from infer.segmenter import SignSegmenter  # noqa: E402

# MediaPipe Holistic result blocks and their landmark counts, in the order stored in the fixture.
BLOCKS = (("left_hand_landmarks", 21), ("right_hand_landmarks", 21), ("pose_landmarks", 33),
          ("face_landmarks", 468))
LAYOUT_WH = (640, 480)
OUT = Path(__file__).resolve().parents[1] / "tests" / "fixtures" / "words_v4_golden.npz"
HIP_Y = 420.0


def body(rng):
    """One frame with shoulders, face and both hands resting low (below the shoulder-hip midline)."""
    p = np.full((L.N, 3), np.nan, np.float32)
    p[L.POSE_S] = rng.normal([320, 260, 0], 3, (len(L.POSE), 3))
    p[L.L_SHOULDER] = [400, 250, 0]
    p[L.R_SHOULDER] = [240, 250, 0]
    p[L.L_WRIST_POSE] = [420, 400, 0]
    p[L.R_WRIST_POSE] = [220, 400, 0]
    p[L.FACE_S] = rng.normal([320, 150, 0], 20, (len(L.FACE), 3))
    return p


def frames(rng):
    """Scripted stream: idle, a right-hand sign ending with hands lost, a left-hand sign ending held
    still, a too-short raise, and a sign long enough to hit max_frames."""
    out = []

    def idle(n):
        for _ in range(n):
            out.append(body(rng))

    def sign(n, hand, still_tail=0, lose_tail=0):
        for t in range(n + still_tail):
            p = body(rng)
            k = min(t, n - 1)
            wrist = np.array([300 + 4 * k, 180 + 25 * np.sin(k / 3), 0], np.float32)
            p[hand] = wrist + rng.normal(0, 8, (21, 3)) * (t < n)
            p[L.R_WRIST_POSE if hand == L.RH else L.L_WRIST_POSE] = wrist
            out.append(p)
        for _ in range(lose_tail):
            p = body(rng)
            p[L.L_WRIST_POSE] = p[L.R_WRIST_POSE] = [320, 200, 0]   # still raised, but no hands detected
            out.append(p)

    idle(8)
    sign(30, L.RH, lose_tail=8)
    idle(6)
    sign(25, L.LH, still_tail=14)
    idle(6)
    sign(5, L.RH, lose_tail=8)   # too short: must not emit
    idle(6)
    sign(80, L.RH)               # cut at max_frames
    idle(6)
    return np.stack(out)


class _Landmark:
    def __init__(self, x, y, z):
        self.x, self.y, self.z = x, y, z


class _Landmarks:
    def __init__(self, arr):
        self.landmark = [_Landmark(*map(float, row)) for row in arr]


def layout_cases(rng):
    """Fake Holistic results with different blocks missing -> to_layout outputs."""
    present = np.array([[1, 1, 1, 1], [1, 0, 1, 1], [0, 0, 1, 1], [1, 1, 0, 0], [0, 1, 1, 0]], bool)
    raw = {name: rng.random((len(present), n, 3)).astype(np.float32) for name, n in BLOCKS}
    pts, hips = [], []
    for k, flags in enumerate(present):
        res = type("Res", (), {})()
        for (name, _), on in zip(BLOCKS, flags):
            setattr(res, name, _Landmarks(raw[name][k]) if on else None)
        p, h = to_layout(res, *LAYOUT_WH)
        pts.append(p)
        hips.append(h)
    return present, raw, np.stack(pts), np.array(hips, np.float32)


def main():
    rng = np.random.default_rng(1234)
    stream = frames(rng)
    hip = np.full(len(stream), HIP_Y, np.float32)
    seg = SignSegmenter(load_config()["infer"]["segmenter"])
    emit_at, segments, states = [], [], []
    for i, (p, h) in enumerate(zip(stream, hip)):
        s = seg.push(p, h)
        states.append(seg.state == "ACTIVE")
        if s is not None:
            emit_at.append(i)
            segments.append(s)
    assert len(segments) >= 3, f"scenario produced only {len(segments)} segments"

    # Extra direct segments: missing shoulders (fallback normalization) and longer than MAX_T.
    no_shoulders = stream[10:40].copy()
    no_shoulders[:, [L.L_SHOULDER, L.R_SHOULDER]] = np.nan
    extra = [no_shoulders, stream[100:190]]

    present, raw, layout_pts, layout_hip = layout_cases(rng)
    ens = Ensemble(load_config())
    all_segs = segments + extra
    feats = [raw_to_feats(s, None) for s in all_segs]
    logits = [ens(f[None]) for f in feats]

    np.savez_compressed(
        OUT, stream=stream, hip_y=hip, emit_at=np.array(emit_at), active=np.array(states),
        n_segments=len(segments), seg_lengths=np.array([len(s) for s in all_segs]),
        segments=np.concatenate(all_segs), feat_lengths=np.array([len(f) for f in feats]),
        feats=np.concatenate(feats), logits=np.stack(logits),
        layout_present=present, layout_pts=layout_pts, layout_hip=layout_hip,
        **{f"layout_{name}": arr for name, arr in raw.items()})
    print(f"wrote {OUT}: {len(segments)} emitted segments at {emit_at}, {len(extra)} extra, "
          f"top1 {[ens.labels['labels'][int(np.argmax(z))] for z in logits]}")


if __name__ == "__main__":
    main()
