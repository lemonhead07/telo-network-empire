#!/usr/bin/env python3
"""Git-backed agent message board (branch: agent-board).

Append-only, one timestamped markdown file per post in posts/, so parallel
sessions (Antigravity, Claude Code, local or cloud) can claim tasks, drop
detailed ideas/decisions/notes, and hand off work without merge conflicts or
touching the working tree.
"""

from __future__ import annotations

import argparse
import datetime as dt
import os
import random
import re
import secrets
import subprocess
import sys
import tempfile
import time
from typing import Any

BOARD_BRANCH = "agent-board"
REMOTE = "origin"
REMOTE_REF = f"refs/remotes/{REMOTE}/{BOARD_BRANCH}"
LOCAL_REF = f"refs/heads/{BOARD_BRANCH}"
VALID_KINDS = ("idea", "decision", "note", "handoff", "question", "blocker", "claim", "done", "release")
CONTENT_KINDS = ("idea", "decision", "note", "question", "blocker")


class BoardError(RuntimeError):
    pass


def run_git(
    args: list[str],
    *,
    input_bytes: bytes | None = None,
    env_extra: dict[str, str] | None = None,
    check: bool = True,
    timeout: int = 20,
) -> subprocess.CompletedProcess[bytes]:
    env = os.environ.copy()
    if env_extra:
        env.update(env_extra)
    try:
        proc = subprocess.run(
            ["git", *args],
            input=input_bytes,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
            env=env,
            timeout=timeout,
        )
    except subprocess.TimeoutExpired as exc:
        raise BoardError(f"git {' '.join(args)} timed out after {timeout}s") from exc
    if check and proc.returncode != 0:
        err = proc.stderr.decode("utf-8", errors="replace").strip()
        raise BoardError(f"git {' '.join(args)} failed: {err}")
    return proc


def ensure_repo() -> str:
    proc = run_git(["rev-parse", "--show-toplevel"], check=False)
    if proc.returncode != 0:
        err = proc.stderr.decode("utf-8", errors="replace").strip()
        raise BoardError(
            f"Not inside an accessible git repository ({err}). "
            "If running in a worktree sandbox, run with git/network access enabled."
        )
    return proc.stdout.decode("utf-8").strip()


def current_branch() -> str:
    proc = run_git(["rev-parse", "--abbrev-ref", "HEAD"], check=False)
    if proc.returncode != 0:
        return "unknown"
    return proc.stdout.decode("utf-8").strip() or "unknown"


def detect_author(explicit: str | None) -> str:
    if explicit:
        return explicit.strip()
    if os.environ.get("BOARD_AUTHOR"):
        return os.environ["BOARD_AUTHOR"].strip()
    if os.environ.get("ANTIGRAVITY_CONVERSATION_ID") or "antigravity" in os.getcwd().lower():
        return "antigravity"
    if os.environ.get("CLAUDECODE") or os.environ.get("CLAUDE_CODE"):
        return "claude"
    proc = run_git(["config", "user.name"], check=False)
    name = proc.stdout.decode("utf-8", errors="replace").strip()
    return name or "agent"


def fetch_board(timeout: int = 12) -> tuple[bool, str]:
    """Fetch origin/agent-board. Returns (fetched_ok, note)."""
    proc = run_git(
        ["fetch", "-q", REMOTE, f"+refs/heads/{BOARD_BRANCH}:{REMOTE_REF}"],
        check=False,
        timeout=timeout,
    )
    if proc.returncode == 0:
        return True, ""
    err = proc.stderr.decode("utf-8", errors="replace").strip()
    if "couldn't find remote ref" in err.lower() or "does not exist" in err.lower():
        return False, "remote branch not initialized yet"
    return False, err or "offline"


def ref_sha(ref: str) -> str | None:
    proc = run_git(["rev-parse", "--verify", "--quiet", ref], check=False)
    if proc.returncode != 0:
        return None
    sha = proc.stdout.decode("utf-8").strip()
    return sha or None


def best_board_ref() -> tuple[str | None, str]:
    """Return (sha, source_label) preferring remote ref when newer or local if ahead."""
    remote_sha = ref_sha(REMOTE_REF)
    local_sha = ref_sha(LOCAL_REF)
    if remote_sha and local_sha:
        if remote_sha == local_sha:
            return remote_sha, "origin/agent-board"
        if run_git(["merge-base", "--is-ancestor", remote_sha, local_sha], check=False).returncode == 0:
            return local_sha, "local agent-board (unpushed commits ahead of origin)"
        if run_git(["merge-base", "--is-ancestor", local_sha, remote_sha], check=False).returncode == 0:
            return remote_sha, "origin/agent-board"
        return remote_sha, "origin/agent-board + local unpushed (run tools/board.sh sync)"
    if remote_sha:
        return remote_sha, "origin/agent-board"
    if local_sha:
        return local_sha, "local agent-board"
    return None, "uninitialized"


