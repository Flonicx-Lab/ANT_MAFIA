-- 「카드 스킬 열두 장」의 값 36가지를 더해 새 버전으로 올린다.
-- 옛 클라이언트는 모르는 항목을 무시하므로 머지 전에 실행한다. 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(latest.balance, '{heist,tuning}', (latest.balance #> '{heist,tuning}') || $json$
{
  "cardFirstPieces": 44,
  "cardPieceGrowth": 2.05,
  "cardSlotCount": 6,
  "chargePeriodSeconds": 12,
  "chargeSeconds": 3,
  "chargeSpeedRatio": 2,
  "raidPeriodSeconds": 10,
  "raidPieceRatio": 0.05,
  "shotPeriodSeconds": 8,
  "shotPieceRatio": 0.03,
  "tunnelPeriodSeconds": 15,
  "tunnelSeconds": 5,
  "tunnelPerSecond": 1.2,
  "sweepPeriodSeconds": 10,
  "dominoPieceRatio": 0.25,
  "flightSeconds": 0.8,
  "overtimeSpeedRatio": 1.1,
  "jawsBiteTimeRatio": 0.9,
  "cardGoldChance": 0.1,
  "cardGoldMultiplier": 3,
  "shovelPerSecond": 1,
  "bigPalmRadiusRatio": 1.5,
  "mightLiftRatio": 1.2,
  "synergyAntCount": 5,
  "rushExtendSeconds": 0.1,
  "rushLimitSeconds": 6,
  "endlessRushSpeedRatio": 2.5,
  "quakePieceRatio": 0.15,
  "crackSeconds": 5,
  "crackBiteRatio": 2,
  "allOutSeconds": 8,
  "allOutBiteRatio": 2,
  "premiumSeconds": 10,
  "premiumPriceRatio": 2,
  "whistleSeconds": 5,
  "whistleSpeedRatio": 1.5
}
$json$::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where not (latest.balance #> '{heist,tuning}') ? 'cardFirstPieces';

-- 확인: card_values가 36이고 other_values_kept가 true면 옛 값은 그대로고 새 값이 들어간 것이다.
select
    newer.version,
    (select count(*) from jsonb_object_keys(newer.balance #> '{heist,tuning}'))
        - (select count(*) from jsonb_object_keys(older.balance #> '{heist,tuning}')) as card_values,
    newer.balance
        #- '{heist,tuning,cardFirstPieces}' #- '{heist,tuning,cardPieceGrowth}'
        #- '{heist,tuning,cardSlotCount}' #- '{heist,tuning,chargePeriodSeconds}'
        #- '{heist,tuning,chargeSeconds}' #- '{heist,tuning,chargeSpeedRatio}'
        #- '{heist,tuning,raidPeriodSeconds}' #- '{heist,tuning,raidPieceRatio}'
        #- '{heist,tuning,shotPeriodSeconds}' #- '{heist,tuning,shotPieceRatio}'
        #- '{heist,tuning,tunnelPeriodSeconds}' #- '{heist,tuning,tunnelSeconds}'
        #- '{heist,tuning,tunnelPerSecond}' #- '{heist,tuning,sweepPeriodSeconds}'
        #- '{heist,tuning,dominoPieceRatio}' #- '{heist,tuning,flightSeconds}'
        #- '{heist,tuning,overtimeSpeedRatio}' #- '{heist,tuning,jawsBiteTimeRatio}'
        #- '{heist,tuning,cardGoldChance}' #- '{heist,tuning,cardGoldMultiplier}'
        #- '{heist,tuning,shovelPerSecond}' #- '{heist,tuning,bigPalmRadiusRatio}'
        #- '{heist,tuning,mightLiftRatio}' #- '{heist,tuning,synergyAntCount}'
        #- '{heist,tuning,rushExtendSeconds}' #- '{heist,tuning,rushLimitSeconds}'
        #- '{heist,tuning,endlessRushSpeedRatio}' #- '{heist,tuning,quakePieceRatio}'
        #- '{heist,tuning,crackSeconds}' #- '{heist,tuning,crackBiteRatio}'
        #- '{heist,tuning,allOutSeconds}' #- '{heist,tuning,allOutBiteRatio}'
        #- '{heist,tuning,premiumSeconds}' #- '{heist,tuning,premiumPriceRatio}'
        #- '{heist,tuning,whistleSeconds}' #- '{heist,tuning,whistleSpeedRatio}' = older.balance as other_values_kept
from (select version, balance from public.game_config order by version desc limit 1) as newer
join public.game_config as older on older.version = newer.version - 1;
