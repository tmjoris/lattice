#!/usr/bin/env bash
# Runs every test suite in a real terminal, for the README screenshot.
cd "$(dirname "$0")/.."
run() { printf '\e[1;34m$\e[0m %s\n' "$*"; eval "$@"; echo; }
run "(cd pipeline && pytest -v --color=yes -p no:cacheprovider | grep -E 'PASSED|FAILED|passed|failed')"
run "dotnet test api/Lattice.slnx --no-build --nologo --logger 'console;verbosity=normal' | grep -E 'Passed|Failed|Total'"
run "(cd web && FORCE_COLOR=1 npx vitest run --reporter=verbose | grep -E '✓|✗|×|Tests')"
touch /tmp/tests-done
sleep 600
