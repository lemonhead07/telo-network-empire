#!/usr/bin/env bash
# Shared Git message board across all AI sessions (docs/BOARD.md).
exec python3 "$(dirname "$0")/board.py" "$@"
