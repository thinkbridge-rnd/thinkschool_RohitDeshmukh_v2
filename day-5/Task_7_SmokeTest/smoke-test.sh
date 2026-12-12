#!/usr/bin/env bash
# Smoke test: every QuotesApi endpoint on a deployed URL, expected vs actual status, plus timing.
# Usage:  ./smoke-test.sh [base-url]
#         TOKEN="$(az account get-access-token --resource api://<api-client-id> --query accessToken -o tsv)" ./smoke-test.sh
# Without TOKEN only the anonymous checks run; write checks are SKIPPED. The token is never printed
# (curl reads the Authorization header from stdin, so it is not in the process list either).
set -uo pipefail

BASE="${1:-https://quotes-api.gentlebeach-bc7f03ed.centralindia.azurecontainerapps.io}"
pass=0; fail=0; skip=0
BODY_FILE="$(mktemp)"; trap 'rm -f "$BODY_FILE"' EXIT

# check <expected-status> <METHOD> <path> [json-body] [auth: none|token]
check() {
  local expected="$1" method="$2" path="$3" body="${4:-}" auth="${5:-none}"
  if [[ "$auth" == token && -z "${TOKEN:-}" ]]; then
    printf '%-5s %-7s %-48s expected %s  (needs TOKEN)\n' SKIP "$method" "$path" "$expected"; skip=$((skip+1)); return
  fi
  local args=(-s -o "$BODY_FILE" -w '%{http_code} %{time_total}' --max-time 60 -X "$method" "$BASE$path")
  [[ -n "$body" ]] && args+=(-H 'Content-Type: application/json' -d "$body")
  local out
  if [[ "$auth" == token ]]; then
    out=$(printf 'header = "Authorization: Bearer %s"\n' "$TOKEN" | curl -K - "${args[@]}")
  else
    out=$(curl "${args[@]}")
  fi
  local status="${out%% *}" secs="${out##* }"
  local verdict=PASS; [[ "$status" == "$expected" ]] || verdict=FAIL
  [[ $verdict == PASS ]] && pass=$((pass+1)) || fail=$((fail+1))
  printf '%-5s %-7s %-48s expected %s got %s  %5.0f ms\n' "$verdict" "$method" "$path" "$expected" "$status" "$(echo "$secs*1000" | bc)"
}

json() { python3 -c "import json,sys; print(json.load(open('$BODY_FILE'))$1)" 2>/dev/null; }

echo "# Smoke test of $BASE   ($(date -u +%Y-%m-%dT%H:%M:%SZ))"
echo "# token: $([[ -n "${TOKEN:-}" ]] && echo provided || echo none)"
echo

echo "## Health + anonymous reads"
check 200 GET  /health
check 200 GET  "/api/quotes"
check 200 GET  "/api/quotes?page=1&size=5"
check 404 GET  "/api/quotes/999999"
check 404 GET  "/api/collections/00000000-0000-0000-0000-000000000001"
check 404 GET  "/api/collections/00000000-0000-0000-0000-000000000001/quotes"

echo
echo "## Auth endpoints (anonymous)"
check 401 POST /api/auth/login   '{"email":"nobody@example.com","password":"wrong-password"}'
check 400 POST /api/auth/login   '{}'
check 401 POST /api/auth/refresh '{"refresh_token":"not-a-real-token"}'
check 204 POST /api/auth/logout  '{"refresh_token":"not-a-real-token"}'

echo
echo "## Writes without a token must be refused"
check 401 POST   /api/quotes      '{"author":"Ada","text":"no token"}'
check 401 DELETE /api/quotes/1
check 401 POST   /api/collections '{"name":"no token"}'

echo
echo "## Full write journey (needs TOKEN with quotes.write)"
if [[ -z "${TOKEN:-}" ]]; then
  echo "SKIP  create quote -> collection -> add item -> read -> delete everything (no TOKEN)"; skip=$((skip+11))
else
check 400 POST /api/quotes '{"author":"","text":""}' token
check 201 POST /api/quotes '{"author":"Grace Hopper","text":"The most dangerous phrase is: we have always done it this way."}' token
qid=$(json '["id"]'); qid="${qid:-0}"
check 200 GET  "/api/quotes/$qid"
check 201 POST /api/collections '{"name":"Smoke test"}' token
cid=$(json '["id"]'); cid="${cid:-00000000-0000-0000-0000-000000000000}"
check 200 GET  "/api/collections/$cid"
check 200 POST "/api/collections/$cid/items" "{\"quoteId\":$qid}" token
check 200 GET  "/api/collections/$cid/quotes"
check 204 DELETE "/api/collections/$cid/items/$qid" "" token
check 204 DELETE "/api/collections/$cid" "" token
check 204 DELETE "/api/quotes/$qid" "" token
check 404 GET  "/api/quotes/$qid"
fi

echo
echo "## Plain HTTP is redirected to HTTPS"
code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 30 "${BASE/https:/http:}/health")
[[ "$code" == 301 ]] && { echo "PASS  http://.../health -> 301"; pass=$((pass+1)); } || { echo "FAIL  http://.../health -> $code"; fail=$((fail+1)); }

echo
echo "# Result: $pass passed, $fail failed, $skip skipped"
[[ $fail -eq 0 ]]
