-- 「구역마다 장물 더하기」의 특수한 물건 네 가지와 계산 값 다섯 가지를 더해 새 버전으로 올린다.
-- 옛 클라이언트는 모르는 항목을 무시하고 새 클라이언트는 없으면 거절하므로 머지 전에 실행한다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(
        jsonb_set(latest.balance, '{heist,sideLoots}', $json$
[
  {"openCost":8,"placeCost":5,"cells":1,"pieces":24,"piecePrice":1,"biteSeconds":2,"biteSpots":3,"liftWeightRatio":1,"pieceWeightRatio":1,"holeBlockSeconds":0.2},
  {"openCost":60,"placeCost":40,"cells":2,"pieces":60,"piecePrice":4,"biteSeconds":1,"biteSpots":1,"liftWeightRatio":1.3,"pieceWeightRatio":1,"holeBlockSeconds":0.6},
  {"openCost":500,"placeCost":250,"cells":3,"pieces":240,"piecePrice":7,"biteSeconds":3,"biteSpots":8,"liftWeightRatio":1.25,"pieceWeightRatio":1.2,"holeBlockSeconds":0.8},
  {"openCost":5000,"placeCost":1500,"cells":4,"pieces":600,"piecePrice":12,"biteSeconds":4.8,"biteSpots":12,"liftWeightRatio":1,"pieceWeightRatio":1,"holeBlockSeconds":0}
]
$json$::jsonb),
        '{heist,tuning}', latest.balance->'heist'->'tuning' || $json$
{"aromaRadius":3,"aromaSpeedRatio":1.6,"honeyRadius":3,"honeySeconds":8,"honeySpeedRatio":1.5}
$json$::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not latest.balance->'heist' ? 'sideLoots';

-- 확인: side_count가 4, aroma_speed가 1.6이고 other_values_kept가 true면 옛 값이 그대로고 새 값이 들어간 것이다.
select
    newer.version,
    jsonb_array_length(newer.balance->'heist'->'sideLoots') as side_count,
    newer.balance #>> '{heist,tuning,aromaSpeedRatio}' as aroma_speed,
    (newer.balance #- '{heist,sideLoots}' #- '{heist,tuning,aromaRadius}' #- '{heist,tuning,aromaSpeedRatio}'
        #- '{heist,tuning,honeyRadius}' #- '{heist,tuning,honeySeconds}' #- '{heist,tuning,honeySpeedRatio}')
        = older.balance as other_values_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join (select version, balance from public.game_config order by version desc offset 1 limit 1) as older on true;