def load_all_visible_posts() -> tuple[list[dict[str, Any]], str | None, str]:
    """Load posts from the best ref, unioning diverged local+remote posts if both exist."""
    sha, source = best_board_ref()
    remote_sha = ref_sha(REMOTE_REF)
    local_sha = ref_sha(LOCAL_REF)
    if remote_sha and local_sha and "local unpushed" in source:
        by_path = {p["path"]: p for p in load_posts(remote_sha)}
        for p in load_posts(local_sha):
            by_path.setdefault(p["path"], p)
        posts = list(by_path.values())
        posts.sort(key=lambda x: (x["time"] or dt.datetime.min.replace(tzinfo=dt.timezone.utc), x["id"]))
        return posts, sha, source
    return load_posts(sha), sha, source


def slugify(text: str, max_len: int = 36) -> str:
    s = re.sub(r"[^a-z0-9]+", "-", text.lower()).strip("-")
    s = re.sub(r"-+", "-", s)
    return (s[:max_len].rstrip("-")) or "post"


def parse_iso(ts: str) -> dt.datetime | None:
    if not ts:
        return None
    ts = ts.strip()
    try:
        if ts.endswith("Z"):
            ts = ts[:-1] + "+00:00"
        parsed = dt.datetime.fromisoformat(ts)
        if parsed.tzinfo is None:
            parsed = parsed.replace(tzinfo=dt.timezone.utc)
        return parsed.astimezone(dt.timezone.utc)
    except ValueError:
        return None


def fmt_age(ts: dt.datetime | None, now: dt.datetime) -> str:
    if ts is None:
        return "unknown"
    delta = max(0, int((now - ts).total_seconds()))
    if delta < 60:
        return f"{delta}s ago"
    if delta < 3600:
        return f"{delta // 60}m ago"
    if delta < 86400:
        hrs = delta // 3600
        mins = (delta % 3600) // 60
        return f"{hrs}h{mins:02d}m ago" if mins else f"{hrs}h ago"
    days = delta // 86400
    return f"{days}d ago"


def fmt_remaining(seconds: float) -> str:
    s = max(0, int(seconds))
    if s < 60:
        return f"{s}s left"
    if s < 3600:
        return f"{s // 60}m left"
    hrs = s // 3600
    mins = (s % 3600) // 60
    return f"{hrs}h{mins:02d}m left" if mins else f"{hrs}h left"


def parse_post(path: str, raw: str) -> dict[str, Any]:
    meta: dict[str, str] = {}
    body = raw
    if raw.startswith("---\n"):
        parts = raw.split("\n---\n", 1)
        if len(parts) == 2:
            header, body = parts[0][4:], parts[1]
            for line in header.splitlines():
                if ":" in line:
                    k, v = line.split(":", 1)
                    meta[k.strip().lower()] = v.strip()
    fname = os.path.basename(path)
    post_id = meta.get("id") or os.path.splitext(fname)[0]
    ts = parse_iso(meta.get("time", ""))
    if ts is None:
        # Try filename prefix YYYY-MM-DDTHH-MM-SSZ
        m = re.match(r"(\d{4}-\d{2}-\d{2})T(\d{2})-(\d{2})-(\d{2})Z", fname)
        if m:
            ts = parse_iso(f"{m.group(1)}T{m.group(2)}:{m.group(3)}:{m.group(4)}Z")
    touches_raw = meta.get("touches", "")
    touches = [t.strip() for t in touches_raw.split(",") if t.strip()]
    try:
        ttl_hours = float(meta.get("ttl_hours", "4") or "4")
    except ValueError:
        ttl_hours = 4.0
    return {
        "path": path,
        "id": post_id,
        "time": ts,
        "time_str": meta.get("time", ""),
        "kind": meta.get("kind", "note").lower(),
        "title": meta.get("title", post_id),
        "author": meta.get("author", "unknown"),
        "branch": meta.get("branch", ""),
        "lane": meta.get("lane", ""),
        "item": meta.get("item", ""),
        "touches": touches,
        "ttl_hours": ttl_hours,
        "body": body.strip(),
        "raw": raw,
    }


def load_posts(sha: str | None) -> list[dict[str, Any]]:
    if not sha:
        return []
    proc = run_git(["ls-tree", "-r", "--name-only", sha, "posts"], check=False)
    if proc.returncode != 0:
        return []
    paths = [p for p in proc.stdout.decode("utf-8").splitlines() if p.endswith(".md")]
    posts: list[dict[str, Any]] = []
    if not paths:
        return posts
    # Batch read using git cat-file --batch for speed even with hundreds of posts
    batch_input = "".join(f"{sha}:{p}\n" for p in paths).encode("utf-8")
    cat = run_git(["cat-file", "--batch"], input_bytes=batch_input, check=True)
    buf = cat.stdout
    idx = 0
    for p in paths:
        nl = buf.index(b"\n", idx)
        header = buf[idx:nl].decode("utf-8", errors="replace")
        idx = nl + 1
        if header.endswith(" missing"):
            continue
        size = int(header.rsplit(" ", 1)[1])
        content = buf[idx : idx + size].decode("utf-8", errors="replace")
        idx += size + 1  # trailing newline
        posts.append(parse_post(p, content))
    posts.sort(key=lambda x: (x["time"] or dt.datetime.min.replace(tzinfo=dt.timezone.utc), x["id"]))
    return posts


