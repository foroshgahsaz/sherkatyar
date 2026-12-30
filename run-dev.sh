#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/src/Modiresho.Web"
exec dotnet run --launch-profile http "$@"
