"""Run with python3 on Linux. Exercise Console.ReadKey through a controlling PTY."""
import os
from pathlib import Path
import pty
import select
import signal
import termios
import time

common = [
    (b"x\x1a", b""),  # Ctrl+Z
    (b"x\x03", b""),  # Ctrl+C
]
extra = [
    (b"submit", b"submit"),  # Ctrl+J terminates this line
    (b"x\x1f", b""),  # Ctrl+_
    (b"ab\x08", b"a"),  # Ctrl+H
    (b"\x1bp", b"first"),
    (b"x\x1bn", b""),
    (b"\x1b.", b"arg"),
    (b"\x1bm", b""),  # Alt+M prints candidates without inserting one
]

pid, fd = pty.fork()
if not pid:
    os.environ["TERM"] = "xterm-256color"
    os.execvp("dotnet", ["dotnet", "run", "--no-cache", "--file", str(Path(__file__).with_suffix(".cs")), "--", "--pty"])

termios.tcsetwinsize(fd, (24, 100))
pending = b""


def receive():
    global pending
    try:
        pending += os.read(fd, 4096)
    except OSError:
        raise AssertionError(pending[-2000:]) from None
    # Answer cursor position requests just as a terminal emulator would.
    while b"\x1b[6n" in pending:
        pending = pending.replace(b"\x1b[6n", b"", 1)
        os.write(fd, b"\x1b[1;1R")


def expect(marker, timeout=10):
    global pending
    deadline = time.monotonic() + timeout
    while marker not in pending:
        if not select.select([fd], [], [], max(0, deadline - time.monotonic()))[0]:
            raise TimeoutError((marker, pending[-1000:]))
        receive()
    _, pending = pending.split(marker, 1)


try:
    for profile in ("Default", "Emacs", "Vi", "VSCode"):
        cases = common + extra if profile in ("Default", "Emacs") else common
        for index, (keys, expected) in enumerate(cases):
            expect(f"{profile}/{index}> ".encode(), 300 if profile == "Default" and not index else 10)
            # Wait for raw input before sending signal characters or newline.
            deadline = time.monotonic() + 5
            while termios.tcgetattr(fd)[3] & (termios.ISIG | termios.ICANON):
                if time.monotonic() >= deadline:
                    raise TimeoutError((profile, index, pending[-500:]))
                if select.select([fd], [], [], 0.005)[0]:
                    receive()
            # Send each Alt chord as its own terminal input packet.
            if b"\x1b" in keys:
                if keys.startswith(b"x"):
                    os.write(fd, b"x")
                    expect(b"> x")
                os.write(fd, keys[-2:])
                if keys != b"\x1bm":
                    expect(b"> " + expected)
            else:
                os.write(fd, keys)
            if keys == b"\x1bm":
                expect(b"status")
            os.write(fd, b"\n" if keys == b"submit" else b"\r")
            expect(b"accepted[" + expected + b"]")
        print(profile, len(cases), "passed")
    assert os.waitpid(pid, 0)[1] == 0
except BaseException:
    os.killpg(pid, signal.SIGKILL)
    raise
