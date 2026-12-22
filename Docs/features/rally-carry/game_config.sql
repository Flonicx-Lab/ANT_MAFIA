-- 「집결해서 통째로 들기」의 장물 값 두 가지를 최신 가격표에 더해 새 버전으로 올린다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행해도 된다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,loots}', (
        select jsonb_agg(loot.value || added.value order by loot.position)
        from jsonb_array_elements(latest.balance->'heist'->'loots') with ordinality as loot(value, position)
        join jsonb_array_elements($json$
[
  {"liftWeightRatio": 1, "autoLiftStageIndex": 1},
  {"liftWeightRatio": 1.1, "autoLiftStageIndex": 2},
  {"liftWeightRatio": 1.25, "autoLiftStageIndex": 3},
  {"liftWeightRatio": 1.5, "autoLiftStageIndex": null},
  {"liftWeightRatio": 2, "autoLiftStageIndex": null}
]
$json$::jsonb) with ordinality as added(value, position)
            using (position)
    ))
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not latest.balance->'heist'->'loots'->0 ? 'liftWeightRatio';

-- 확인: loot_count가 5이고 두 칸이 모두 true면 옛 값이 그대로고 새 값이 들어간 것이다.
select
    newer.version,
    jsonb_array_length(newer.balance->'heist'->'loots') as loot_count,
    (newer.balance #- '{heist,loots}') = (older.balance #- '{heist,loots}') as other_values_kept,
    (select jsonb_agg(loot.value - 'liftWeightRatio' - 'autoLiftStageIndex' order by loot.position)
        from jsonb_array_elements(newer.balance->'heist'->'loots') with ordinality as loot(value, position)
    ) = older.balance->'heist'->'loots' as old_loots_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join (select version, balance from public.game_config order by version desc offset 1 limit 1) as older on true;
