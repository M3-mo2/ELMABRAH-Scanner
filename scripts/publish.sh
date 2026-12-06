#!/usr/bin/env bash
# Publish this repository to GitHub and let Actions build + photograph it.
#
#   GITHUB_TOKEN=ghp_xxx ./scripts/publish.sh [owner] [repo-name]
#
# The token needs the `repo` scope (classic) or "Contents: read/write" +
# "Workflows: read/write" (fine-grained). Nothing secret is written to disk.
set -euo pipefail

TOKEN="${GITHUB_TOKEN:?set GITHUB_TOKEN first}"
OWNER="${1:-M3-mo2}"
NAME="${2:-elmabrah-scanner}"
API="https://api.github.com"

say() { printf '\n== %s\n' "$*"; }

say "who am I"
ME=$(curl -sS -H "Authorization: Bearer $TOKEN" "$API/user")
LOGIN=$(printf '%s' "$ME" | python3 -c 'import json,sys; print(json.load(sys.stdin).get("login",""))')
[ -n "$LOGIN" ] || { echo "token rejected: $ME"; exit 1; }
echo "token belongs to: $LOGIN"
[ "$LOGIN" = "$OWNER" ] || OWNER="$LOGIN"

say "create $OWNER/$NAME (public)"
curl -sS -o /tmp/repo.json -w "%{http_code}\n" -X POST \
  -H "Authorization: Bearer $TOKEN" -H "Accept: application/vnd.github+json" \
  "$API/user/repos" \
  -d "{\"name\":\"$NAME\",\"description\":\"ELMABRAH Scanner — radiograph enhancement for Windows 7\",\"private\":false,\"has_issues\":true,\"has_wiki\":false}"
python3 - <<'PY'
import json
d=json.load(open('/tmp/repo.json'))
print("repo:", d.get('full_name') or d.get('message'))
PY

say "push"
git remote remove origin 2>/dev/null || true
git remote add origin "https://x-access-token:${TOKEN}@github.com/${OWNER}/${NAME}.git"
git branch -M main
git push -u origin main

say "the workflow"
sleep 5
curl -sS -H "Authorization: Bearer $TOKEN" "$API/repos/$OWNER/$NAME/actions/runs?per_page=3" \
  | python3 -c 'import json,sys
d=json.load(sys.stdin)
for r in d.get("workflow_runs", [])[:3]:
    print(r["name"], r["status"], r["html_url"])'

cat <<EOF

Done. Watch it at: https://github.com/$OWNER/$NAME/actions
Artefacts when green:  elmabrah-portable (the Win7 zip) and elmabrah-screenshots (PNGs).
If the build is red, paste the failing step here and it will be fixed.
EOF
