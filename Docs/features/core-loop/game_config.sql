-- 「구매 사슬 잇기」의 값 전체를 새 버전으로 올린다. 실행해 보지 않았다.
-- 시험 가격표(HeistTestPrices)에서 만들어 시험과 같은 값이다. 여기 없는 항목은 그대로 둔다.
-- PR을 합치기 직전에 실행한다. 새 게임은 collectorPiecesPerSecondByCount, errandRestSeconds, shopItems의 stageIndex가 없으면 기획표를 읽지 못해 로그인되지 않는다.
-- 옛 게임은 모르는 항목을 무시하고 옛 collectorPiecesPerSecond를 읽으므로 그 값은 지우지 않는다.
-- 하던 판의 옛 버전은 새 게임이 읽지 못해 최신 값으로 이어진다. 산 단계는 그대로 남는다.
-- owner-fight/game_config.sql의 주인 힘도 여기 값이 대신한다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
with latest as (
    select version, balance from public.game_config order by version desc limit 1
),
stages as (
    select jsonb_agg(stage.value || added.value order by stage.position) as value
    from latest,
        jsonb_array_elements(latest.balance -> 'stages') with ordinality as stage(value, position)
        join jsonb_array_elements($json$
[
  {"expandCost":0,"seizeAntCount":0,"cells":10,"walkSeconds":1},
  {"expandCost":15,"seizeAntCount":9,"cells":20,"walkSeconds":1},
  {"expandCost":400,"seizeAntCount":16,"cells":32,"walkSeconds":1.5},
  {"expandCost":3500,"seizeAntCount":31,"cells":48,"walkSeconds":4.8},
  {"expandCost":18000,"seizeAntCount":34,"cells":64,"walkSeconds":3}
]
$json$::jsonb) with ordinality as added(value, position) using (position)
),
loots as (
    select jsonb_agg(loot.value || added.value order by loot.position) as value
    from latest,
        jsonb_array_elements(latest.balance #> '{heist,loots}') with ordinality as loot(value, position)
        join jsonb_array_elements($json$
[
  {"openCost":0,"placeCost":1,"cells":1,"pieces":12,"piecePrice":1,"biteSeconds":4.6,"biteSpots":3,"liftWeightRatio":0.6,"pieceWeightRatio":1,"holeBlockSeconds":0.05},
  {"openCost":22,"placeCost":12,"cells":2,"pieces":60,"piecePrice":2,"biteSeconds":3,"biteSpots":6,"liftWeightRatio":0.8,"pieceWeightRatio":1.15,"holeBlockSeconds":0.2},
  {"openCost":300,"placeCost":270,"cells":4,"pieces":400,"piecePrice":6.5,"biteSeconds":28,"biteSpots":10,"liftWeightRatio":3,"pieceWeightRatio":1.35,"holeBlockSeconds":1},
  {"openCost":1600,"placeCost":1300,"cells":8,"pieces":1200,"piecePrice":15,"biteSeconds":18,"biteSpots":16,"liftWeightRatio":3.5,"pieceWeightRatio":1.6,"holeBlockSeconds":2},
  {"openCost":40000,"placeCost":0,"cells":16,"pieces":24000,"piecePrice":20,"biteSeconds":3,"biteSpots":30,"liftWeightRatio":2,"pieceWeightRatio":1.8,"holeBlockSeconds":0}
]
$json$::jsonb) with ordinality as added(value, position) using (position)
),
next as (
    select latest.version + 1 as version,
        latest.balance || jsonb_build_object(
            'stages', stages.value,
            'heist', (latest.balance -> 'heist') || jsonb_build_object(
                'loots', loots.value,
                'sideLoots', $json$
[
  {"openCost":8,"placeCost":5,"cells":1,"pieces":24,"piecePrice":1,"biteSeconds":2,"biteSpots":3,"liftWeightRatio":1,"pieceWeightRatio":1,"holeBlockSeconds":0.2},
  {"openCost":60,"placeCost":60,"cells":2,"pieces":60,"piecePrice":4,"biteSeconds":1,"biteSpots":1,"liftWeightRatio":1.3,"pieceWeightRatio":1,"holeBlockSeconds":0.6},
  {"openCost":500,"placeCost":350,"cells":3,"pieces":240,"piecePrice":7,"biteSeconds":3,"biteSpots":8,"liftWeightRatio":1.25,"pieceWeightRatio":1.2,"holeBlockSeconds":0.8},
  {"openCost":5000,"placeCost":2200,"cells":4,"pieces":600,"piecePrice":12,"biteSeconds":4.8,"biteSpots":12,"liftWeightRatio":1,"pieceWeightRatio":1,"holeBlockSeconds":0}
]
$json$::jsonb,
                'purchases', $json$
{
  "Worker": {"firstCost":4,"costGrowth":1.15,"maxCount":17,"stageIndex":0},
  "Collector": {"firstCost":130,"costGrowth":13,"maxCount":3,"stageIndex":1},
  "Soldier": {"firstCost":1600,"costGrowth":3,"maxCount":4,"stageIndex":2},
  "HoneyPot": {"firstCost":90,"costGrowth":3.6,"maxCount":2,"stageIndex":1},
  "Winged": {"firstCost":8000,"costGrowth":5,"maxCount":3,"stageIndex":3},
  "Jaw": {"firstCost":5,"costGrowth":14,"maxCount":2,"stageIndex":0},
  "Walk": {"firstCost":7000,"costGrowth":14,"maxCount":2,"stageIndex":3},
  "Mouth": {"firstCost":1300,"costGrowth":2,"maxCount":2,"stageIndex":2},
  "Crit": {"firstCost":6,"costGrowth":6,"maxCount":2,"stageIndex":0},
  "HoleWidth": {"firstCost":150,"costGrowth":4,"maxCount":2,"stageIndex":1},
  "Errand": {"firstCost":400,"costGrowth":6,"maxCount":4,"stageIndex":3},
  "Boss": {"firstCost":20000,"costGrowth":1,"maxCount":1,"stageIndex":4}
}
$json$::jsonb,
                'shopItems', $json$
[
  {"item":"LeatherBag","category":"Equipment","firstCost":150,"costGrowth":1,"maxCount":1,"stageIndex":1},
  {"item":"SteelTeeth","category":"Equipment","firstCost":900,"costGrowth":1,"maxCount":1,"stageIndex":2},
  {"item":"WheelShoes","category":"Equipment","firstCost":26000,"costGrowth":1,"maxCount":1,"stageIndex":4},
  {"item":"HoneyRoad","category":"Map","firstCost":4500,"costGrowth":1,"maxCount":1,"stageIndex":3},
  {"item":"SecondHole","category":"Map","firstCost":10000,"costGrowth":1,"maxCount":1,"stageIndex":4},
  {"item":"Slide","category":"Map","firstCost":35000,"costGrowth":1,"maxCount":1,"stageIndex":4},
  {"item":"Bargain","category":"Rule","firstCost":400,"costGrowth":8,"maxCount":2,"stageIndex":2},
  {"item":"Ledger","category":"Rule","firstCost":150,"costGrowth":1,"maxCount":1,"stageIndex":2},
  {"item":"GoldenOrder","category":"Rule","firstCost":1300,"costGrowth":1,"maxCount":1,"stageIndex":2},
  {"item":"BottomDeal","category":"Rule","firstCost":1700,"costGrowth":1,"maxCount":1,"stageIndex":2}
]
$json$::jsonb,
                'tuning', (latest.balance #> '{heist,tuning}') || $json$
{
  "startingWorkerCount": 2,
  "placeIntervalSeconds": 0.15,
  "errandRestSeconds": [8,5,3,1.5],
  "jawSpeedPerLevel": 1.2,
  "walkSpeedPerLevel": 0.3,
  "critChancePerLevel": 0.075,
  "critMultiplier": 3,
  "soldierBiteAmount": 3,
  "soldierBiteTimeRatio": 0.5,
  "wingedWalkTimeRatio": 0.25,
  "honeyRoadSpeedRatio": 3,
  "holePerSecond": 1,
  "holeWidthRate": 1,
  "honeyPotRate": 1.3,
  "secondHoleRate": 1.5,
  "holeBacklogLimit": 3,
  "collectorPiecesPerSecondByCount": [4,9,60],
  "bargainRatePerCount": 0.25,
  "bagBiteAmount": 1,
  "steelTeethBiteAmount": 3,
  "wheelShoesWalkTimeRatio": 0.3,
  "slideWalkRatio": 0.5,
  "slideRollSeconds": 1.2,
  "theftsToGold": 2,
  "goldenPriceRatio": 3,
  "carriesToEvolve": 7,
  "sugarWalkSpeedRatio": 1.3,
  "stickyBiteAmount": 1,
  "merchantLiftRatio": 3,
  "ironJawBiteTimeRatio": 0.5,
  "liftStrength": 1,
  "soldierLiftStrength": 4,
  "liftStrengthPerMouth": 0.8,
  "liftStartSeconds": 1.2,
  "liftWalkRatio": 1.5,
  "bossDelaySeconds": 1,
  "aromaRadius": 3,
  "aromaSpeedRatio": 1.6,
  "honeyRadius": 3,
  "honeySeconds": 8,
  "honeySpeedRatio": 1.5,
  "tributePeriodSeconds": 30,
  "tributeCostRatio": 0.05,
  "safeInterestRatio": 0.1,
  "capoMergeCount": 5,
  "capoLimit": 5,
  "capoWorkRatio": 6,
  "capoNearBiteRatio": 1.25,
  "cardFirstPieces": 44,
  "cardPieceGrowth": 2.05,
  "cardSlotCount": 6,
  "chargePeriodSeconds": 12,
  "chargeSeconds": 3,
  "chargeSpeedRatio": 2,
  "raidPeriodSeconds": 10,
  "raidPieceRatio": 0.02,
  "shotPeriodSeconds": 8,
  "shotPieceRatio": 0.01,
  "tunnelPeriodSeconds": 15,
  "tunnelSeconds": 5,
  "tunnelPerSecond": 1.2,
  "sweepPeriodSeconds": 10,
  "dominoPieceRatio": 0.1,
  "flightSeconds": 0.8,
  "overtimeSpeedRatio": 1.1,
  "jawsBiteTimeRatio": 0.9,
  "cardGoldChance": 0.1,
  "cardGoldMultiplier": 3,
  "shovelPerSecond": 1,
  "bundleMoneyRatio": 1.15,
  "mightLiftRatio": 1.2,
  "synergyAntCount": 5,
  "rushExtendSeconds": 0.1,
  "rushLimitSeconds": 6,
  "endlessRushSpeedRatio": 2.5,
  "quakePieceRatio": 0.06,
  "crackSeconds": 5,
  "crackBiteRatio": 2,
  "allOutSeconds": 8,
  "allOutBiteRatio": 2,
  "premiumSeconds": 10,
  "premiumPriceRatio": 2,
  "whistleSeconds": 5,
  "whistleSpeedRatio": 1.5
}
$json$::jsonb)) as balance
    from latest, stages, loots
)
insert into public.game_config (version, balance)
select next.version, next.balance
from next, latest
where next.balance <> latest.balance;

-- 확인: 5, 5, 4, 12, 10, [8,5,3,1.5], [4,9,60], 5이면 된다. 줄 수가 하나라도 다르면 되돌린다.
select version,
    jsonb_array_length(balance -> 'stages') as stages,
    jsonb_array_length(balance #> '{heist,loots}') as loots,
    jsonb_array_length(balance #> '{heist,sideLoots}') as side_loots,
    (select count(*) from jsonb_object_keys(balance #> '{heist,purchases}')) as purchases,
    jsonb_array_length(balance #> '{heist,shopItems}') as shop_items,
    balance #> '{heist,tuning,errandRestSeconds}' as errand_rest_seconds,
    balance #> '{heist,tuning,collectorPiecesPerSecondByCount}' as collector_pieces,
    balance #> '{heist,purchases,Jaw,firstCost}' as jaw_first_cost
from public.game_config order by version desc limit 1;
