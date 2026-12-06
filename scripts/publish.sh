#!/usr/bin/env bash
# Publish this repository to GitHub and let Actions build + photograph it.
#
#   GITHUB_TOKEN=ghp_xxx ./scripts/publish.sh [repo-name]
#
# The token needs `repo` (classic) or Contents:read/write + Workflows:read/write (fine-grained).
# Nothing secret is written into .git/config.
set -euo pipefail

TOKEN="${GITHUB_TOKEN:?set GITHUB_TOKEN first}"
NAME="${1:-ELMABRAH-Scanner}"
API="https://api.github.com"

cd "$(dirname "$(readlink -f "$0")")/.."

say() { printf '\n== %s\n' "$*"; }
auth=(-H "Authorization: Bearer $TOKEN" -H "Accept: application/vnd.github+json")

say "who am I"
LOGIN=$(curl -sS "${auth[@]}" "$API/user" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("login",""))')
[ -n "$LOGIN" ] || { echo "token rejected"; exit 1; }
echo "token belongs to: $LOGIN"

say "repository $LOGIN/$NAME"
CODE=$(curl -sS -o /tmp/repo.json -w "%{http_code}" "${auth[@]}" "$API/repos/$LOGIN/$NAME")
if [ "$CODE" = "200" ]; then
  echo "already exists — pushing into it"
else
  CODE=$(curl -sS -o /tmp/repo.json -w "%{http_code}" -X POST "${auth[@]}" "$API/user/repos" \
    -d "{\"name\":\"$NAME\",\"description\":\"ELMABRAH Scanner - radiograph enhancement for Windows 7\",\"private\":false,\"has_issues\":true,\"has_wiki\":false}")
  echo "create -> $CODE"
  [ "$CODE" = "201" ] || { cat /tmp/repo.json; exit 1; }
fi

say "push"
BASE64="$(printf 'x-access-token:%s' "$TOKEN" | base64 | tr -d '\n')"
git branch -M main
git -c "http.extraheader=AUTHORIZATION: basic $BASE64" \
    push --porcelain "https://github.com/$LOGIN/$NAME.git" main

say "workflows"
sleep 8
curl -sS "${auth[@]}" "$API/repos/$LOGIN/$NAME/actions/runs?per_page=3" \
  | python3 -c 'import json,sys
for r in json.load(sys.stdin).get("workflow_runs", [])[:3]:
    print("  ", r["name"], r["status"], r["html_url"])'

echo
echo "https://github.com/$LOGIN/$NAME"
echo "artefacts when green: elmabrah-portable (Win7 zip) and elmabrah-screenshots (PNGs)"
