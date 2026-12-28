# ANT MAFIA

개미를 키워 물건을 훔치고, 마지막에는 달까지 훔치는 인크리멘탈 웹 게임입니다.

**[웹에서 바로 플레이하기](https://flonicx.itch.io/ant-mafia)**

| 항목 | 내용 |
| --- | --- |
| 역할 | 1인 개발 (클라이언트, 서버 연동) |
| 개발 기간 | 2026.12.21 ~ 12.24 (게임잼 3일) |
| 클라이언트 | Unity 6, C#, URP 2D |
| 서버 | Supabase |
| AI | Orca, Claude Code, Codex, Agy |

## 핵심 구현

- **AI 하네스:** 규칙을 읽기 전에는 AI가 코드를 고칠 수 없고, 규칙을 어긴 코드는 커밋되지 않습니다.
- **계층 분리:** 네 계층을 어셈블리로 나눠, 의존 방향을 어기면 컴파일 에러가 발생합니다.
- **자동 플레이 검증:** 화면 없이 게임 규칙만 실행해 밸런스를 128판씩 검사합니다.
- **서버 연동:** 진행 상황을 계정별로 저장하고, 클리어 시간은 서버가 계산합니다.

## 구조

폴더를 기능별로 나누고, 각 기능 안을 네 계층으로 나눴습니다.

```text
Assets/02_Scripts/
├─ Ant, Loot, Money, Shop, Zone, ...   기능
│  ├─ UI        화면 표시와 입력 전달
│  ├─ Manager   상태 관리와 실행 순서
│  ├─ Domain    게임 규칙 (Unity에 의존하지 않음)
│  └─ Infra     저장과 서버 통신
└─ Common      여러 기능이 함께 쓰는 코드
```

| 위치 | 내용 |
| --- | --- |
| [Assets/02_Scripts](Assets/02_Scripts) | 게임 코드 |
| [Assets/Tests](Assets/Tests) | 단위 테스트와 자동 플레이 |
| [.claude/hooks](.claude/hooks), [.husky](.husky) | AI 작업과 커밋을 검사하는 훅 |
| [Docs/features](Docs/features) | 구현 전에 확정한 기능별 스펙 |
| [Docs/코드스타일_규칙서.md](Docs/코드스타일_규칙서.md) | 코드 규칙 |

## 실행

Unity 6000.3.22f1로 프로젝트를 열고 `Assets/Scenes/SampleScene.unity`를 실행합니다.
