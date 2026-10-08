import pytest

from asl_server.resources import load_labels


def test_alphabet_labels():
    labels = load_labels("alphabet")
    assert len(labels) == 29
    assert labels[:3] == ["A", "B", "C"]
    assert labels[26:] == ["del", "nothing", "space"]


@pytest.mark.parametrize("mode", ["numbers", "words"])
def test_unknown_mode_raises(mode):
    # Words labels live with the ONNX ensemble in models/words_v4/labels.json.
    with pytest.raises(ValueError):
        load_labels(mode)
