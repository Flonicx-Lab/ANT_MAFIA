-- 일개미를 마지막 구역까지 팔고 꿀 먹은 개미의 걸음을 더해 새 버전으로 올린다. 새 게임을 합친 뒤에 실행한다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{heist,purchases,Worker,maxCount}', '35'::jsonb),
        '{stages,3,walkSeconds}', '10'::jsonb),
        '{heist,henchmen,mantisCost}', '440000'::jsonb),
        '{heist,tuning,honeyMealSpeedRatio}', '1.5'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'honeyMealSpeedRatio';

-- 확인: 35, 10, 440000, 1.5면 된다.
select version,
    balance #> '{heist,purchases,Worker,maxCount}' as workers,
    balance #> '{stages,3,walkSeconds}' as street_walk,
    balance #> '{heist,henchmen,mantisCost}' as mantis_cost,
    balance #> '{heist,tuning,honeyMealSpeedRatio}' as honey_meal
from public.game_config order by version desc limit 1;