def compute_claims(posts: list[dict[str, Any]], now: dt.datetime) -> tuple[list[dict[str, Any]], list[dict[str, Any]]]:
    """Return (active_claims, recently_expired_claims) based on append-only events."""
    latest_by_item: dict[str, dict[str, Any]] = {}
    for p in posts:
        kind = p["kind"]
        item = (p["item"] or p["title"]).strip().upper()
        if not item:
            continue
        if kind == "claim":
            latest_by_item[item] = p
        elif kind in ("done", "release"):
            latest_by_item.pop(item, None)
    active: list[dict[str, Any]] = []
    expired_recent: list[dict[str, Any]] = []
    for p in latest_by_item.values():
        ts = p["time"]
        if ts is None:
            active.append(p)
            continue
        age_s = (now - ts).total_seconds()
        ttl_s = p["ttl_hours"] * 3600.0
        if age_s <= ttl_s:
            p_copy = dict(p)
            p_copy["remaining_s"] = ttl_s - age_s
            active.append(p_copy)
        elif age_s <= ttl_s + 24 * 3600:
            expired_recent.append(p)
    active.sort(key=lambda x: x["time"] or dt.datetime.min.replace(tzinfo=dt.timezone.utc), reverse=True)
    expired_recent.sort(key=lambda x: x["time"] or dt.datetime.min.replace(tzinfo=dt.timezone.utc), reverse=True)
    return active, expired_recent


def commit_files_to_board(
    files: dict[str, bytes],
    message: str,
    *,
    push: bool = True,
    max_retries: int = 5,
) -> tuple[str, bool, str]:
    """Commit files (path -> bytes) onto agent-board without touching working tree.

    Returns (commit_sha, pushed_ok, push_note).
    """
    last_err = ""
    for attempt in range(max_retries):
        if push:
            fetch_board()
        remote_sha = ref_sha(REMOTE_REF)
        local_sha = ref_sha(LOCAL_REF)
        parent = remote_sha or local_sha
        # If local is ahead of remote (e.g. previous offline posts), preserve local_sha
        if remote_sha and local_sha and remote_sha != local_sha:
            anc = run_git(["merge-base", "--is-ancestor", remote_sha, local_sha], check=False)
            if anc.returncode == 0:
                parent = local_sha

        fd, tmp_idx = tempfile.mkstemp(prefix="board-idx-")
        os.close(fd)
        os.unlink(tmp_idx)  # git read-tree / update-index expects fresh or valid index
        env_extra = {"GIT_INDEX_FILE": tmp_idx}
        try:
            if parent:
                run_git(["read-tree", parent], env_extra=env_extra)
            for rel_path, content in files.items():
                blob = run_git(["hash-object", "-w", "--stdin"], input_bytes=content).stdout.decode("utf-8").strip()
                run_git(
                    ["update-index", "--add", "--cacheinfo", f"100644,{blob},{rel_path}"],
                    env_extra=env_extra,
                )
            tree = run_git(["write-tree"], env_extra=env_extra).stdout.decode("utf-8").strip()
        finally:
            if os.path.exists(tmp_idx):
                os.unlink(tmp_idx)

        commit_args = ["commit-tree", tree, "-m", message]
        if parent:
            commit_args.extend(["-p", parent])
        commit_sha = run_git(commit_args).stdout.decode("utf-8").strip()
        run_git(["update-ref", LOCAL_REF, commit_sha])

        if not push:
            return commit_sha, False, "saved locally (--no-push)"

        push_proc = run_git(
            ["push", "-q", REMOTE, f"{commit_sha}:refs/heads/{BOARD_BRANCH}"],
            check=False,
            timeout=20,
        )
        if push_proc.returncode == 0:
            run_git(["update-ref", REMOTE_REF, commit_sha])
            return commit_sha, True, "pushed to origin/agent-board"

        last_err = push_proc.stderr.decode("utf-8", errors="replace").strip()
        # Retry only on non-fast-forward race; bail immediately if offline/auth error
        if "non-fast-forward" in last_err.lower() or "fetch first" in last_err.lower() or "rejected" in last_err.lower():
            time.sleep(0.3 + random.random() * 0.5)
            continue
        return commit_sha, False, f"saved locally, push failed ({last_err}); run 'tools/board.sh sync' when online"

    return commit_sha, False, f"saved locally after {max_retries} retries ({last_err}); run 'tools/board.sh sync'"


def build_readme() -> bytes:
    text = """# Agent Message Board (`agent-board`)

Append-only shared message board for all TELO AI sessions (Antigravity, Claude Code, local and cloud).

- Every post is a separate timestamped markdown file under `posts/` — zero merge conflicts.
- Do **not** check out this branch in a code worktree; interact via `tools/board.sh`:
  - `tools/board.sh read` — see active claims, recent ideas/decisions/notes, and recent completions
  - `tools/board.sh claim <ITEM> <lane> "<title>" --touches file1,file2` — claim a task before coding
  - `tools/board.sh post <idea|decision|note|handoff|question|blocker> "<title>"` — post detailed notes (body via `--body`, `--file`, or stdin)
  - `tools/board.sh done <ITEM> "<summary>"` — close a claim and record completion
  - `tools/board.sh release <ITEM> "<reason>"` — release a claim with handoff notes
  - `tools/board.sh show <id-or-item>` / `tools/board.sh search <query>` — read full notes
"""
    return text.encode("utf-8")


