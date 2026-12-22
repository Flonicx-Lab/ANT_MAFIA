-- 「한 판 길이 맞추기」의 값 27가지를 새 버전으로 올린다. 실행해 보지 않았다.
-- first-run-fixes/game_config.sql이 아직 올라가지 않아 그 네 값(각설탕 놓는 값, 여는 값 셋)도 함께 넣는다. 그 파일은 따로 실행하지 않는다.
-- 항목을 더하거나 빼지 않고 숫자만 바꾸므로 클라이언트를 새로 내지 않아도 된다. 하던 판은 저장된 옛 버전을 그대로 쓴다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
with latest as (
    select version, balance from public.game_config order by version desc limit 1
),
loots as (
    select jsonb_agg(loot.value || added.value order by loot.position) as value
    from latest,
        jsonb_array_elements(latest.balance #> '{heist,loots}') with ordinality as loot(value, position)
        join jsonb_array_elements($json$
[
  {"placeCost": 1, "liftWeightRatio": 0.6, "holeBlockSeconds": 0.05},
  {"openCost": 22, "liftWeightRatio": 0.8, "holeBlockSeconds": 0.2},
  {"openCost": 290, "liftWeightRatio": 3},
  {"openCost": 3000, "liftWeightRatio": 3.5},
  {}
]
$json$::jsonb) with ordinality as added(value, position) using (position)
),
side_loots as (
    select jsonb_agg(loot.value || added.value order by loot.position) as value
    from latest,
        jsonb_array_elements(latest.balance #> '{heist,sideLoots}') with ordinality as loot(value, position)
        join jsonb_array_elements('[{}, {"placeCost": 60}, {"placeCost": 350}, {"placeCost": 2200}]'::jsonb)
            with ordinality as added(value, position) using (position)
),
stages as (
    select jsonb_agg(stage.value || added.value order by stage.position) as value
    from latest,
        jsonb_array_elements(latest.balance -> 'stages') with ordinality as stage(value, position)
        join jsonb_array_elements('[{}, {}, {"walkSeconds": 3.4}, {"walkSeconds": 4.4}, {"walkSeconds": 5}]'::jsonb)
            with ordinality as added(value, position) using (position)
)
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{heist,loots}', loots.value),
        '{heist,sideLoots}', side_loots.value),
        '{stages}', stages.value),
        '{heist,tuning}', (latest.balance #> '{heist,tuning}') || $json$
{
  "liftStrength": 1,
  "bossDelaySeconds": 1,
  "holePerSecond": 1.5,
  "holeWidthRate": 1,
  "jawSpeedPerLevel": 0.2,
  "walkSpeedPerLevel": 0.17,
  "carriesToEvolve": 7,
  "dominoPieceRatio": 0.1,
  "quakePieceRatio": 0.06,
  "raidPieceRatio": 0.02,
  "shotPieceRatio": 0.01
}
$json$::jsonb)
from latest, loots, side_loots, stages
where latest.balance #> '{heist,tuning,carriesToEvolve}' = '5'::jsonb;

-- 확인: 5, 4, 5, 7, 1, 3000, 2200, 5면 된다. 앞의 셋은 줄 수라 하나라도 다르면 되돌린다.
select version,
    jsonb_array_length(balance #> '{heist,loots}') as loot_count,
    jsonb_array_length(balance #> '{heist,sideLoots}') as side_count,
    jsonb_array_length(balance -> 'stages') as stage_count,
    balance #> '{heist,tuning,carriesToEvolve}' as carries_to_evolve,
    balance #> '{heist,loots,0,placeCost}' as sugar_place_cost,
    balance #> '{heist,loots,3,openCost}' as car_open_cost,
    balance #> '{heist,sideLoots,3,placeCost}' as bag_place_cost,
    balance #> '{stages,4,walkSeconds}' as moon_walk_seconds
from public.game_config order by version desc limit 1;
