#!/usr/bin/env bash
set -euo pipefail
umask 077

root="$(cd "$(dirname "$0")/.." && pwd -P)"
target="$root/repos/Nager.SmtpServerCore"
revision=9b7e63fb69bc37ae340a980b02256a451b981e7a
tools="$root/tools/codex-security"
evidence="$root/artifacts/security-tools"
results="$root/artifacts/codex-security"

test "$(git -C "$target" rev-parse HEAD)" = "$revision"
test -z "$(git -C "$target" status --porcelain=v1)"

mkdir -p "$evidence" "$tools/state" "$results/standard" "$results/deep"
cp "$root/scripts/tool-inventory-npm/package.json" "$root/scripts/tool-inventory-npm/package-lock.json" "$tools/"
touch "$tools/npm-global.conf"

env -i PATH="$PATH" npm --userconfig=/dev/null --globalconfig="$tools/npm-global.conf" \
    --cache "$tools/npm-cache" --prefix "$tools" ci --registry=https://registry.npmjs.org \
    --ignore-scripts --no-audit --no-fund > "$evidence/npm-install.log" 2>&1

local_cli() {
    env -i PATH="$PATH" GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_NOSYSTEM=1 \
        CODEX_SECURITY_STATE_DIR="$tools/state" \
        sandbox-exec -D PROFILE_DIR="$HOME/.codex" \
        -p '(version 1) (allow default) (deny network*) (deny file-read* (subpath (param "PROFILE_DIR")))' \
        "$tools/node_modules/.bin/codex-security" "$@"
}

local_cli --version > "$evidence/codex-security-version.txt"
local_cli --help > "$evidence/codex-security-help.txt"
local_cli scan --help > "$evidence/codex-security-scan-help.txt"
local_cli info --json > "$evidence/codex-security-info.json"
jq -e '.cliVersion == "0.12.1"' "$evidence/codex-security-info.json" > /dev/null

preflight() {
    local mode="$1"
    shift
    local_cli scan "$target" --mode "$mode" --auth chatgpt --dry-run --json \
        --knowledge-base "$root/research/codex-security-knowledge.md" \
        --output-dir "$results/$mode/scan" "$@" > "$results/$mode/dry-run.json" \
        2> "$results/$mode/dry-run.stderr"

    jq -e --arg mode "$mode" '
        .dryRun == true and .mode == $mode and .target.kind == "repository"
        and .authentication.verified == false
    ' "$results/$mode/dry-run.json" > /dev/null
}

preflight standard
preflight deep --workers 4 --subagents 3 --stop-after-no-new 4 --max-discovery-runs 12 --max-time 60
jq -e '.workers == 4 and .subagents == 3 and .stopAfterNoNew == 4
    and .maxDiscoveryRuns == 12 and .maxTimeMinutes == 60' "$results/deep/dry-run.json" > /dev/null
