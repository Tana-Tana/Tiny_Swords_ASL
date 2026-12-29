import numpy as np

from asl_server.features import normalize_alphabet_hand


def _hand():
    pts = np.zeros((21, 3), dtype=np.float32)
    pts[0] = [0.5, 0.5, 0.0]   # wrist
    pts[9] = [0.5, 0.3, 0.0]   # middle MCP, cách wrist 0.2
    pts[4] = [0.6, 0.5, 0.0]
    return pts


def test_alphabet_hand_matches_demo_normalize():
    pts = _hand().astype(np.float64)
    out = normalize_alphabet_hand(pts)
    assert out.shape == (21, 3)
    np.testing.assert_allclose(out[0], 0.0, atol=1e-9)
    np.testing.assert_allclose(np.linalg.norm(out[9]), 1.0, atol=1e-4)
