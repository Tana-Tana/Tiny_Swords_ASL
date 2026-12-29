import json

import pytest

from asl_server import protocol


class _FakeWords:
    labels = ["HELLO", "YES", "NONE"]
    none_label = "NONE"
    labels_version = 3
    thresholds = {"HELLO": 0.0, "YES": 0.25}
    confusers = {"HELLO": ["YES"], "YES": []}


class _FakeModels:
    alphabet_labels = ["A", "B"]
    words_labels = _FakeWords.labels
    words = _FakeWords()


def test_hello_message():
    msg = json.loads(protocol.hello_message(_FakeModels()))
    assert msg == {"type": "hello", "protocol": 2,
                   "labels": {"alphabet": ["A", "B"], "words": ["HELLO", "YES", "NONE"]},
                   "words": {"none_label": "NONE", "labels_version": 3, "max_segment_frames": 64,
                             "thresholds": {"HELLO": 0.0, "YES": 0.25},
                             "confusers": {"HELLO": ["YES"], "YES": []}}}


def test_result_message_adds_type():
    msg = json.loads(protocol.result_message({"mode": "alphabet", "label": "A"}))
    assert msg == {"type": "result", "mode": "alphabet", "label": "A"}


def test_error_message():
    assert json.loads(protocol.error_message("boom")) == {"type": "error", "message": "boom"}


def test_parse_set_mode():
    assert protocol.parse_command('{"type":"set_mode","mode":"words"}') == \
        {"type": "set_mode", "mode": "words"}


@pytest.mark.parametrize("text", [
    "not json",
    '["set_mode"]',
    '{"type":"reboot"}',
    '{"type":"set_mode","mode":"numbers"}',
    '{"type":"set_mode"}',
])
def test_parse_rejects_invalid(text):
    with pytest.raises(ValueError):
        protocol.parse_command(text)
