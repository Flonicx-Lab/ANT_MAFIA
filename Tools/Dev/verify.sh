#!/usr/bin/env bash
# 이 폴더의 열린 Unity 에디터에서 바뀐 파일을 읽고, 컴파일하고, EditMode 테스트를 돌린다.
# 컴파일이 실패하면 옛 코드로 테스트하지 않고 오류를 보여 주며 멈춘다.
# 사용: bash Tools/Dev/verify.sh
set -u
export PATH="$PATH:/c/Users/skku/AppData/Local/Unity/bin"
HERE="$(cd "$(dirname "$0")" && pwd)"
PROJECT="$(cd "$HERE/../.." && (pwd -W 2>/dev/null || pwd))"
# CLI는 / 로 적은 프로젝트 경로를 열린 에디터와 잇지 못할 수 있어 \ 로 바꾼다.
PROJECT_WIN="${PROJECT//\//\\}"

dismiss_dialog() {
  while :; do
    powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/dismiss-reload-dialog.ps1")" -ProjectPath "$PROJECT" >/dev/null 2>&1
    sleep 2
  done
}
dismiss_dialog &
DISMISSER=$!
trap 'kill "$DISMISSER" 2>/dev/null' EXIT

unity cmd asset refresh --project-path "$PROJECT_WIN" --no-banner --timeout 30 >/dev/null 2>&1
# 새로 읽기가 시작한 컴파일과 겹치면 명령이 거절되므로, 진짜 컴파일 오류가 아니면 1분까지 다시 한다.
SECONDS=0
while :; do
  compile=$(unity recompile --project-path "$PROJECT_WIN" --no-banner --timeout 100 2>&1) && break
  if echo "$compile" | grep -q 'CS[0-9]\{4\}' || [ "$SECONDS" -gt 60 ]; then
    echo "컴파일 실패. 테스트를 돌리지 않았다."
    echo "$compile" | tail -20
    exit 1
  fi
  sleep 3
done

tests=$(unity cmd test run --project-path "$PROJECT_WIN" --no-banner --result-only --timeout 90 -- --mode EditMode 2>&1)
passed=$(echo "$tests" | grep -c '"status": *"Passed"')
if [ "$passed" -eq 0 ]; then
  echo "컴파일 통과. 테스트 실패"
  echo "$tests" | grep '"message"' | sed 's/\\n/\n/g' | head -40
  exit 1
fi
echo "컴파일 통과. 테스트 통과 $passed"