def format_post_file(
    *,
    kind: str,
    title: str,
    author: str,
    branch: str,
    lane: str = "",
    item: str = "",
    touches: str = "",
    ttl_hours: float | None = None,
    body: str = "",
) -> tuple[str, str, bytes]:
    now = dt.datetime.now(dt.timezone.utc)
    iso = now.strftime("%Y-%m-%dT%H:%M:%SZ")
    file_ts = now.strftime("%Y-%m-%dT%H-%M-%SZ")
    slug_src = f"{item}-{title}" if item else title
    post_id = f"{file_ts}-{kind}-{slugify(slug_src)}-{secrets.token_hex(2)}"
    rel_path = f"posts/{post_id}.md"

    lines = [
        "---",
        f"id: {post_id}",
        f"time: {iso}",
        f"kind: {kind}",
        f"title: {title}",
        f"author: {author}",
        f"branch: {branch}",
    ]
    if lane:
        lines.append(f"lane: {lane}")
    if item:
        lines.append(f"item: {item}")
    if touches:
        lines.append(f"touches: {touches}")
    if ttl_hours is not None:
        lines.append(f"ttl_hours: {ttl_hours:g}")
    lines.append("---")
    if body.strip():
        lines.append("")
        lines.append(body.strip())
    lines.append("")
    return post_id, rel_path, "\n".join(lines).encode("utf-8")


def read_body_arg(body: str | None, file_path: str | None) -> str:
    if file_path:
        with open(file_path, "r", encoding="utf-8") as fh:
            return fh.read()
    if body == "-":
        return sys.stdin.read()
    if body is not None:
        return body
    if not sys.stdin.isatty():
        return sys.stdin.read()
    return ""


def snippet_lines(body: str, max_lines: int = 3, max_chars: int = 240) -> tuple[list[str], bool]:
    if not body:
        return [], False
    raw_lines = [ln.rstrip() for ln in body.splitlines() if ln.strip()]
    truncated = len(raw_lines) > max_lines
    out: list[str] = []
    total = 0
    for ln in raw_lines[:max_lines]:
        if total + len(ln) > max_chars:
            rem = max(20, max_chars - total)
            out.append(ln[:rem].rstrip() + "...")
            truncated = True
            break
        out.append(ln)
        total += len(ln)
    return out, truncated


