-- 포도주와 수금개미를 줄이고 새 카드의 값을 더해 새 버전으로 올린다. 새 게임을 합친 뒤에 실행한다.
-- 뺀 카드의 값(sweepPeriodSeconds, bundleMoneyRatio, bigPalmRadiusRatio)은 옛 게임이 반드시 읽으므로 지우지 않는다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{stages,2,seizeAntCount}', '16'::jsonb),
        '{stages,4,seizeAntCount}', '65'::jsonb),
        '{heist,sideLoots,1,placeCost}', '38'::jsonb),
        '{heist,sideLoots,1,piecePrice}', '2.5'::jsonb),
        '{heist,purchases,Collector,maxCount}', '2'::jsonb),
        '{heist,trainings,CollectorTraining,costGrowth}', '7'::jsonb),
        '{heist,henchmen}', (latest.balance #> '{heist,henchmen}') || '{"mantisCost": 400000, "stagCost": 560000}'::jsonb),
        '{heist,tuning}', (latest.balance #> '{heist,tuning}') ||
        '{"collectorPiecesPerSecondByCount": [8, 28], "collectorKeepUpPerLevel": 0.15,
          "commandPeriodSeconds": 10, "commandSeconds": 4, "commandBiteRatio": 1.5,
          "loyaltyFightRatio": 1.1, "firstAidTimeRatio": 0.5, "backDealTollRatio": 0.8}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'commandPeriodSeconds';

-- 확인: 16, 65, 38, 2, 7, 10, 560000이면 된다.
select version,
    balance #> '{stages,2,seizeAntCount}' as melon_owner,
    balance #> '{stages,4,seizeAntCount}' as moon_owner,
    balance #> '{heist,sideLoots,1,placeCost}' as wine_cost,
    balance #> '{heist,purchases,Collector,maxCount}' as collectors,
    balance #> '{heist,trainings,CollectorTraining,costGrowth}' as training_growth,
    balance #> '{heist,tuning,commandPeriodSeconds}' as command_period,
    balance #> '{heist,henchmen,stagCost}' as stag_cost
from public.game_config order by version desc limit 1;
