-- 달의 조각을 54000개로 늘리고 달 부하의 값을 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- 새 게임은 henchmen이 없어도 같은 값으로 열린다. 하지만 달의 조각은 이 SQL이 있어야 늘고, 늘지 않으면 넷을 다 살 돈이 모이지 않는다.
-- 옛 클라이언트는 henchmen을 무시하고 달만 두 배로 오래 뜯는다. 새 게임을 올릴 때 함께 실행한다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(
        jsonb_set(latest.balance, '{heist,loots,4,pieces}', '54000'::jsonb),
        '{heist,henchmen}',
        '{"roachCost": 12000, "roachPeriodSeconds": 4, "roachFindRatio": 0.2,
          "flyCost": 240000, "flyPeriodSeconds": 2.4, "flyPieceRatio": 0.011,
          "mantisCost": 440000, "mantisPeriodSeconds": 3.6, "mantisPieceRatio": 0.028,
          "stagCost": 600000, "stagPeriodSeconds": 2.5, "stagLiftRatioPerPush": 0.08, "stagLiftRatioLimit": 0.8}'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance -> 'heist') ? 'henchmen';

-- 확인: 54000, 600000, 0.2면 된다.
select version,
    balance #> '{heist,loots,4,pieces}' as moon_pieces,
    balance #> '{heist,henchmen,stagCost}' as stag_cost,
    balance #> '{heist,henchmen,roachFindRatio}' as roach_find_ratio
from public.game_config order by version desc limit 1;
