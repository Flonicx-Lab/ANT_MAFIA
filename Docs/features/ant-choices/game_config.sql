-- 간부의 값 네 가지와 뭉칫돈 카드의 값을 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행한다. 새 게임은 이 값이 없으면 기획표를 읽지 못해 로그인되지 않는다.
-- 옛 클라이언트가 읽는 bigPalmRadiusRatio는 지우지 않는다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,tuning}', (latest.balance #> '{heist,tuning}')
        || '{"capoMergeCount": 5, "capoLimit": 5, "capoWorkRatio": 6, "capoNearBiteRatio": 1.25, "bundleMoneyRatio": 1.15}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'capoMergeCount';

-- 확인: 5, 5, 6, 1.25, 1.15면 된다.
select version,
    balance #> '{heist,tuning,capoMergeCount}' as capo_merge_count,
    balance #> '{heist,tuning,capoLimit}' as capo_limit,
    balance #> '{heist,tuning,capoWorkRatio}' as capo_work_ratio,
    balance #> '{heist,tuning,capoNearBiteRatio}' as capo_near_bite_ratio,
    balance #> '{heist,tuning,bundleMoneyRatio}' as bundle_money_ratio
from public.game_config order by version desc limit 1;
