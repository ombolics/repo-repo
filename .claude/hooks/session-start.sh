#!/usr/bin/env bash
# SessionStart hook: make `dotnet test RepoMods.Core.slnf` work in Claude Code cloud sessions.
# Runs only in remote sessions; local machines are left alone. Idempotent and non-fatal.
set -uo pipefail

if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
  exit 0
fi

if ! command -v dotnet >/dev/null 2>&1; then
  echo "Installing .NET 8 SDK (apt)..." >&2
  (apt-get update -qq && apt-get install -y -qq dotnet-sdk-8.0) >&2 || {
    echo "Could not install dotnet-sdk-8.0; tests will not run in this session." >&2
    exit 0
  }
fi

cd "${CLAUDE_PROJECT_DIR:-.}" && dotnet restore RepoMods.Core.slnf >&2 || true
exit 0
