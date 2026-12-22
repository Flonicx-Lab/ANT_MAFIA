-- 「개미 다섯 유형」의 한 판 시간을 맞추려고 구멍이 1초에 받는 짐을 1.2에서 1.3으로 올려 새 버전으로 올린다.
-- 이름이 그대로라 옛 클라이언트도 읽으므로 머지 전에 실행해도 된다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1, jsonb_set(latest.balance, '{heist,tuning,holePerSecond}', '1.3'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where (latest.balance #>> '{heist,tuning,holePerSecond}')::numeric = 1.2;

-- 확인: hole_per_second가 1.3이고 other_values_kept가 true면 그 값만 바뀐 것이다.
select
    newer.version,
    newer.balance #>> '{heist,tuning,holePerSecond}' as hole_per_second,
    (newer.balance #- '{heist,tuning,holePerSecond}') = (older.balance #- '{heist,tuning,holePerSecond}') as other_values_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join (select version, balance from public.game_config order by version desc offset 1 limit 1) as older on true;
