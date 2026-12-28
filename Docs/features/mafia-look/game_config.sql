-- 구역을 힘으로 빼앗을 때 잃는 일개미 수와, 상납과 이자의 값 세 가지를 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행한다. 새 게임은 이 값이 없으면 기획표를 읽지 못해 로그인되지 않는다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{stages,0,seizeAntCount}', '0'::jsonb),
        '{stages,1,seizeAntCount}', '2'::jsonb),
        '{stages,2,seizeAntCount}', '5'::jsonb),
        '{stages,3,seizeAntCount}', '8'::jsonb),
        '{stages,4,seizeAntCount}', '12'::jsonb),
        '{heist,tuning}', (latest.balance #> '{heist,tuning}')
            || '{"tributePeriodSeconds": 30, "tributeCostRatio": 0.05, "safeInterestRatio": 0.1}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'tributePeriodSeconds';

-- 확인: seize_counts가 0, 2, 5, 8, 12이고 나머지 셋이 30, 0.05, 0.1이면 된다.
select version,
    jsonb_path_query_array(balance, '$.stages[*].seizeAntCount') as seize_counts,
    balance #> '{heist,tuning,tributePeriodSeconds}' as tribute_period_seconds,
    balance #> '{heist,tuning,tributeCostRatio}' as tribute_cost_ratio,
    balance #> '{heist,tuning,safeInterestRatio}' as safe_interest_ratio
from public.game_config order by version desc limit 1;
