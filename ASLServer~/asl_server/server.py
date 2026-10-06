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

# protocol/engine/models import mediapipe, keras and torch (10-40s). They are imported inside
# main() so the "Importing libraries" line reaches Unity before that wait starts.


def is_process_alive(pid):
    if sys.platform != "win32":
        try:
            os.kill(pid, 0)
            return True
        except OSError:
            return False
    PROCESS_QUERY_LIMITED_INFORMATION = 0x1000
    STILL_ACTIVE = 259
    kernel32 = ctypes.windll.kernel32
    handle = kernel32.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, False, pid)
    if not handle:
        return False
    try:
        code = ctypes.c_ulong()
        if not kernel32.GetExitCodeProcess(handle, ctypes.byref(code)):
            return False
        return code.value == STILL_ACTIVE
    finally:
        kernel32.CloseHandle(handle)


async def _handle(connection, models):
    from . import protocol
    from .engine import AslSession

    session = AslSession(models)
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


async def run_server(host, port, models, parent_pid=None, ready_callback=None, stop_event=None):
    stop = stop_event or asyncio.Event()
    handler = functools.partial(_handle, models=models)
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
    started = time.perf_counter()
    from . import protocol  # noqa: F401  (imports engine: mediapipe + opencv)
    from .models import AslModels

    print(f"Loading models... (imports took {time.perf_counter() - started:.1f}s)", flush=True)
    models = AslModels.load()
    try:
        asyncio.run(run_server(args.host, args.port, models, parent_pid=args.parent_pid))
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
