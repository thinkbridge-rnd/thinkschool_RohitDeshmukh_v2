#!/bin/bash
# Load test for GET /api/quotes. Start the API first, then run: scripts/load-test.sh [api address]
# Needs bombardier and the "sqlserver" container. It only reads data.
API=${1:-http://localhost:5071}

# How many times SQL Server has run a query on the Quotes table (the password stays inside the container).
queries() {
  docker exec sqlserver bash -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -W -h -1 -Q "
    SET NOCOUNT ON; SELECT ISNULL(SUM(s.execution_count), 0) FROM sys.dm_exec_query_stats s
    CROSS APPLY sys.dm_exec_sql_text(s.sql_handle) t WHERE t.text LIKE '"'%FROM \[Quotes\]%' ESCAPE '\'"'"'
}

# run <url> <bombardier options>: sends the load and prints one line of numbers.
run() {
  local url=$1 before after; shift
  before=$(queries)
  bombardier "$@" -l -o json -p r "$url" > /tmp/load-test.json
  after=$(queries)
  python3 - "$((after - before))" <<'PY'
import json, sys
r = json.load(open("/tmp/load-test.json"))["result"]; q = int(sys.argv[1]); p = r["latency"]["percentiles"]
n = r["req2xx"]; bad = r["req4xx"] + r["req5xx"] + r["others"]; s = r["timeTakenSeconds"]
print(f"requests {n:6}  failed {bad}  | {n/s:6.0f} requests/s | p50 {p['50']/1000:6.1f} ms  p99 {p['99']/1000:6.1f} ms"
      f" | SQL queries {q:6} ({q/s:6.0f}/s)")
PY
}

bombardier -c 50 -d 5s -o json -p r "$API/api/quotes" > /dev/null # warm up, not counted

echo "LOAD: 50 users ask for the first page for 10 seconds"
for i in 1 2 3; do run "$API/api/quotes" -c 50 -d 10s; done

echo "BURST: 100 users ask for the same page at the same moment, a page nobody asked for before"
for i in 1 2 3; do run "$API/api/quotes?page=$((RANDOM % 9 + 1))&size=$((RANDOM % 80 + 11))" -c 100 -n 100; done
