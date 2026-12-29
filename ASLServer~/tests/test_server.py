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


windows_only = pytest.mark.skipif(sys.platform != "win32", reason="kernel32 is Windows only")


@windows_only
def test_kernel32_prototypes_are_declared():
    """Without restype ctypes treats a HANDLE as a 32-bit int, so a 64-bit handle could be truncated."""
    import ctypes
    from ctypes import wintypes
    from asl_server.server import _kernel32

    k = _kernel32()
    assert k is not ctypes.windll.kernel32
    expected = {
        "OpenProcess": (wintypes.HANDLE, [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]),
        "GetExitCodeProcess": (wintypes.BOOL, [wintypes.HANDLE, wintypes.LPDWORD]),
        "CloseHandle": (wintypes.BOOL, [wintypes.HANDLE]),
        "GetCurrentProcess": (wintypes.HANDLE, []),
        "SetProcessInformation": (wintypes.BOOL, [wintypes.HANDLE, ctypes.c_int, wintypes.LPVOID, wintypes.DWORD]),
        "SetPriorityClass": (wintypes.BOOL, [wintypes.HANDLE, wintypes.DWORD]),
    }
    for name, (restype, argtypes) in expected.items():
        fn = getattr(k, name)
        assert fn.restype is restype, name
        assert list(fn.argtypes) == argtypes, name


@windows_only
def test_server_leaves_the_shared_kernel32_alone():
    """Prototypes set on ctypes.windll.kernel32 would leak into every other library using it."""
    import ctypes
    from asl_server.server import boost_process

    shared = ctypes.windll.kernel32
    names = ["OpenProcess", "GetExitCodeProcess", "CloseHandle",
             "GetCurrentProcess", "SetProcessInformation", "SetPriorityClass"]
    saved = {n: (getattr(shared, n).restype, getattr(shared, n).argtypes) for n in names}
    try:
        for n in names:
            getattr(shared, n).restype = ctypes.c_int
            getattr(shared, n).argtypes = None
        is_process_alive(os.getpid())
        boost_process()
        for n in names:
            assert getattr(shared, n).restype is ctypes.c_int, n
            assert getattr(shared, n).argtypes is None, n
    finally:
        for n, (restype, argtypes) in saved.items():
            getattr(shared, n).restype = restype
            getattr(shared, n).argtypes = argtypes


@pytest.mark.parametrize("pid", [0, 0xFFFFFFF0])
def test_is_process_alive_is_false_for_pids_that_cannot_be_opened(pid):
    # 0 is the System Idle Process (OpenProcess refuses it); 0xFFFFFFF0 is a valid DWORD that is never a
    # live pid but does not fit the C int ctypes assumes without argtypes.
    assert is_process_alive(pid) is False


def test_boost_process_reports_what_it_did():
    from asl_server.server import boost_process
    text = boost_process()
    if sys.platform == "win32":
        assert text == "power throttling off, priority above normal"
    else:
        assert text == "unchanged (not Windows)"