def render_board(
    posts: list[dict[str, Any]],
    *,
    sha: str | None,
    source: str,
    fetch_note: str,
    days: int,
    limit: int,
    kind_filter: str | None,
    compact: bool,
    show_all: bool,
) -> str:
    now = dt.datetime.now(dt.timezone.utc)
    lines: list[str] = []
    short_sha = sha[:7] if sha else "none"
    note_suffix = f" ({fetch_note})" if fetch_note else ""
    lines.append(f"=== AGENT MESSAGE BOARD ({source} @ {short_sha}{note_suffix}) ===")
    if not posts:
        lines.append("Board is empty. Post with: tools/board.sh post idea \"Title\"")
        return "\n".join(lines)

    active_claims, expired_claims = compute_claims(posts, now)

    if not kind_filter or kind_filter == "claim":
        lines.append("")
        lines.append(f"ACTIVE CLAIMS ({len(active_claims)}) — do not duplicate or overlap these files:")
        if not active_claims:
            lines.append("  (none)")
        else:
            for c in active_claims:
                tag = f"[{c['lane']}]" if c["lane"] else ""
                item = c["item"] or "?"
                rem = fmt_remaining(c.get("remaining_s", 0))
                age = fmt_age(c["time"], now)
                lines.append(
                    f"  * {item} {tag} — {c['title']} ({c['author']} on {c['branch'] or '?'}, {age}, {rem}) [{c['id']}]"
                )
                if c["touches"]:
                    lines.append(f"    touches: {', '.join(c['touches'])}")
                if c["body"] and not compact:
                    snips, trunc = snippet_lines(c["body"], max_lines=2, max_chars=200)
                    for s in snips:
                        lines.append(f"    {s}")
                    if trunc:
                        lines.append(f"    -> full note: tools/board.sh show {c['id']}")

        if expired_claims:
            lines.append("")
            lines.append(f"STALE / EXPIRED CLAIMS (<24h, unclosed — check worktree/branch before taking):")
            for c in expired_claims:
                age = fmt_age(c["time"], now)
                lines.append(
                    f"  ? {c['item'] or '?'} [{c['lane'] or '?'}] — {c['title']} ({c['author']} on {c['branch'] or '?'}, {age}) [{c['id']}]"
                )

    cutoff = None if show_all else (now - dt.timedelta(days=days))

    if not kind_filter or kind_filter in CONTENT_KINDS:
        wanted = {kind_filter} if kind_filter else set(CONTENT_KINDS)
        notes = [
            p
            for p in reversed(posts)
            if p["kind"] in wanted and (cutoff is None or (p["time"] and p["time"] >= cutoff))
        ]
        total_notes = len(notes)
        shown = notes if show_all else notes[:limit]
        lines.append("")
        label = kind_filter.upper() + "S" if kind_filter else "IDEAS, DECISIONS, QUESTIONS & NOTES"
        lines.append(f"{label} (showing {len(shown)} of {total_notes}, newest first):")
        if not shown:
            lines.append("  (none in window)")
        for p in shown:
            age = fmt_age(p["time"], now)
            ts_short = p["time"].strftime("%Y-%m-%d %H:%MZ") if p["time"] else "?"
            tags = [p["kind"].upper()]
            if p["lane"]:
                tags.append(p["lane"])
            if p["item"]:
                tags.append(p["item"])
            tag_str = "/".join(tags)
            lines.append(f"  - [{tag_str}] {p['title']}  ({ts_short}, {age}, by {p['author']})")
            lines.append(f"    id: {p['id']}")
            if p["body"]:
                snips, trunc = snippet_lines(
                    p["body"],
                    max_lines=1 if compact else 3,
                    max_chars=140 if compact else 280,
                )
                for s in snips:
                    lines.append(f"    {s}")
                if trunc:
                    lines.append(f"    -> full note: tools/board.sh show {p['id']}")

    if not kind_filter or kind_filter in ("done", "handoff", "release"):
        wanted_done = {kind_filter} if kind_filter else {"done", "handoff", "release"}
        done_posts = [
            p
            for p in reversed(posts)
            if p["kind"] in wanted_done and (cutoff is None or (p["time"] and p["time"] >= cutoff))
        ]
        shown_done = done_posts if show_all else done_posts[: (6 if compact else 10)]
        lines.append("")
        lines.append(f"RECENTLY DONE / HANDOFFS (showing {len(shown_done)} of {len(done_posts)}, newest first):")
        if not shown_done:
            lines.append("  (none in window)")
        for p in shown_done:
            age = fmt_age(p["time"], now)
            ts_short = p["time"].strftime("%Y-%m-%d %H:%MZ") if p["time"] else "?"
            item = f" {p['item']}" if p["item"] else ""
            lane = f" [{p['lane']}]" if p["lane"] else ""
            lines.append(f"  - [{p['kind'].upper()}{item}{lane}] {p['title']}  ({ts_short}, {age})")
            if p["body"] and not compact:
                snips, trunc = snippet_lines(p["body"], max_lines=2, max_chars=220)
                for s in snips:
                    lines.append(f"    {s}")
                if trunc:
                    lines.append(f"    -> full note: tools/board.sh show {p['id']}")

    lines.append("")
    lines.append("Commands: tools/board.sh show <id> | search <q> | claim <ITEM> <lane> <title> | post <kind> <title> | done <ITEM> <title>")
    return "\n".join(lines)


def touches_overlap(a: list[str], b: list[str]) -> list[str]:
    norm_a = {x.strip().rstrip("/") for x in a if x.strip()}
    norm_b = {x.strip().rstrip("/") for x in b if x.strip()}
    hits: list[str] = []
    for x in sorted(norm_a):
        for y in norm_b:
            if x == y or x.startswith(y + "/") or y.startswith(x + "/"):
                hits.append(x)
                break
    return hits


def cmd_init(args: argparse.Namespace) -> int:
    ensure_repo()
    fetched, note = fetch_board()
    sha, source = best_board_ref()
    if sha:
        print(f"agent-board already exists ({source} @ {sha[:7]}).")
        return 0
    commit_sha, pushed, pnote = commit_files_to_board(
        {"README.md": build_readme()},
        "board: initialize agent-board",
        push=not args.no_push,
    )
    print(f"Initialized agent-board @ {commit_sha[:7]} ({pnote}).")
    return 0


def cmd_read(args: argparse.Namespace) -> int:
    ensure_repo()
    fetch_note = ""
    if not args.no_fetch:
        ok, note = fetch_board()
        if not ok and note:
            fetch_note = f"cached: {note}"
    posts, sha, source = load_all_visible_posts()
    print(
        render_board(
            posts,
            sha=sha,
            source=source,
            fetch_note=fetch_note,
            days=args.days,
            limit=args.limit,
            kind_filter=args.kind,
            compact=args.compact,
            show_all=args.all,
        )
    )
    return 0


def cmd_post(args: argparse.Namespace) -> int:
    ensure_repo()
    body = read_body_arg(args.body, args.file)
    author = detect_author(args.author)
    branch = args.branch or current_branch()
    post_id, rel_path, content = format_post_file(
        kind=args.kind,
        title=args.title,
        author=author,
        branch=branch,
        lane=args.lane or "",
        item=(args.item or "").upper(),
        touches=args.touches or "",
        body=body,
    )
    files = {rel_path: content}
    if not ref_sha(REMOTE_REF) and not ref_sha(LOCAL_REF):
        files["README.md"] = build_readme()
    commit_sha, pushed, pnote = commit_files_to_board(
        files,
        f"board({args.kind}): {args.title}",
        push=not args.no_push,
    )
    print(f"Posted {post_id} ({commit_sha[:7]}, {pnote})")
    return 0


