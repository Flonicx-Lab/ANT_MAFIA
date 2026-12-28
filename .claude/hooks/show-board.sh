#!/bin/bash
# 병렬 작업 특수보드를 AI의 대화에 넣는 훅. Claude와 Codex가 함께 쓴다.
# start: 세션을 시작하거나 대화가 압축된 뒤 항상 넣는다(SessionStart). prompt: 보드가 바뀌었을 때만 다시 넣는다(UserPromptSubmit).
# 작업 브랜치의 사본은 낡을 수 있어 원격 develop의 보드를 읽는다.

board_path='Docs/특수보드.md'
input=$(cat)
session_id=$(printf '%s' "$input" | grep -oE '"session_id"[[:space:]]*:[[:space:]]*"[^"]*"' | head -n 1 | sed -E 's/.*"([^"]*)"$/\1/')
marker_dir="${TEMP:-/tmp}/special-board"
marker="$marker_dir/${session_id:-unknown}"

cd "$(dirname "$0")/../.." || exit 0

notice=''
if ! GIT_TERMINAL_PROMPT=0 timeout 8 git fetch -q origin develop 2>/dev/null; then
    notice='주의: 원격에서 최신 보드를 받지 못했다. 아래는 마지막으로 받은 내용이다.'
fi

if ! board=$(git show "origin/develop:$board_path" 2>/dev/null); then
    board=$(cat "$board_path" 2>/dev/null)
    notice='주의: develop의 보드를 읽지 못했다. 아래는 이 브랜치의 사본이다. 비어 있으면 노션 특수보드를 직접 읽는다.'
fi

board_hash=$(printf '%s' "$board" | git hash-object --stdin)
if [ "$1" = 'prompt' ] && [ "$(cat "$marker" 2>/dev/null)" = "$board_hash" ]; then
    exit 0
fi

mkdir -p "$marker_dir" && printf '%s' "$board_hash" > "$marker"
printf '병렬 작업자는 아래 특수보드를 지킨다.\n%s\n\n%s\n' "$notice" "$board"
exit 0
