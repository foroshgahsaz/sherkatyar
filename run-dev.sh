#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")" && pwd)"
cd "$ROOT/src/Modiresho.Web"
echo "Starting Modiresho on http://localhost:5291 ..."
dotnet run --launch-profile http