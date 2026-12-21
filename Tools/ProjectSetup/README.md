# ProjectSetup 개인용 설명서

혼자 만드는 Unity 프로젝트에 Claude Code · Git · Husky.Net 하네스를 설치한다. 팀 프로젝트에는 팀용 키트를 쓴다.

## 설치

1. 이 폴더의 `setup.bat`과 `Tools` 폴더를 Unity 프로젝트 루트(`Assets`가 있는 폴더)에 복사한다.
2. 프로젝트를 Unity 에디터로 열어 둔다.
3. `setup.bat`을 더블클릭한다.
4. URP나 TMP가 없던 프로젝트면 Unity 창으로 돌아간다. 자동으로 적용된다.

| 명령 | 하는 일 |
| --- | --- |
| `setup.bat` | 규칙·훅 설치, Git 저장소 준비, Unity CLI·MCP 연결, 검증 |
| `setup.bat -Publish` | 위 작업 뒤 첫 커밋을 만들고 비공개 GitHub 저장소에 올린다 |
| `setup.bat -ScriptDir "Assets/01_Script"` | 코드 검사 폴더를 바꾼다. 기본값 `Assets/02_Scripts` |
| `setup.bat -SkipUnity` | Unity CLI 단계를 건너뛴다 |
| `setup.bat -Force` | 검사·훅·워크플로 파일을 템플릿으로 덮어쓴다. `CLAUDE.md`, `AGENTS.md`, `GEMINI.md`, `Docs/코드스타일_*.md`, 에디터 도구는 덮어쓰지 않는다 |

여러 번 실행해도 된다. 이미 있는 파일은 유지하고, `.gitignore`와 `.gitattributes`는 빠진 줄만 더한다.

## 미리 필요한 것

- Git, .NET SDK(Runtime 아님)
- `-Publish`를 쓸 때: GitHub CLI 로그인(`gh auth login`)
- 커밋 검사: 프로젝트 버전의 Unity가 Hub 기본 위치(`Program Files/Unity/Hub/Editor/<버전>`)에 있고, 프로젝트를 한 번 열어 `Library/ScriptAssemblies`가 생긴 상태. 다른 위치에 설치했으면 환경 변수 `UnityEditorDir`에 Editor 폴더를 지정한다

## 설치 뒤 직접 하는 일

1. Rider에서 `Ctrl + Esc`로 Claude Code를 열고 로그인, 폴더 신뢰, `manual mode` 확인
2. Claude Code를 다시 열고 `/mcp`에서 `unity-editor-mcp` 연결 확인
3. 네임스페이스 사용 여부(규칙서 2.11)를 정해 `CLAUDE.md`, `AGENTS.md`의 규칙서 예외에 적음.
4. Gemini 리뷰를 쓰려면 `gh secret set GEMINI_API_KEY`로 키를 등록한다. 없으면 리뷰 작업만 실패로 표시된다

## 개인 도구 켜고 끄기

Unity 메뉴 `Tools > 개인 도구 설정`에서 바꾼다. Play할 때 씬 자동 저장, U, Alt+←/→, Shift+F2를 각각 켜고 끈다. 처음에는 모두 켜져 있다.

## Push하면 GitHub에서 도는 것

| 작업 | 시점 | 결과 |
| --- | --- | --- |
| 코드 규칙 검사 `code-style.yml` | `.cs`나 검사 설정이 바뀐 Push마다 | Actions 성공·실패 |
| Gemini 리뷰 `gemini-push-review.yml` | `.cs`가 바뀐 Push마다 | 커밋 댓글과 Actions 요약 |
| Unity 테스트·빌드 `unity-build-test.yml` | main에 Push할 때 | 저장소에 Unity 라이선스를 등록했을 때만 돈다. 없으면 건너뛴다 |

## 만드는 파일