def cmd_claim(args: argparse.Namespace) -> int:
    ensure_repo()
    if not args.no_push:
        fetch_board()
    posts, sha, _ = load_all_visible_posts()
    now = dt.datetime.now(dt.timezone.utc)
    active_claims, _ = compute_claims(posts, now)

    item = args.item.strip().upper()
    branch = args.branch or current_branch()
    new_touches = [t.strip() for t in (args.touches or "").split(",") if t.strip()]

    if not args.force:
        for c in active_claims:
            same_branch = bool(c["branch"] and c["branch"] == branch)
            if (c["item"] or "").upper() == item and not same_branch:
                rem = fmt_remaining(c.get("remaining_s", 0))
                print(
                    f"CLASH: {item} is already actively claimed by {c['author']} on branch '{c['branch']}' "
                    f"({fmt_age(c['time'], now)}, {rem}): {c['title']}\n"
                    f"Pick a different unclaimed item, or re-run with --force if you verified that session is abandoned.",
                    file=sys.stderr,
                )
                return 2
            if new_touches and c["touches"] and not same_branch:
                overlap = touches_overlap(new_touches, c["touches"])
                if overlap:
                    print(
                        f"CLASH: requested files ({', '.join(overlap)}) overlap active claim {c['item']} "
                        f"by {c['author']} on '{c['branch']}' ({c['title']}).\n"
                        f"Pick a non-overlapping task, or re-run with --force if intentional.",
                        file=sys.stderr,
                    )
                    return 2

    body = read_body_arg(args.body, args.file)
    author = detect_author(args.author)
    post_id, rel_path, content = format_post_file(
        kind="claim",
        title=args.title,
        author=author,
        branch=branch,
        lane=args.lane,
        item=item,
        touches=args.touches or "",
        ttl_hours=args.ttl,
        body=body,
    )
    files = {rel_path: content}
    if not sha:
        files["README.md"] = build_readme()
    commit_sha, pushed, pnote = commit_files_to_board(
        files,
        f"board(claim): {item} ({args.lane}) - {args.title}",
        push=not args.no_push,
    )
    print(f"Claimed {item} [{args.lane}] -> {post_id} ({commit_sha[:7]}, {pnote})")
    return 0


def cmd_close(args: argparse.Namespace, kind: str) -> int:
    ensure_repo()
    body = read_body_arg(args.body, args.file)
    author = detect_author(args.author)
    branch = args.branch or current_branch()
    item = args.item.strip().upper()
    title = args.title or (f"{item} finished" if kind == "done" else f"{item} released")
    post_id, rel_path, content = format_post_file(
        kind=kind,
        title=title,
        author=author,
        branch=branch,
        lane=args.lane or "",
        item=item,
        body=body,
    )
    files = {rel_path: content}
    if not ref_sha(REMOTE_REF) and not ref_sha(LOCAL_REF):
        files["README.md"] = build_readme()
    commit_sha, pushed, pnote = commit_files_to_board(
        files,
        f"board({kind}): {item} - {title}",
        push=not args.no_push,
    )
    verb = "Completed" if kind == "done" else "Released"
    print(f"{verb} {item} -> {post_id} ({commit_sha[:7]}, {pnote})")
    return 0


def cmd_show(args: argparse.Namespace) -> int:
    ensure_repo()
    if not args.no_fetch:
        fetch_board()
    posts, sha, _ = load_all_visible_posts()
    q = args.query.strip().lower()
    matches = [
        p
        for p in reversed(posts)
        if q in p["id"].lower() or q == p["item"].lower() or q in p["title"].lower()
    ]
    if not matches:
        print(f"No board post matching '{args.query}'.", file=sys.stderr)
        return 1
    shown = matches[: args.limit]
    for i, p in enumerate(shown):
        if i:
            print("\n" + "=" * 72 + "\n")
        print(p["raw"].rstrip())
    if len(matches) > len(shown):
        print(f"\n({len(matches) - len(shown)} more matching post(s); pass --limit N to see more)")
    return 0


def cmd_search(args: argparse.Namespace) -> int:
    ensure_repo()
    if not args.no_fetch:
        fetch_board()
    posts, sha, _ = load_all_visible_posts()
    q = args.query.strip().lower()
    now = dt.datetime.now(dt.timezone.utc)
    found = 0
    for p in reversed(posts):
        if q in p["raw"].lower():
            found += 1
            age = fmt_age(p["time"], now)
            print(f"[{p['kind'].upper()}] {p['title']} ({age}, id: {p['id']})")
            for ln in p["body"].splitlines():
                if q in ln.lower():
                    print(f"  > {ln.strip()[:160]}")
                    break
            if found >= args.limit:
                break
    if found == 0:
        print(f"No posts matching '{args.query}'.")
    return 0


