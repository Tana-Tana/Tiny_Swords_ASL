import json

from .engine import MODES
from .words_v4.segmenter import DEFAULTS as SEGMENTER_DEFAULTS

# v2: words_v4 — per-segment word results, calibration for target verification in the hello.
PROTOCOL_VERSION = 2


def hello_message(models):
    words = models.words
    return json.dumps({
        "type": "hello",
        "protocol": PROTOCOL_VERSION,
        "labels": {"alphabet": list(models.alphabet_labels),
                   "words": list(models.words_labels)},
        "words": {"none_label": words.none_label,
                  "labels_version": words.labels_version,
                  "max_segment_frames": SEGMENTER_DEFAULTS["max_frames"],
                  "thresholds": dict(words.thresholds),
                  "confusers": {k: list(v) for k, v in words.confusers.items()}},
    })


def result_message(result):
    return json.dumps({"type": "result", **result})


def error_message(message):
    return json.dumps({"type": "error", "message": message})


def parse_command(text):
    try:
        msg = json.loads(text)
    except json.JSONDecodeError as e:
        raise ValueError(f"invalid JSON: {e}") from e
    if not isinstance(msg, dict):
        raise ValueError("command must be a JSON object")
    if msg.get("type") != "set_mode":
        raise ValueError(f"unknown command: {msg.get('type')}")
    if msg.get("mode") not in MODES:
        raise ValueError(f"unknown mode: {msg.get('mode')}")
    return {"type": "set_mode", "mode": msg["mode"]}
