import argparse
import asyncio
import ctypes
import functools
import os
import platform
import sys
import time
import traceback

from websockets.asyncio.server import serve
from websockets.exceptions import ConnectionClosed

# protocol/engine/models import mediapipe and onnxruntime (several seconds). They are imported inside
# main() so the "Importing libraries" line reaches Unity before that wait starts.


@functools.cache
def _kernel32():
    """kernel32 with the prototypes this module calls. Without restype ctypes reads a HANDLE as a 32-bit
    int. A private WinDLL, because prototypes set on the shared ctypes.windll.kernel32 apply to every
    library that uses it."""
    from ctypes import wintypes

    kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
    prototypes = {
        "OpenProcess": (wintypes.HANDLE, [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]),
        "GetExitCodeProcess": (wintypes.BOOL, [wintypes.HANDLE, wintypes.LPDWORD]),
        "CloseHandle": (wintypes.BOOL, [wintypes.HANDLE]),
        "GetCurrentProcess": (wintypes.HANDLE, []),
        # The second parameter is the PROCESS_INFORMATION_CLASS enum (C int).
        "SetProcessInformation": (wintypes.BOOL, [wintypes.HANDLE, ctypes.c_int, wintypes.LPVOID, wintypes.DWORD]),
        "SetPriorityClass": (wintypes.BOOL, [wintypes.HANDLE, wintypes.DWORD]),
    }
    for name, (restype, argtypes) in prototypes.items():
        fn = getattr(kernel32, name)
        fn.restype = restype
        fn.argtypes = argtypes
    return kernel32


def is_process_alive(pid):
    if sys.platform != "win32":
        try:
            os.kill(pid, 0)
            return True
        except OSError:
            return False
    PROCESS_QUERY_LIMITED_INFORMATION = 0x1000
    STILL_ACTIVE = 259
    kernel32 = _kernel32()
    handle = kernel32.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, False, pid)
    if not handle:
        return False
    try:
        from ctypes import wintypes
        code = wintypes.DWORD()
        if not kernel32.GetExitCodeProcess(handle, ctypes.byref(code)):
            return False
        return code.value == STILL_ACTIVE
    finally:
        kernel32.CloseHandle(handle)


def boost_process():
    """Windows: keep the server off the efficiency path while the game window has focus.

    Measured 2026-10-08 (i5-13500H, hybrid P/E cores): Holistic took ~55 ms per frame standalone but
    ~130 ms while Unity was in Play mode. Disables power throttling (EcoQoS) and raises the priority
    class to above normal. Returns a short description for the log."""
    if sys.platform != "win32":
        return "unchanged (not Windows)"

    class _ThrottlingState(ctypes.Structure):
        _fields_ = [("Version", ctypes.c_ulong), ("ControlMask", ctypes.c_ulong), ("StateMask", ctypes.c_ulong)]

    kernel32 = _kernel32()
    process = kernel32.GetCurrentProcess()
    PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1
    PROCESS_POWER_THROTTLING_CURRENT_VERSION = 1
    PROCESS_POWER_THROTTLING = 4            # PROCESS_INFORMATION_CLASS.ProcessPowerThrottling
    ABOVE_NORMAL_PRIORITY_CLASS = 0x8000
    # ControlMask = EXECUTION_SPEED, StateMask = 0: "never throttle execution speed".
    state = _ThrottlingState(PROCESS_POWER_THROTTLING_CURRENT_VERSION, PROCESS_POWER_THROTTLING_EXECUTION_SPEED, 0)
    throttling_off = bool(kernel32.SetProcessInformation(process, PROCESS_POWER_THROTTLING,
                                                         ctypes.byref(state), ctypes.sizeof(state)))
    above_normal = bool(kernel32.SetPriorityClass(process, ABOVE_NORMAL_PRIORITY_CLASS))
    return (f"power throttling {'off' if throttling_off else 'unchanged'}, "
            f"priority {'above normal' if above_normal else 'unchanged'}")


async def _handle(connection, models, detectors=None):
    from . import protocol
    from .engine import AslSession

    session = AslSession(models, detectors=detectors)
    try:
        await connection.send(protocol.hello_message(models))
        # Messages are handled one at a time, so a set_mode never races a frame.
        async for message in connection:
            try:
                if isinstance(message, (bytes, bytearray)):
                    result = await asyncio.to_thread(session.process_jpeg, bytes(message))
                    await connection.send(protocol.result_message(result))
                else:
                    session.set_mode(protocol.parse_command(message)["mode"])
            except ValueError as e:
                await connection.send(protocol.error_message(str(e)))
            except ConnectionClosed:
                raise
            except Exception as e:
                traceback.print_exc(file=sys.stderr)
                await connection.send(protocol.error_message(f"internal error: {e}"))
    except ConnectionClosed:
        pass
    finally:
        session.close()


async def _watch_parent(pid, stop):
    while not stop.is_set():
        if not is_process_alive(pid):
            print(f"Parent process {pid} exited, shutting down.", flush=True)
            stop.set()
            return
        await asyncio.sleep(2)


async def run_server(host, port, models, parent_pid=None, ready_callback=None, stop_event=None, detectors=None):
    stop = stop_event or asyncio.Event()
    handler = functools.partial(_handle, models=models, detectors=detectors)
    async with serve(handler, host, port, max_size=4 * 1024 * 1024) as server:
        actual_port = next(iter(server.sockets)).getsockname()[1]
        print(f"ASL_SERVER_READY port={actual_port}", flush=True)
        if ready_callback:
            ready_callback(actual_port)
        watchdog = asyncio.create_task(_watch_parent(parent_pid, stop)) if parent_pid else None
        await stop.wait()
        if watchdog:
            watchdog.cancel()


def main(argv=None):
    parser = argparse.ArgumentParser(description="ASL recognition server for Unity")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--parent-pid", type=int, default=None)
    args = parser.parse_args(argv)

    # Unity's AslServerLauncher matches the start of these lines; keep them in sync.
    print(f"Importing libraries (Python {platform.python_version()} at {sys.executable})...", flush=True)
    print(f"Process: {boost_process()}", flush=True)
    started = time.perf_counter()
    from . import protocol  # noqa: F401  (imports engine: mediapipe + opencv)
    from .engine import Detectors
    from .models import AslModels

    print(f"Loading models... (imports took {time.perf_counter() - started:.1f}s)", flush=True)
    models = AslModels.load()
    print("Warming up detectors...", flush=True)
    detectors = Detectors()
    print(f"Detectors ready (warm-up took {detectors.warm_up():.1f}s)", flush=True)
    try:
        asyncio.run(run_server(args.host, args.port, models, parent_pid=args.parent_pid, detectors=detectors))
    except KeyboardInterrupt:
        pass
    finally:
        detectors.close()


if __name__ == "__main__":
    main()
