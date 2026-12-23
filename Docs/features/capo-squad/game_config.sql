-- 간부가 조를 이끄는 값 세 가지를 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- 옛 클라이언트는 모르는 항목을 무시하고, 새 게임은 이 값이 없어도 같은 값으로 열린다. 언제 실행해도 된다.
-- 옛 클라이언트가 읽는 capoNearBiteRatio는 지우지 않는다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,tuning}', (latest.balance #> '{heist,tuning}')
        || '{"capoFirstCost": 30, "capoCostGrowth": 5, "capoCrewPaceRatio": 1.5}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'capoFirstCost';

-- 확인: 30, 5, 1.5면 된다.
select version,
    balance #> '{heist,tuning,capoFirstCost}' as capo_first_cost,
    balance #> '{heist,tuning,capoCostGrowth}' as capo_cost_growth,
    balance #> '{heist,tuning,capoCrewPaceRatio}' as capo_crew_pace_ratio
from public.game_config order by version desc limit 1;
