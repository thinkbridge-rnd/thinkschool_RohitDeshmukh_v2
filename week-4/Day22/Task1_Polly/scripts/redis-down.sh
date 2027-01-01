#!/bin/bash
# What happens to GET /api/quotes when Redis is down? Start the API first, then run: scripts/redis-down.sh [api address]
# It stops the "redis" container for a moment and starts it again. It only reads quotes.
# Every request asks for a page nobody asked for before, so it is never in memory. Wait a minute between two runs.
API=${1:-http://localhost:5071}
SIZE=$((RANDOM % 5 + 10))
PAGE=0
trap 'docker start redis > /dev/null' EXIT

# one_by_one <count>: asks for new pages, one after the other, and prints the status and the time of each.
one_by_one() {
  for _ in $(seq "$1"); do
    PAGE=$((PAGE + 1))
    curl -s -o /dev/null -w "  page $PAGE: %{http_code} in %{time_total} s\n" "$API/api/quotes?page=$PAGE&size=$SIZE"
  done
}

echo "REDIS IS ON"
one_by_one 5

docker stop redis > /dev/null
echo "REDIS IS STOPPED"
one_by_one 10

echo "REDIS IS STOPPED, 50 users at the same moment, each wants a different page"
seq $((PAGE + 1)) $((PAGE + 50)) |
  xargs -P 50 -I{} curl -s -o /dev/null -w "%{http_code} %{time_total}\n" "$API/api/quotes?page={}&size=$SIZE" |
  sort -k2 -n | awk '{ if ($1 != 200) bad++; t[NR] = $2 } END { printf "  failed %d, fastest %.2f s, middle %.2f s, slowest %.2f s\n", bad, t[1], t[int(NR / 2)], t[NR] }'
PAGE=$((PAGE + 50))

docker start redis > /dev/null
echo "REDIS IS BACK"
one_by_one 5