def cmd_delta(args: argparse.Namespace) -> int:
    ensure_repo()
    if not args.no_fetch:
        fetch_board(timeout=6)
    sha, _ = best_board_ref()
    if not sha:
        print("HEAD none")
        return 0
    print(f"HEAD {sha}")
    since = (args.since or "").strip()
    if not since or since == sha:
        return 0
    # Verify since commit exists in history
    if not ref_sha(since):
        return 0
    diff = run_git(["diff", "--name-only", "--diff-filter=A", since, sha, "--", "posts"], check=False)
    if diff.returncode != 0:
        return 0
    new_paths = [p for p in diff.stdout.decode("utf-8").splitlines() if p.endswith(".md")]
    if not new_paths:
        return 0
    posts = {p["path"]: p for p in load_posts(sha)}
    now = dt.datetime.now(dt.timezone.utc)
    print(f"NEW_COUNT {len(new_paths)}")
    for rel in sorted(new_paths):
        p = posts.get(rel)
        if not p:
            continue
        age = fmt_age(p["time"], now)
        tags = [p["kind"].upper()]
        if p["lane"]:
            tags.append(p["lane"])
        if p["item"]:
            tags.append(p["item"])
        print(f"- [{'/'.join(tags)}] {p['title']} ({age}, by {p['author']}, id: {p['id']})")
        if p["touches"]:
            print(f"  touches: {', '.join(p['touches'])}")
        if p["body"]:
            snips, trunc = snippet_lines(p["body"], max_lines=4, max_chars=400)
            for s in snips:
                print(f"  {s}")
            if trunc:
                print(f"  -> full note: tools/board.sh show {p['id']}")
    return 0


def cmd_status(args: argparse.Namespace) -> int:
    ensure_repo()
    if not args.no_fetch:
        fetch_board()
    posts, sha, source = load_all_visible_posts()
    now = dt.datetime.now(dt.timezone.utc)
    active, expired = compute_claims(posts, now)
    print(f"head={sha[:7] if sha else 'none'} source={source} posts={len(posts)} active_claims={len(active)} expired_claims={len(expired)}")
    for c in active:
        print(f"claim\t{c['item']}\t{c['lane']}\t{c['branch']}\t{c['author']}\t{c['title']}")
    return 0


def cmd_sync(args: argparse.Namespace) -> int:
    ensure_repo()
    ok, note = fetch_board()
    if not ok and note != "remote branch not initialized yet":
        raise BoardError(f"Cannot fetch origin/agent-board: {note}")
    remote_sha = ref_sha(REMOTE_REF)
    local_sha = ref_sha(LOCAL_REF)
    if not local_sha:
        print("No local agent-board commits to sync.")
        return 0
    if remote_sha == local_sha:
        print(f"agent-board is already in sync ({remote_sha[:7]}).")
        return 0
    if not remote_sha:
        run_git(["push", "-q", REMOTE, f"{local_sha}:refs/heads/{BOARD_BRANCH}"])
        run_git(["update-ref", REMOTE_REF, local_sha])
        print(f"Pushed local agent-board ({local_sha[:7]}) to origin.")
        return 0
    # Check if local is a clean fast-forward ahead of remote
    if run_git(["merge-base", "--is-ancestor", remote_sha, local_sha], check=False).returncode == 0:
        run_git(["push", "-q", REMOTE, f"{local_sha}:refs/heads/{BOARD_BRANCH}"])
        run_git(["update-ref", REMOTE_REF, local_sha])
        print(f"Fast-forwarded origin/agent-board to {local_sha[:7]}.")
        return 0
    # Diverged: collect posts present in local_sha that are missing in remote_sha and replay them
    local_posts = load_posts(local_sha)
    remote_paths = {p["path"] for p in load_posts(remote_sha)}
    missing_files = {p["path"]: p["raw"].encode("utf-8") for p in local_posts if p["path"] not in remote_paths}
    if not missing_files:
        run_git(["update-ref", LOCAL_REF, remote_sha])
        print(f"Local agent-board had no unique posts; synced to {remote_sha[:7]}.")
        return 0
    # Reset local ref to remote and commit missing files cleanly
    run_git(["update-ref", LOCAL_REF, remote_sha])
    commit_sha, pushed, pnote = commit_files_to_board(
        missing_files,
        f"board(sync): replay {len(missing_files)} offline post(s)",
        push=True,
    )
    print(f"Synced {len(missing_files)} local post(s) -> {commit_sha[:7]} ({pnote}).")
    return 0


