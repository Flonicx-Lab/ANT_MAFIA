# ANT MAFIA 기술 설계 문서

> 원본: [기술계약 v0.3](https://app.notion.com/p/43dcf62476408181aa18c120060e201b). 타입명과 폴더는 원본에서도 구현 제안이다.
> 기본 코딩·테스트 기준은 [코드스타일_규칙서.md](코드스타일_규칙서.md)를 따른다.

## 1. 기술 개요

- Unity 6000.3.22f1, URP 2D Renderer, 직교 카메라, PC Web
- 규칙서 예외: 2.11 네임스페이스를 쓰지 않는다. 10.2 커밋 종류에 asset, build, ci, revert 추가
- 학습 목표: 서버와 네트워크에 관한 기술 판단
- 서버: Supabase (2026-12-21 개발자 결정)
- 서버 선택 기록: 문제 서버를 무엇으로 할까 → 후보 Supabase → 내 예상 무난하게 연결되고 itch.io Web 빌드에서도 통신된다 → 선택 기준 무료로 충분하고 이미 써 본 경험이 있다 → 관측값(2026-12-22, Unity 에디터 플레이, 시험 계정) 로그인 유지, 기획표 조회, 진행 불러오기, 영입 차감, 5초 저장 확정, 다시 켠 뒤 복원이 모두 통과했다. 가입 요청은 서버에 닿아 이미 가입한 이메일로 거절됐다. 새 이메일 가입과 Web 빌드는 확인하지 않았다 → 판단은 개발자가 적는다

## 2. 모듈 경계

- 인게임은 컴포넌트 조합, 아웃게임은 UnityEngine에 의존하지 않는 순수 C# 경량 DDD

| 위치 (Assets/02_Scripts 아래) | 내용 |
| --- | --- |
| InGame | RunDirector, StageController, AntMotor, CargoCarrier, 입력, 자동화 |
| OutGame/Domain | Organization, Squad, Money, RunRecord |
| Presentation | 카메라, StageView, DeliveryPointView, AntView, HudView |
| Infrastructure | 인증, 기획표 조회, 저장 어댑터, 요청 대기열 |

- 테스트 어셈블리는 기본 어셈블리를 참조할 수 없다. 그래서 OutGame/Domain에 별도 asmdef(엔진 참조 없음)를 두고 EditMode 테스트가 참조한다. 이 항목은 원본에 없는 설계 제안이다.

```mermaid
classDiagram
    RunDirector --> StageController
    RunDirector --> Organization
    RunDirector --> AntMotor
    RunDirector --> CargoCarrier
    Organization *-- Squad
    Organization *-- Money
```

| 소유자 | 책임 |
| --- | --- |
| RunDirector | 입력과 자동 명령의 순서, 조율. 비용과 성장 수식 없음 |
| StageController | 해금, 구간, 집결, 박자, 완료 |
| Organization | 현금, 매출, 정산 ID, 조 명단, 예약, 카드, 강화의 유일한 변경 창구 |
| AntView, HudView | 확정 결과 표시. 연출에서 지급하지 않음 |

## 3. 호출 계약

| 호출 | 규칙 | 결과 |
| --- | --- | --- |
| Assist(cargoId, source) | 귀환 중인 짐만 | Assisted |
| SettleOnce(cargoId, type) | 화물별 1회 지급, 중복은 이벤트 생략 | Delivered(amount, balance) |
| Hire(kind) | 잔액 확인, 차감, 등록을 함께 확정 | Hired(squadId, cost) |
| ReserveMerge(a, b) | 등급과 중복 검사 | MergeReserved(id) |
| CompleteMerge(id) | 두 조 도착 후, 유효 예약만 1회 | Merged(newSquadId) |
| ApplyCard(choiceId, cardId) | 선택 기회당 1회 | CardApplied |
| Rally() | 근력 검사, 미완료 예약 해제 | RallyStarted |

- 수동과 자동은 같은 명령을 쓴다. 성공은 결과를 동기 반환하고 실패는 사유만 반환한다.

## 4. 흐름

```mermaid
sequenceDiagram
    participant U as Unity
    participant G as RunDirector
    participant M as Organization
    participant S as StageController
    U->>G: 같은 틱에 지원 클릭과 화물 도착
    G->>G: 직접 도움 표시
    G->>M: SettleOnce(cargoId, type)
    M-->>G: 최초 정산 여부와 금액
    opt 최초 정산이며 직접 도움을 받음
        G->>S: 도움 실적 증가, 최대 3회
    end
    G-->>U: 정산 결과와 해금 상태
```

- 틱 시작에 집결 명령을 먼저 처리한다. 지원은 도착보다 먼저 반영한다.
- 전환 순서: 집결 → 박자 → 정산 → 카드 → 줌. 이 동안 활동 시계를 멈춘다.
- 카메라 크기 = 최초 크기 ÷ 단계 배율. AntMotor는 진행률로 관리해 화면 거리와 분리한다.
- 단일 씬. 서버 기획표는 검증 후 판별 불변 값으로 전달한다. 고정값 주입은 테스트만.

- 납품구(DeliveryPointView): 도착이 성공한 순간 보상을 확정하고, 짐이 지하로 떨어지는 연출은 따로 실행한다. 연출이 끝나도 지급을 다시 부르지 않는다. 줌 전환과 재접속 때 남은 연출을 지운다.

## 5. 서버 계약

| 호출 | 내용 | 실패 시 |
| --- | --- | --- |
| SignUp / SignIn | 세션으로 소유자 판별 | 입력 오류와 연결 실패 구분 |
| LoadRun | runId, revision, configVersion, 완료 여부 | 조회 오류를 기록 없음으로 처리 금지 |
| LoadConfig(version) | 영입비, 강화 비용, 능력치, 목표 | 누락·불일치 시 진입 보류 후 재조회 |
| SaveRun | runId, requestId, baseRevision, configVersion, 스냅샷 | 확인 전 저장 완료 표시 금지 |
| FinishRun | 최종 상태와 RunRecord 함께 확정 | 결산은 대기 상태 유지 |

- 같은 requestId 재전송은 기존 결과를 돌려주고, 같은 ID에 다른 내용은 거부한다.
- 클라이언트는 판마다 1건만 전송한다. 저장 응답을 기다리느라 플레이를 멈추지 않는다.
- 저장 항목: 현금, 매출, 단계와 구간, 지급 보상, 조(ID·종류·등급·성숙도), 강화, 카드, 해금, 방침, 도움 횟수, 경과 시간, 완료 상태
- 복원 지점: 처리 완료된 틱과 단계 전환 직후. 미납품 짐과 합성 예약은 해제한다.

## 6. 핵심 테스트 대상

- EditMode: 정산 1회, 영입가와 잔액, 합성 90%·108%, 카드 효과, 근력 구간 지급
- PlayMode: 도착과 클릭 동시 발생, 집결과 자동 예약 경합, 저장과 재접속 복원

## 7. 아키텍처 결정

| ID | 선택 | 기각 | 근거 |
| --- | --- | --- | --- |
| ADR-01 | URP 2D, 직교, XY 이동, 발밑 Y 정렬 | 3D 렌더러 | 2D 스프라이트만으로 2.5D 표현 |
| ADR-02 | 인게임 컴포넌트 + 아웃게임 DDD | 단일 구조 | 경제 규칙을 Unity 없이 검증 |
| ADR-03 | HTTP 판 스냅샷 동기화 (실험 출발안) | 미정 | 실험 후 유지 여부 판단 |

## 8. 개발자가 직접 결정할 문제 (미결정)

| 질문 | 대안 |
| --- | --- |
| 경제 결과 확정 | 클라이언트 계산 후 서버 검증 / 서버 계산 |
| 저장 시점 | 납품마다 / 묶음 + 단계 전환 |
| 실패 판별 | 요청 전 단절, 저장 후 응답 유실, 탭 충돌 |

AI는 이 표를 대신 결정하지 않는다. 기록 양식: 문제 → 후보 → 내 예상과 선택 → 재현 조건 → 관측값 → 판단과 남은 비용.
