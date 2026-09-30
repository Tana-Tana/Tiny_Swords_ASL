import json

from .engine import MODES
from .features import SEQUENCE_LENGTH

PROTOCOL_VERSION = 1


def hello_message(models):
    return json.dumps({
        "type": "hello",
        "protocol": PROTOCOL_VERSION,
        "labels": {"alphabet": list(models.alphabet_labels),
                   "words": list(models.words_labels)},
        "sequence_length": SEQUENCE_LENGTH,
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
