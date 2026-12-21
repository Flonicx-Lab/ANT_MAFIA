#!/usr/bin/env bash
# 열린 Unity 에디터를 새로 고치고, 장면 다시 불러오기 창을 닫고, 컴파일이 끝나면 EditMode 테스트 결과를 센다.
# 사용: Tools/Dev/verify.sh <에디터 포트> [프로젝트 폴더]   예: Tools/Dev/verify.sh 7801
set -u
PORT="${1:?에디터 포트가 필요합니다}"
PROJECT="${2:-$(pwd -W 2>/dev/null || pwd)}"
export PATH="$PATH:/c/Users/skku/AppData/Local/Unity/bin"
HERE="$(cd "$(dirname "$0")" && pwd)"

unity cmd eval --port "$PORT" --no-banner --timeout 15 -- 'UnityEditor.AssetDatabase.Refresh(); return 1;' >/dev/null 2>&1
for _ in $(seq 1 12); do
  powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/dismiss-reload-dialog.ps1")" -ProjectPath "$PROJECT" >/dev/null 2>&1
  state=$(unity cmd console status --port "$PORT" --no-banner --timeout 5 2>&1 | grep -o '"compiling":[a-z]*\|"compilationFailed":[a-z]*' | tr '\n' ' ')
  case "$state" in *'"compiling":false'*) break ;; esac
  sleep 4
done
echo "compile: $state"
case "$state" in *'"compiling":false'*) ;; *) echo "컴파일이 끝나지 않았습니다. 다시 실행하세요."; exit 2 ;; esac
out=$(unity cmd test run --port "$PORT" --no-banner --timeout 45 -- --mode EditMode 2>&1)
echo "passed=$(echo "$out" | grep -o '"status":"Passed"' | wc -l) failed=$(echo "$out" | grep -o '"status":"Failed"' | wc -l)"
