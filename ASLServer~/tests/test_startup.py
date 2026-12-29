import os
import subprocess
import sys

SERVER_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))


def test_package_blocks_tensorflow():
    """mediapipe imports tensorflow when it is installed (only for API docs); that adds
    seconds to every server start, so the package must keep it out."""
    import asl_server  # noqa: F401
    import mediapipe  # noqa: F401
    assert sys.modules.get("tensorflow") is None


def test_server_reports_startup_stages_in_order():
    """Unity's launcher waits on these stdout lines instead of a blind connect timeout."""
    dead = subprocess.Popen([sys.executable, "-c", "pass"])
    dead.wait()
    env = dict(os.environ, PYTHONUNBUFFERED="1")
    # The parent pid is already dead, so the watchdog shuts the server down right after it is ready.
    proc = subprocess.run(
        [sys.executable, "-m", "asl_server.server", "--port", "0", "--parent-pid", str(dead.pid)],
        cwd=SERVER_DIR, env=env, capture_output=True, text=True, timeout=180)

    lines = proc.stdout.splitlines()
    stages = ["Importing libraries", "Loading models", "Warming up detectors", "ASL_SERVER_READY port="]
    positions = [next((i for i, line in enumerate(lines) if line.startswith(s)), -1) for s in stages]
    assert -1 not in positions, proc.stdout
    assert positions == sorted(positions), proc.stdout
