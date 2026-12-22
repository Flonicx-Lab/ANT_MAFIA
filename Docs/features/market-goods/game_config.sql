-- 「암시장 물건 아홉 가지」의 효과 값 여섯 가지를 더해 새 버전으로 올린다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행한다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,tuning}', (latest.balance #> '{heist,tuning}') || $json$
{
  "steelTeethBiteAmount": 1,
  "wheelShoesWalkTimeRatio": 0.5,
  "slideWalkRatio": 0.5,
  "slideRollSeconds": 1.2,
  "theftsToGold": 3,
  "goldenPriceRatio": 3
}
$json$::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'steelTeethBiteAmount';

-- 확인: 새 값 여섯 개가 보이고 other_values_kept가 true면 옛 값이 그대로고 새 값이 들어간 것이다.
select
    newer.version,
    newer.balance #> '{heist,tuning,steelTeethBiteAmount}' as steel_teeth,
    newer.balance #> '{heist,tuning,wheelShoesWalkTimeRatio}' as wheel_shoes,
    newer.balance #> '{heist,tuning,slideWalkRatio}' as slide_walk,
    newer.balance #> '{heist,tuning,slideRollSeconds}' as slide_roll,
    newer.balance #> '{heist,tuning,theftsToGold}' as thefts_to_gold,
    newer.balance #> '{heist,tuning,goldenPriceRatio}' as golden_price,
    newer.balance #- '{heist,tuning,steelTeethBiteAmount}' #- '{heist,tuning,wheelShoesWalkTimeRatio}'
        #- '{heist,tuning,slideWalkRatio}' #- '{heist,tuning,slideRollSeconds}'
        #- '{heist,tuning,theftsToGold}' #- '{heist,tuning,goldenPriceRatio}' = older.balance as other_values_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join (select version, balance from public.game_config order by version desc offset 1 limit 1) as older on true;
