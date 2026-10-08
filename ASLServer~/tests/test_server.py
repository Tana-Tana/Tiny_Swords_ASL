import asyncio
import json
import os
import subprocess
import sys
import threading

import cv2
import numpy as np
import pytest
from websockets.sync.client import connect

from asl_server.engine import AslSession
from asl_server.server import is_process_alive, run_server

_, _BLACK_JPEG = cv2.imencode(".jpg", np.zeros((480, 640, 3), dtype=np.uint8))
BLACK_JPEG = _BLACK_JPEG.tobytes()


@pytest.fixture(scope="module")
def server_url(models):
    ready = threading.Event()
    holder = {}
    loop = asyncio.new_event_loop()
    stop = asyncio.Event()

    def on_ready(port):
        holder["port"] = port
        ready.set()

    def run():
        asyncio.set_event_loop(loop)
        loop.run_until_complete(run_server("127.0.0.1", 0, models,
                                           ready_callback=on_ready, stop_event=stop))

    thread = threading.Thread(target=run, daemon=True)
    thread.start()
    assert ready.wait(30), "server did not start"
    yield f"ws://127.0.0.1:{holder['port']}"
    loop.call_soon_threadsafe(stop.set)
    thread.join(10)


def _recv(ws):
    return json.loads(ws.recv(timeout=10))


def test_hello_on_connect(server_url):
    with connect(server_url) as ws:
        hello = _recv(ws)
        assert hello["type"] == "hello" and hello["protocol"] == 2
        assert len(hello["labels"]["alphabet"]) == 29
        assert len(hello["labels"]["words"]) == 101
        assert hello["words"]["none_label"] == hello["labels"]["words"][-1] == "NONE"


def test_frame_returns_result(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(BLACK_JPEG)
        r = _recv(ws)
        assert r["type"] == "result" and r["mode"] == "alphabet" and r["label"] == "nothing"


def test_set_mode_words(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(json.dumps({"type": "set_mode", "mode": "words"}))
        ws.send(BLACK_JPEG)
        r = _recv(ws)
        assert r["mode"] == "words" and r["segment_active"] is False and r["word"] is None


def test_bad_frame_returns_error_and_keeps_connection(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send(b"garbage")
        assert _recv(ws)["type"] == "error"
        ws.send(BLACK_JPEG)
        assert _recv(ws)["type"] == "result"


def test_bad_command_returns_error(server_url):
    with connect(server_url) as ws:
        _recv(ws)
        ws.send('{"type":"reboot"}')
        assert _recv(ws)["type"] == "error"


def test_unexpected_exception_returns_error_and_keeps_connection(server_url, monkeypatch):
    """A non-ValueError raised while processing a frame (e.g. a MediaPipe/Keras crash)
    must be reported as a protocol error, not close the connection with 1011."""
    original_process_jpeg = AslSession.process_jpeg
    calls = {"n": 0}

    def _boom_once(self, data):
        calls["n"] += 1
        if calls["n"] == 1:
            raise RuntimeError("boom")
        return original_process_jpeg(self, data)

    monkeypatch.setattr(AslSession, "process_jpeg", _boom_once)

    with connect(server_url) as ws:
        _recv(ws)  # hello
        ws.send(BLACK_JPEG)
        err = _recv(ws)
        assert err["type"] == "error"
        assert "boom" in err["message"]

        # Connection must still be usable after the internal error.
        ws.send(BLACK_JPEG)
        result = _recv(ws)
        assert result["type"] == "result"


def test_is_process_alive():
    assert is_process_alive(os.getpid())
    child = subprocess.Popen([sys.executable, "-c", "pass"])
    child.wait()
    assert not is_process_alive(child.pid)


def test_boost_process_reports_what_it_did():
    from asl_server.server import boost_process
    text = boost_process()
    if sys.platform == "win32":
        assert text == "power throttling off, priority above normal"
    else:
        assert text == "unchanged (not Windows)"
