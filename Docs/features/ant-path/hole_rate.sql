-- 「개미 움직임 고치기」: 구멍이 1초에 받는 개미를 1.2에서 1.3으로 올린 가격표를 새 버전으로 넣는다. 두 번 실행해도 한 번만 들어간다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,tuning,holePerSecond}', '1.3'::jsonb, false)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where (latest.balance #>> '{heist,tuning,holePerSecond}')::numeric = 1.2;

-- 확인: 최신 버전의 값이 1.3이어야 한다.
select version, balance #>> '{heist,tuning,holePerSecond}' as hole_per_second
from public.game_config order by version desc limit 1;
