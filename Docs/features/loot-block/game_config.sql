-- 「비싼 장물이 길과 구멍을 막기」의 장물 값 두 가지를 더하고 드는 힘을 2로 올려 새 버전으로 올린다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행한다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(
        jsonb_set(latest.balance, '{heist,loots}', (
            select jsonb_agg(loot.value || added.value order by loot.position)
            from jsonb_array_elements(latest.balance->'heist'->'loots') with ordinality as loot(value, position)
            join jsonb_array_elements($json$
[
  {"pieceWeightRatio": 1, "holeBlockSeconds": 0.2},
  {"pieceWeightRatio": 1.15, "holeBlockSeconds": 0.4},
  {"pieceWeightRatio": 1.35, "holeBlockSeconds": 1},
  {"pieceWeightRatio": 1.6, "holeBlockSeconds": 2},
  {"pieceWeightRatio": 1.8, "holeBlockSeconds": 0}
]
$json$::jsonb) with ordinality as added(value, position)
                using (position)
        )),
        '{heist,tuning,liftStrength}', '2'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not latest.balance->'heist'->'loots'->0 ? 'pieceWeightRatio';

-- 확인: loot_count가 5, lift_strength가 2이고 두 칸이 모두 true면 옛 값이 그대로고 새 값이 들어간 것이다.
select
    newer.version,
    jsonb_array_length(newer.balance->'heist'->'loots') as loot_count,
    newer.balance #>> '{heist,tuning,liftStrength}' as lift_strength,
    (newer.balance #- '{heist,loots}' #- '{heist,tuning,liftStrength}')
        = (older.balance #- '{heist,loots}' #- '{heist,tuning,liftStrength}') as other_values_kept,
    (select jsonb_agg(loot.value - 'pieceWeightRatio' - 'holeBlockSeconds' order by loot.position)
        from jsonb_array_elements(newer.balance->'heist'->'loots') with ordinality as loot(value, position)
    ) = older.balance->'heist'->'loots' as old_loots_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join (select version, balance from public.game_config order by version desc offset 1 limit 1) as older on true;