def build_parser() -> argparse.ArgumentParser:
    p = argparse.ArgumentParser(
        prog="tools/board.sh",
        description="Shared Git message board (agent-board branch) for cross-session coordination.",
    )
    sub = p.add_subparsers(dest="cmd", required=True)

    p_init = sub.add_parser("init", help="Initialize the agent-board orphan branch if missing.")
    p_init.add_argument("--no-push", action="store_true")

    p_read = sub.add_parser("read", help="Display active claims, recent ideas/decisions/notes, and recent completions.")
    p_read.add_argument("--days", type=int, default=14, help="Window in days for notes/completions (default: 14).")
    p_read.add_argument("--limit", type=int, default=20, help="Max ideas/notes to display (default: 20).")
    p_read.add_argument("--kind", choices=VALID_KINDS, help="Filter to a single post kind.")
    p_read.add_argument("--compact", action="store_true", help="Compact output for session-start injection.")
    p_read.add_argument("--all", action="store_true", help="Show all posts without day/limit cutoff.")
    p_read.add_argument("--no-fetch", action="store_true", help="Read local cache without fetching origin.")

    p_post = sub.add_parser("post", help="Post an idea, decision, note, handoff, question, or blocker.")
    p_post.add_argument("kind", choices=("idea", "decision", "note", "handoff", "question", "blocker"))
    p_post.add_argument("title", help="Short descriptive title.")
    p_post.add_argument("--item", help="Related build item id (e.g. NET1, AGE1).")
    p_post.add_argument("--lane", help="Lane (gameplay, geometry, infra, design).")
    p_post.add_argument("--touches", help="Comma-separated files/areas relevant to this post.")
    p_post.add_argument("--author", help="Author label (auto-detected by default).")
    p_post.add_argument("--branch", help="Override recorded branch name.")
    p_post.add_argument("--body", help="Detailed markdown body (or '-' to read stdin).")
    p_post.add_argument("--file", help="Path to markdown file for the body.")
    p_post.add_argument("--no-push", action="store_true")

    p_claim = sub.add_parser("claim", help="Claim a task before starting work (refuses if actively claimed/overlapping).")
    p_claim.add_argument("item", help="Item id or short slug (e.g. AGE1, NET1, INBOX-FOO).")
    p_claim.add_argument("lane", help="Lane (gameplay, geometry, infra, design).")
    p_claim.add_argument("title", help="One-line summary of what you are doing.")
    p_claim.add_argument("--touches", help="Comma-separated key files/areas you expect to edit.")
    p_claim.add_argument("--ttl", type=float, default=4.0, help="Claim expiry in hours (default: 4).")
    p_claim.add_argument("--author", help="Author label.")
    p_claim.add_argument("--branch", help="Override recorded branch name.")
    p_claim.add_argument("--body", help="Detailed plan/notes (or '-' for stdin).")
    p_claim.add_argument("--file", help="Path to markdown file for body.")
    p_claim.add_argument("--force", action="store_true", help="Override an existing claim/overlap check.")
    p_claim.add_argument("--no-push", action="store_true")

    p_done = sub.add_parser("done", help="Mark a claimed item finished and record completion summary.")
    p_done.add_argument("item", help="Item id being finished.")
    p_done.add_argument("title", nargs="?", default="", help="One-line completion summary.")
    p_done.add_argument("--lane", help="Lane (gameplay, geometry, infra, design).")
    p_done.add_argument("--author", help="Author label.")
    p_done.add_argument("--branch", help="Override recorded branch name.")
    p_done.add_argument("--body", help="Detailed completion/handoff notes (or '-' for stdin).")
    p_done.add_argument("--file", help="Path to markdown file for body.")
    p_done.add_argument("--no-push", action="store_true")

    p_rel = sub.add_parser("release", help="Release an active claim without finishing (e.g. paused/split).")
    p_rel.add_argument("item", help="Item id being released.")
    p_rel.add_argument("title", nargs="?", default="", help="Reason / where you left off.")
    p_rel.add_argument("--lane", help="Lane.")
    p_rel.add_argument("--author", help="Author label.")
    p_rel.add_argument("--branch", help="Override recorded branch name.")
    p_rel.add_argument("--body", help="Detailed handoff notes (or '-' for stdin).")
    p_rel.add_argument("--file", help="Path to markdown file for body.")
    p_rel.add_argument("--no-push", action="store_true")

    p_show = sub.add_parser("show", help="Show the full markdown text of post(s) matching an ID, item, or title.")
    p_show.add_argument("query", help="Post ID (or substring), item ID, or title substring.")
    p_show.add_argument("--limit", type=int, default=3, help="Max posts to display (default: 3).")
    p_show.add_argument("--no-fetch", action="store_true")

    p_search = sub.add_parser("search", help="Search all board posts (titles, metadata, full bodies).")
    p_search.add_argument("query", help="Case-insensitive search text.")
    p_search.add_argument("--limit", type=int, default=15)
    p_search.add_argument("--no-fetch", action="store_true")

    p_delta = sub.add_parser("delta", help="Print HEAD SHA and any posts added since a given commit SHA.")
    p_delta.add_argument("since", nargs="?", default="", help="Previous HEAD SHA.")
    p_delta.add_argument("--no-fetch", action="store_true")

    p_status = sub.add_parser("status", help="Compact machine-readable status of active claims.")
    p_status.add_argument("--no-fetch", action="store_true")

    sub.add_parser("sync", help="Replay any offline local agent-board posts onto origin/agent-board.")
    return p


def main(argv: list[str] | None = None) -> int:
    parser = build_parser()
    args = parser.parse_args(argv)
    try:
        if args.cmd == "init":
            return cmd_init(args)
        if args.cmd == "read":
            return cmd_read(args)
        if args.cmd == "post":
            return cmd_post(args)
        if args.cmd == "claim":
            return cmd_claim(args)
        if args.cmd == "done":
            return cmd_close(args, "done")
        if args.cmd == "release":
            return cmd_close(args, "release")
        if args.cmd == "show":
            return cmd_show(args)
        if args.cmd == "search":
            return cmd_search(args)
        if args.cmd == "delta":
            return cmd_delta(args)
        if args.cmd == "status":
            return cmd_status(args)
        if args.cmd == "sync":
            return cmd_sync(args)
    except BoardError as exc:
        print(f"board error: {exc}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