| 파일 | 역할 |
| --- | --- |
| `.gitignore`, `.gitattributes` | Unity 생성 파일 제외, 줄바꿈 정리 |
| `.editorconfig` | 코드 규칙 기준(이름, 중괄호, var) |
| `Tools/Lint/Lint.csproj` | 검사 대상을 게임 스크립트 폴더로 제한. Unity DLL을 참조해 Unity 타입의 var 규칙도 판정 |
| `.config/dotnet-tools.json` | Husky.Net 버전 고정 |
| `.husky/pre-commit` | 바이너리 씬 차단, 500줄 넘은 파일 증가 차단, `Find` 계열과 주석 규칙 위반 차단, Unity 참조 확인, 코드 규칙 검사 |
| `.husky/commit-msg` | `type: 설명` 형식과 본문 1줄 이상 검사 |
| `CLAUDE.md` | 공통 규칙. 코드를 쓰기 전에 코드스타일 요약을 읽게 한다 |
| `AGENTS.md` | Codex · Antigravity용 규칙. `CLAUDE.md`와 같은 내용이며 제목만 다르다 |
| `GEMINI.md` | Gemini 리뷰 지침. `CLAUDE.md`와 코드스타일 요약을 불러온다 |
| `Docs/코드스타일_규칙서.md` | 코드 규칙 원본. 판단이 애매할 때 해당 번호 항목만 읽는다 |
| `Docs/코드스타일_요약.md` | AI가 코드를 쓰기 전에 읽고 따르는 코드 규칙 요약 |
| `.claude/hooks/require-style-read.sh` | Claude가 코드스타일 요약과 `.editorconfig`를 읽기 전에는 `.cs` 쓰기와 수정을 막는 훅. 세션에서 한 번 읽으면 통과 |
| `.claude/settings.json` | 위 훅을 연결. 이미 있으면 유지하므로, 기존 설정에는 훅 항목을 직접 더한다 |
| `<검사 폴더>/Editor/*.cs` | `Tools > 개인 도구 설정`에서 켜고 끄는 도구, URP·TMP 적용, TMP 동적 폰트 글자 캐시 정리(미리 채운 글자가 필요한 폰트는 Static으로 둔다) |
| `<검사 폴더>/Editor/KeyPose/` | Humanoid 키 자세 편집과 클립 굽기. `Tools/Animation/Key Pose Editor`, 대상은 Create > Animation > Key Pose Target으로 만든다 |
| `<검사 폴더>/Editor/Verification/` | 사람이 판정하는 검증 목록. AI가 `Docs/Verify/checklist.json`에 항목을 넣고, `Tools/검증 목록` 창에서 실행·통과·실패를 누르면 `results.json`에 남는다. 장면 준비는 `[VerifySetup("이름")]` static 함수로 만든다 |
| `.github/workflows/*.yml` | 위 표의 GitHub Actions |

## 주의사항

- 상위 폴더가 이미 Git 저장소면 설치가 중단된다.
- 스크립트 폴더가 `Assets/02_Scripts`가 아니면 처음부터 `-ScriptDir`을 준다. 나중에 바꾸면 `-ScriptDir 새경로 -Force`로 다시 실행한다.
- 다른 PC에서 Clone한 직후에는 훅이 꺼져 있다. `setup.bat`을 한 번 실행한다.
- 커밋 메시지는 `type: 설명` 다음에 빈 줄을 두고 이유 본문을 1줄 이상 쓴다. 예: 제목 `feat: 점프 구현`, 본문 `발판을 오르기 위해`
- 500줄을 넘은 `.cs` 파일은 더 늘리면 커밋이 막힌다. 예외는 `// 줄 수 예외: 이유`를 적는다(규칙서 2.2).
- 씬은 Force Text(YAML)로 저장한다. 바이너리 씬은 커밋이 막힌다.
- `git commit --no-verify`로 훅을 건너뛰지 않는다.
- GitHub 검사 환경에는 Unity가 없어 Unity 타입의 var 규칙은 로컬 훅에서만 판정된다.
- Push마다 Gemini API를 한 번 부른다. 작은 커밋은 모아서 Push한다.
- `CLAUDE.md`는 지침만 적는다. "아직 없음" 같은 상태는 금방 틀어지므로 적지 않는다.

## Unity 라이선스

- 게임을 만드는 각자 PC에는 Unity Hub에 로그인하면 무료 Personal 라이선스가 적용된다. 따로 등록할 것은 없다.
- GitHub 서버에서 자동으로 테스트하고 빌드하려면 저장소 시크릿에 `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`를 등록한다. 쓰지 않아도 개발에는 지장이 없다.
