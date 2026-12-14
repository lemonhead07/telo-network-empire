#!/usr/bin/env python3
"""Antigravity lifecycle hook for the shared Git message board (agent-board).

- SessionStart: injects a compact snapshot of active claims, recent ideas/notes,
  and recent completions from agent-board into the new conversation context.
- PreInvocation (invocationNum == 0, throttled to every 45s): checks if any
  other session posted to agent-board since this conversation last checked, and
  injects ONLY the newly arrived posts.
"""

from __future__ import annotations

import json
import os
import subprocess
import sys
import time
from pathlib import Path

THROTTLE_SECONDS = 45


def load_state(path: Path) -> dict:
    try:
        if path.exists():
            return json.loads(path.read_text(encoding="utf-8"))
    except Exception:
        pass
    return {}


def save_state(path: Path, data: dict) -> None:
    try:
        path.parent.mkdir(parents=True, exist_ok=True)
        tmp = path.with_suffix(".tmp")
        tmp.write_text(json.dumps(data, indent=2), encoding="utf-8")
        tmp.replace(path)
    except Exception:
        pass


def find_board_py(cwd: str) -> Path | None:
    candidates = []
    if cwd:
        candidates.append(Path(cwd) / "tools" / "board.py")
    candidates.append(Path(__file__).resolve().parent / "board.py")
    for c in candidates:
        if c.exists():
            return c
    return None


def run_board(board_py: Path, cwd: str, args: list[str], timeout: int = 8) -> tuple[int, str]:
    try:
        proc = subprocess.run(
            [sys.executable, str(board_py), *args],
            cwd=cwd or str(board_py.parent.parent),
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            text=True,
            timeout=timeout,
        )
        return proc.returncode, proc.stdout.strip()
    except Exception:
        return 1, ""


def parse_head(delta_out: str) -> tuple[str, list[str]]:
    head = ""
    body_lines: list[str] = []
    new_count = 0
    for line in delta_out.splitlines():
        if line.startswith("HEAD "):
            head = line[5:].strip()
        elif line.startswith("NEW_COUNT "):
            try:
                new_count = int(line[10:].strip())
            except ValueError:
                new_count = 0
        else:
            body_lines.append(line)
    return head, body_lines if new_count > 0 else []


def emit(obj: dict) -> None:
    sys.stdout.write(json.dumps(obj) + "\n")


def main() -> int:
    try:
        raw = sys.stdin.read().strip()
        payload = json.loads(raw) if raw else {}
    except Exception:
        emit({})
        return 0

    event = payload.get("hookEventName", "")
    conv_id = payload.get("conversationId", "default")
    cwd = payload.get("cwd", "")
    if not cwd:
        ws = payload.get("workspacePaths") or []
        cwd = ws[0] if ws else str(Path(__file__).resolve().parent.parent)
    artifact_dir = payload.get("artifactDirectoryPath", "")

    board_py = find_board_py(cwd)
    if not board_py:
        emit({})
        return 0

    state_file = (
        Path(artifact_dir) / "scratch" / ".board_hook_state.json"
        if artifact_dir
        else Path("/tmp") / f"telo-board-hook-{conv_id}.json"
    )
    state = load_state(state_file)
    entry = state.get(conv_id, {})

    if event == "SessionStart":
        rc, board_text = run_board(board_py, cwd, ["read", "--compact"], timeout=10)
        rc_d, delta_out = run_board(board_py, cwd, ["delta", "", "--no-fetch"], timeout=4)
        head, _ = parse_head(delta_out) if rc_d == 0 else ("", [])
        state[conv_id] = {"lastHead": head, "lastChecked": time.time()}
        save_state(state_file, state)
        if rc == 0 and board_text:
            msg = (
                "Shared Git message board loaded automatically from `agent-board`. "
                "Respect active claims (do not duplicate or overlap files), reference relevant ideas/decisions, "
                "use `tools/board.sh show <id>` to read detailed notes, claim your task with `tools/board.sh claim` "
                "before editing code, and post new ideas/notes immediately with `tools/board.sh post`.\n\n"
                + board_text
            )
            emit({"injectSteps": [{"systemMessage": {"systemMessage": msg}}]})
            return 0
        emit({})
        return 0

    if event == "PreInvocation":
        # Only check once at the start of a user turn, never between tool calls
        if payload.get("invocationNum", 0) != 0:
            emit({})
            return 0
        now = time.time()
        last_checked = float(entry.get("lastChecked", 0) or 0)
        if now - last_checked < THROTTLE_SECONDS:
            emit({})
            return 0

        last_head = entry.get("lastHead", "")
        rc, delta_out = run_board(board_py, cwd, ["delta", last_head], timeout=7)
        if rc != 0 or not delta_out:
            entry["lastChecked"] = now
            state[conv_id] = entry
            save_state(state_file, state)
            emit({})
            return 0

        new_head, new_lines = parse_head(delta_out)
        state[conv_id] = {"lastHead": new_head or last_head, "lastChecked": now}
        save_state(state_file, state)

        # If this is the first check (SessionStart didn't run), inject compact board; otherwise inject only new posts
        if not last_head and new_head and new_head != "none":
            rc_r, board_text = run_board(board_py, cwd, ["read", "--compact", "--no-fetch"], timeout=5)
            if rc_r == 0 and board_text:
                msg = (
                    "Shared Git message board loaded from `agent-board`:\n\n" + board_text
                )
                emit({"injectSteps": [{"systemMessage": {"systemMessage": msg}}]})
                return 0
        elif new_lines:
            msg = (
                "New post(s) arrived on the shared Git message board (`agent-board`) since your last turn. "
                "Reference them if relevant (`tools/board.sh show <id>` for full details):\n\n"
                + "\n".join(new_lines)
            )
            emit({"injectSteps": [{"systemMessage": {"systemMessage": msg}}]})
            return 0

    emit({})
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception:
        emit({})
        sys.exit(0)
