-- 직원을 첫 구역부터 팔고, 수금개미가 수입에 뒤처지지 않는 값 두 가지를 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- capo-squad/game_config.sql의 값 세 가지도 없으면 함께 더한다. 이것 하나만 실행해도 된다.
-- 옛 클라이언트는 새 항목을 무시하지만, 직원의 구역은 옛 클라이언트에도 바로 바뀐다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{heist,purchases,Errand,stageIndex}', '0'),
        '{heist,purchases,Boss,stageIndex}', '0'),
        '{heist,tuning}', '{"capoFirstCost": 30, "capoCostGrowth": 5, "capoCrewPaceRatio": 1.5}'::jsonb
            || (latest.balance #> '{heist,tuning}')
            || '{"collectorKeepUpRatio": 1.2, "collectorKeepUpPerLevel": 0.1}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'collectorKeepUpRatio';

-- 확인: 0, 0, 1.2, 0.1, 30, 5, 1.5면 된다.
select version,
    balance #> '{heist,purchases,Errand,stageIndex}' as errand_stage,
    balance #> '{heist,purchases,Boss,stageIndex}' as boss_stage,
    balance #> '{heist,tuning,collectorKeepUpRatio}' as keep_up_ratio,
    balance #> '{heist,tuning,collectorKeepUpPerLevel}' as keep_up_per_level,
    balance #> '{heist,tuning,capoFirstCost}' as capo_first_cost,
    balance #> '{heist,tuning,capoCostGrowth}' as capo_cost_growth,
    balance #> '{heist,tuning,capoCrewPaceRatio}' as capo_crew_pace_ratio
from public.game_config order by version desc limit 1;
