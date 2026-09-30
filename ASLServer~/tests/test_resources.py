from asl_server.resources import load_labels


def test_alphabet_labels():
    labels = load_labels("alphabet")
    assert len(labels) == 29
    assert labels[:3] == ["A", "B", "C"]
    assert labels[26:] == ["del", "nothing", "space"]


def test_words_labels_match_training_order():
    labels = load_labels("words")
    assert len(labels) == 120
    assert labels == sorted(labels)
    assert labels[0] == "Airplane" and labels[-1] == "Yourself"


def test_unknown_mode_raises():
    import pytest
    with pytest.raises(ValueError):
        load_labels("numbers")
