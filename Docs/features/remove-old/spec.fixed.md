# 옛 기능 걷어내기 확정 스펙

정의서는 노션 작업 「옛 기능 걷어내기」(순서 63)와 [기획서 v2.3](https://app.notion.com/p/43ecf62476408164a665da7b18656c04) 18절 「빼는 것」이다.

선행 작업은 「새 판 저장과 이어하기」다. develop 머지 여부로 확인한 뒤 착수한다.

## 목적과 기준

- 목적: 새 게임만 남겨, 뒤 작업이 옛 규칙과 섞이지 않게 한다.
- 완료 기준: 방침, 작전, 바퀴 보상, 합성 창, 지휘 강화가 화면과 코드에서 사라지고 오류가 없다.
- 기준 A: 새 게임의 화면과 동작은 걷어내기 전과 같다.
- 기준 B: 뒤 작업이 쓸 것은 옛 코드에 기대지 않는 모습으로 남긴다.

## 결정

| 결정 | 근거 | 보이면 틀린 것 |
| --- | --- | --- |
| 다섯 기능만 떼지 않고 옛 게임을 통째로 지운다. 다섯 기능이 `Organization`과 `RunDirector`에 얽혀 있고, 새 화면은 둘을 쓰지 않는다 | 완료 기준, 목적 | `RunDirector`나 `Organization`이 남아 있다 |
| 씬의 옛 물건은 끄지 않고 지운다 | 완료 기준 | 씬에 꺼진 옛 물건이나 Missing Script가 있다 |
| 최종 결산 화면과 기록 확정은 남긴다. 옛 코드에 닿은 부분만 끊는다 | 기준 B. 「지구 한탕」이 쓴다 | 결산 화면이나 랭킹 코드가 사라졌다 |
| 박자 판정(`BeatJudge`, `BeatResult`)은 시험과 함께 남긴다. 박자 화면은 지운다 | 기준 B. 지구는 박자에 맞춰 든다 | 박자 시험이 사라졌다 |
| 게임은 가격표에서 새 게임이 쓰는 값만 읽는다. 서버의 옛 값은 지우지 않는다 | 되돌릴 수 있어야 한다 | 옛 값이 없는 가격표에서 입장이 막힌다. 서버 행이 바뀌었다 |
| 그림과 글꼴 파일은 지우지 않는다 | 뒤 작업이 원화를 쓴다. 씬이 쓰지 않는 그림은 빌드에 들어가지 않는다 | `Assets/04_Sprites`나 `Assets/07_Fonts`의 파일이 지워졌다 |
| 지운 것은 커밋 이력에서 되살린다. 따로 복사해 두지 않는다 | 코드스타일 규칙서 6.8 | 옛 코드가 주석이나 보관 폴더로 남아 있다 |

## 지울 것

2026-12-22 develop에서 `HeistScreen`과 `LoginPanel`이 닿는 코드를 따라가 나눈 목록이다. 선행 작업들이 이 가운데 하나를 쓰기 시작했으면 그것은 남긴다.

### 코드

| 폴더 | 지울 클래스 |
| --- | --- |
| Infrastructure | ProgressRepository |
| InGame | AntMotor, AssistInputReader, AssistTargetFinder, BeatDirector, CargoCarrier, CarrierRoster, CommandWaves, GatherRing, ProgressSaver, RunDirector, TimeScalePause |
| OutGame/Domain | AntGrade, AntKind, AntKindRule, AutoCommand, AutoHire, AutoMerge, Card, CardAbility, CardDeck, CommandFailure, CommandLevels, CommandUpgrade, Delivery, EarthOperation, GradeRule, HirePolicy, HoldCommand, MergePair, MergeQueue, Organization, ProgressSnapshot, RecentRevenue, Recruitment, RunRules, SegmentEffect, SegmentReward, Squad, StageRule, ZoomRule |
| Presentation | AntGlowView, AntView, BackgroundView, BeatView, ButtonAvailabilityView, CameraZoom, CardSelectView, CommandTrailView, CommandUpgradePanel, FirstClickHint, HoverScale, HudView, LeafShadowView, MergePanel, MoneyPopupView, OperationPanel, PolicyPanel, RingPulseView, RingTrigger, SegmentView, TargetView, UndergroundView, WheelView |
| Tests/EditMode | AutoCommandTests, AutoHireTests, AutoMergeTests, CardSelectTests, CommandUpgradeTests, FinalResultTests, HoldCommandTests, ManualMergeTests, OrganizationTests, RecentRevenueTests, SegmentRewardTests, ZoomRuleTests, Infrastructure/ProgressRepositoryTests |

### 씬 `SampleScene`

- 맨 위 물건: BlackMarket, UndergroundView, BackgroundView, BeatDirector, MoneyPopupView, Backgrounds, SaleRingPulseView, MergeRingPulseView, BeatRingPulseView, Target, RunDirector, CommandTrailView, FirstClickHint, LeafShadowView, LeafShadow, Market, PF_HudView
- `Main Camera`에서는 `CameraZoom` 컴포넌트만 뗀다. 카메라는 남긴다.

### 프리팹과 재질

- `PF_AntMotor`, `PF_HudView`, `M_MoneyPopup`

## 남기고 고칠 것

| 대상 | 고칠 것 |
| --- | --- |
| RunFinisher | `RunDirector`와 `ProgressSaver` 연결을 뗀다. 밖에서 부르는 시작 함수 하나를 연다. 이 함수는 마지막 저장이 서버에 남고 저장이 멈춘 뒤에 불러야 한다고 주석에 적는다. 확정과 다시 보내기는 그대로다. 씬에서는 `ResultPanel` 물건으로 옮긴다 |
| ResultPanel | `RunDirector`와 `ProgressSnapshot` 연결을 뗀다. 여는 함수는 개미 수를 받아 군단을 그린다. 총매출, 최대 군단 규모, 성숙 글자는 코드와 씬에서 지운다. 도장, 기록, 닉네임, 랭킹, 새 판, 로그아웃은 그대로다 |
| GameConfig | `hire`, `ants`, `grades`, `upgradePriceMultipliers`와 `stages`의 `piecePrice`, `requiredStrength`, `bodyPrice`를 읽고 검사하는 곳, `CreateRunRules`를 지운다. 버전, 다섯 칸, 새 값의 검사는 남긴다 |
| GameConfigRepository | 조회 항목에서 위 네 키를 뺀다. 버전을 골라 받는 조회도 같이 고친다 |
| GameConfigTests | 옛 규칙 시험을 지우고, 옛 값이 없는 응답을 읽는 시험을 하나 둔다 |

- 그대로 남기는 것: FinishStatus, SaveStatus, RunRecord, RankingEntry, RunRecordRepository, BeatJudge, BeatResult, Money, HoldButton과 그 시험.
- 결산 화면은 이 작업 뒤 「지구 한탕」까지 아무도 열지 않는다. 결산에 보일 값도 그 작업이 정한다.
- 새 클래스는 만들지 않는다. 남는 클래스의 이름과 폴더는 바꾸지 않는다.

## 문서

- `Docs/구조도.md`: 지운 클래스의 줄, 그림, 절을 지운다. 결산 절은 고친 연결로 맞춘다.
- `Docs/육안확인_목록.md`: 옛 게임에서만 볼 수 있는 줄을 지운다. 로그인 화면 구성, 장물 떨구기, 세 묶음 상점과 그 뒤 새 게임의 줄은 남긴다.
- `Docs/features`의 옛 스펙과 노션 사본은 고치지 않는다. v2.3이 우선한다고 [기획 범위](../../01_기획_범위.md)에 적혀 있다.

## 순서

1. 최신 develop에서 위 목록의 클래스마다 새 게임의 코드, 씬, 프리팹이 쓰는지 다시 찾는다. 쓰면 목록에서 뺀다.
2. 스크립트가 살아 있을 때 Editor에서 `RunFinisher`를 옮기고, 씬의 옛 물건과 `CameraZoom`을 지우고 저장한다. 순서를 바꾸면 Missing Script가 남는다.
3. 남길 코드의 연결을 끊고, 옛 코드와 시험과 프리팹을 `.meta`와 함께 지운다.
4. 문서를 맞춘다.

## 구현할 때 확인

- 「구역 넓히기」가 `CameraZoom`이나 `ZoomRule`을 고쳐 쓰는지. 쓰면 남긴다.
- 「돈 줍기」가 `M_MoneyPopup`을 쓰는지. 쓰면 남긴다.
- 「새 판 저장과 이어하기」의 `HeistSaver`가 `ProgressSaver`나 `ProgressRepository`를 부르는지. 부르면 지우지 말고 block으로 알린다.

## 확인

- `Tools/Dev/verify.sh`: 컴파일되고 남은 EditMode 시험이 통과한다.
- 찾기: 지운 클래스 이름이 `Assets`의 코드에 없다. 지운 `.meta`의 guid가 씬, 프리팹, 에셋에 없다.
- 씬: Missing Script와 비어 있는 연결이 없다. `ResultPanel`의 `RunFinisher` 연결이 살아 있다.
- 플레이(로그인 없이 새 화면): 장물 놓기, 상점 구매, 돈 줍기, 구역 넓히기를 한 번씩 한다. Console에 오류가 없다. 1280x720으로 걷어내기 전과 뒤를 한 장씩 찍어 같은 화면인지 본다.
- 로그인 확인(block으로 대리인에게 넘긴다): 시험 계정으로 입장해 하던 판이 이어진다. 가격표 조회를 고쳤기 때문이다.

## AI가 정한 것

- 옛 게임을 통째로 지우기, 결산과 박자 판정 남기기, 옛 결산 글자 셋 지우기, 그림과 서버 값 남기기, 육안 확인 목록의 옛 줄 지우기.

## 사령관이 고를 것

없음.
