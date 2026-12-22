# 새 가격표 서버에 올리기 확정 스펙

정의서는 노션 작업 「새 가격표 서버에 올리기」(순서 53)와 [기획서 v2.3](https://app.notion.com/p/43ecf62476408164a665da7b18656c04)이다. 값의 기준은 [새 엔진 계산 스펙](../new-engine/spec.fixed.md)이다. 선행 작업은 「새 엔진 계산」이며, 착수 전에 develop 머지 여부로 확인한다.

## 목적과 기준

- 목적: 다시 빌드하지 않고 서버에서 새 게임의 값을 바꾼다.
- 완료 기준: 게임이 서버에서 장물, 개미, 구역, 암시장 물건 값을 받아 시작한다.
- 기준 A: 새 값을 올려도 지금 게임은 그대로 돌아간다.
- 기준 B: 값이 온전하지 않으면 게임이 임시 값으로 시작하지 않는다.

## 결정

| 결정 | 근거 | 보이면 틀린 것 |
| --- | --- | --- |
| 최신 `game_config` 행을 복사해 새 값을 더한 새 버전 행 하나를 넣는다. 기존 행은 고치거나 지우지 않는다 | 기준 A, 되돌릴 수 있어야 함 | 기존 버전의 값이 바뀌었다 |
| `balance`의 `hire`, `stages`, `ants`, `grades`, `upgradePriceMultipliers`는 그대로 남긴다 | 기준 A | 새 행을 넣은 뒤 지금 게임이 「서버 자료에 문제가 있어」를 띄운다 |
| `balance.stages`는 다섯 칸을 유지하고, 칸마다 `expandCost`, `cells`, `walkSeconds`를 더한다 | 서버의 finish_run이 길이를 읽는다 | 칸 수가 5가 아니다 |
| 나머지 새 값은 `balance.heist` 아래 `loots`, `purchases`, `shopItems`, `tuning`에 둔다 | 옛 `ants` 두 칸 검사를 건드리지 않는다 | `balance.ants`가 바뀌었다 |
| 게임은 로그인 뒤 가격표를 받을 때 새 값을 `HeistPriceTable`로 만든다. 지금 게임의 규칙은 옛 값을 계속 쓴다 | 완료 기준. 새 화면은 뒤 작업이 만든다 | 로그인 뒤 화면이 이전과 다르게 동작한다 |
| 새 값이 빠졌거나 수가 다르거나, 0이 될 수 없는 값이 0 이하면 지금의 서버 자료 오류 안내로 입장을 막는다 | 기준 B | 값이 빠졌는데 게임이 시작된다 |
| 코드에 기획 값을 대신 채우지 않는다 | 새 엔진 계산 스펙 「범위」 | 서버 값을 바꿔도 가격표가 그대로다 |

0이 될 수 있는 값: 첫 구역의 `expandCost`, 각설탕의 `openCost`와 `placeCost`, 지구의 `placeCost`, `purchases`의 `stageIndex`.

칸 수: `stages` 5, `loots` 5, `purchases` 12, `shopItems` 10.

## 올리는 값

`purchases.Worker.maxCount`는 살 수 있는 횟수 28이다(시작 2마리를 더해 30마리).

이름과 모양은 `capricorn` 작업 폴더의 커밋 전 `HeistPriceTable`과 시험용 `HeistTestPrices`(2026-12-22)를 따랐다. 착수할 때 develop에 머지된 것과 대조해, 다르면 머지된 코드를 따르고 아래를 고친다.

### `balance.stages`에 칸 순서대로 더하는 값

```json
[
  {"expandCost": 0, "cells": 10, "walkSeconds": 1.4},
  {"expandCost": 20, "cells": 20, "walkSeconds": 1.8},
  {"expandCost": 600, "cells": 32, "walkSeconds": 2.2},
  {"expandCost": 8000, "cells": 48, "walkSeconds": 2.6},
  {"expandCost": 60000, "cells": 64, "walkSeconds": 3.0}
]
```

### `balance.heist`

```json
{
  "loots": [
    {"openCost": 0, "placeCost": 0, "cells": 1, "pieces": 12, "piecePrice": 1, "biteSeconds": 2.0, "biteSpots": 3},
    {"openCost": 10, "placeCost": 12, "cells": 2, "pieces": 60, "piecePrice": 2, "biteSeconds": 2.4, "biteSpots": 6},
    {"openCost": 90, "placeCost": 200, "cells": 4, "pieces": 400, "piecePrice": 6, "biteSeconds": 3.2, "biteSpots": 10},
    {"openCost": 1000, "placeCost": 2000, "cells": 8, "pieces": 1200, "piecePrice": 18, "biteSeconds": 4.8, "biteSpots": 16},
    {"openCost": 10000, "placeCost": 0, "cells": 16, "pieces": 8000, "piecePrice": 30, "biteSeconds": 7.0, "biteSpots": 30}
  ],
  "purchases": {
    "Worker": {"firstCost": 4, "costGrowth": 1.2, "maxCount": 28, "stageIndex": 0},
    "Collector": {"firstCost": 130, "costGrowth": 2.5, "maxCount": 5, "stageIndex": 1},
    "Soldier": {"firstCost": 300, "costGrowth": 1.25, "maxCount": 10, "stageIndex": 2},
    "HoneyPot": {"firstCost": 300, "costGrowth": 1.6, "maxCount": 5, "stageIndex": 2},
    "Winged": {"firstCost": 2000, "costGrowth": 1.3, "maxCount": 8, "stageIndex": 3},
    "Jaw": {"firstCost": 25, "costGrowth": 1.8, "maxCount": 8, "stageIndex": 0},
    "Walk": {"firstCost": 35, "costGrowth": 2, "maxCount": 6, "stageIndex": 0},
    "Mouth": {"firstCost": 90, "costGrowth": 3, "maxCount": 5, "stageIndex": 0},
    "Crit": {"firstCost": 80, "costGrowth": 2, "maxCount": 5, "stageIndex": 1},
    "HoleWidth": {"firstCost": 30, "costGrowth": 3.2, "maxCount": 6, "stageIndex": 0},
    "Errand": {"firstCost": 600, "costGrowth": 1, "maxCount": 1, "stageIndex": 2},
    "Boss": {"firstCost": 6000, "costGrowth": 1, "maxCount": 1, "stageIndex": 3}
  },
  "shopItems": [
    {"item": "LeatherBag", "category": "Equipment", "firstCost": 150, "costGrowth": 1, "maxCount": 1},
    {"item": "SteelTeeth", "category": "Equipment", "firstCost": 1200, "costGrowth": 1, "maxCount": 1},
    {"item": "WheelShoes", "category": "Equipment", "firstCost": 4000, "costGrowth": 1, "maxCount": 1},
    {"item": "HoneyRoad", "category": "Map", "firstCost": 1500, "costGrowth": 1, "maxCount": 1},
    {"item": "SecondHole", "category": "Map", "firstCost": 5000, "costGrowth": 1, "maxCount": 1},
    {"item": "Slide", "category": "Map", "firstCost": 12000, "costGrowth": 1, "maxCount": 1},
    {"item": "Bargain", "category": "Rule", "firstCost": 500, "costGrowth": 2.7, "maxCount": 5},
    {"item": "Ledger", "category": "Rule", "firstCost": 200, "costGrowth": 1, "maxCount": 1},
    {"item": "GoldenOrder", "category": "Rule", "firstCost": 2000, "costGrowth": 1, "maxCount": 1},
    {"item": "BottomDeal", "category": "Rule", "firstCost": 5000, "costGrowth": 1, "maxCount": 1}
  ],
  "tuning": {
    "startingWorkerCount": 2,
    "placeIntervalSeconds": 0.15,
    "jawSpeedPerLevel": 0.25,
    "walkSpeedPerLevel": 0.2,
    "critChancePerLevel": 0.05,
    "critMultiplier": 3,
    "soldierBiteAmount": 4,
    "soldierBiteTimeRatio": 1.6,
    "wingedWalkTimeRatio": 0.4,
    "honeyRoadSpeedRatio": 1.25,
    "holePerSecond": 1.3,
    "holeWidthRate": 0.7,
    "honeyPotRate": 0.6,
    "secondHoleRate": 1.5,
    "holeBacklogLimit": 3,
    "collectorPiecesPerSecond": 4.8,
    "bargainRatePerCount": 0.1,
    "bagBiteAmount": 1,
    "carriesToEvolve": 5,
    "sugarWalkSpeedRatio": 1.3,
    "stickyBiteAmount": 1,
    "merchantLiftRatio": 3,
    "ironJawBiteTimeRatio": 0.5,
    "liftStrength": 1.6,
    "soldierLiftStrength": 4,
    "liftStrengthPerMouth": 0.5,
    "liftStartSeconds": 1.2,
    "liftWalkRatio": 1.5,
    "bossDelaySeconds": 0.2
  }
}
```

## 올리는 방법

1. Supabase 연결 도구(`execute_sql`)로 `game_config`의 열과 최신 버전을 읽어 확인한다.
2. 아래 SQL의 두 자리에 위 JSON을 넣어 실행한다. 이 SQL은 아직 실행해 보지 않았다.
3. 새 행을 읽어 옛 다섯 키가 이전 버전과 같은지, 새 값이 위와 같은지 확인한다.
4. 서버에 올린 뒤에 게임 코드를 develop에 합친다. 반대 순서면 입장이 막힌다.

```sql
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{stages}', (
        select jsonb_agg(stage.value || added.value order by stage.position)
        from jsonb_array_elements(latest.balance->'stages') with ordinality as stage(value, position)
        join jsonb_array_elements($json$ STAGES_JSON $json$::jsonb) with ordinality as added(value, position)
            using (position)
    )) || jsonb_build_object('heist', $json$ HEIST_JSON $json$::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not latest.balance ? 'heist';
```

- 연결 도구가 세션에 없거나 거절되면 우회하지 않는다. 완성한 SQL을 사령관에게 SQL 편집기 실행용으로 보고하고 막힘으로 적는다.
- 되돌릴 때는 행을 지우지 않고, 이전 버전의 `balance`를 더 높은 버전으로 다시 넣는다.

## 코드

- 고칠 곳: `GameConfigRepository`의 조회 항목에 `heist:balance->heist` 추가, `GameConfig`의 읽기와 검사와 `HeistPriceTable` 만들기, `GameConfigTests`.
- Web 빌드는 쓰이지 않는 멤버를 지운다. 도메인 형식으로 JSON을 바로 읽으면 `link.xml`에 `Game.Domain` 보존을 더한다.
- 새 클래스가 필요하면 `GameConfig` 안의 중첩 클래스로 둔다. 이 스펙으로 승인된 것으로 본다.

## 확인

- EditMode: 위 값이 든 응답에서 가격표의 값이 그대로 나온다. 새 값이 빠지거나 0이 될 수 없는 값이 0이면 거절한다.
- 플레이: 시험 계정으로 입장해 서버 자료 오류와 Console 오류가 없는지 확인한다.

## 범위 밖

새 게임 화면, 새 저장 형식, 옛 값과 옛 코드 지우기.

## 사령관이 고를 것

없음.
