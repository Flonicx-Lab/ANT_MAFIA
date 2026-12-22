-- 각설탕을 놓는 값을 1로 하고, 여는 값에 첫 하나를 놓는 값을 더해 새 버전으로 올린다. 실행해 보지 않았다.
-- 이 PR의 게임이 나간 뒤에 실행한다. 옛 게임은 열 때 첫 하나를 놓지 않고, 막힌 판을 풀어 주지도 않는다.
-- 이미 올렸으면 두 번째 실행은 아무 일도 하지 않는다. 하던 판은 저장된 옛 버전을 그대로 쓴다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{heist,loots,0,placeCost}', '1'::jsonb),
        '{heist,loots,1,openCost}', '22'::jsonb),
        '{heist,loots,2,openCost}', '290'::jsonb),
        '{heist,loots,3,openCost}', '3000'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where latest.balance #> '{heist,loots,0,placeCost}' = '0'::jsonb;
