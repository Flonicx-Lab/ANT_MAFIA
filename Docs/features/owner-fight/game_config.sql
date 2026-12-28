-- 주인의 힘을 새 버전으로 올린다. 칸 이름 seizeAntCount는 그대로 쓰고 뜻만 바뀐다. 실행해 보지 않았다.
-- PR을 합치기 직전에 실행한다. 새 게임이 옛 값(2, 5, 8, 12)을 읽으면 총공격이 거의 저절로 이긴다.
-- 옛 게임이 새 값을 읽으면 빼앗기 단추에 개미 10, 28, 70, 92마리를 요구한다. 나머지는 그대로다.
-- 두 번 실행하면 두 번째는 아무 일도 하지 않는다.
insert into public.game_config (version, balance)
select latest.version + 1,
    jsonb_set(jsonb_set(jsonb_set(jsonb_set(jsonb_set(latest.balance,
        '{stages,0,seizeAntCount}', '0'::jsonb),
        '{stages,1,seizeAntCount}', '10'::jsonb),
        '{stages,2,seizeAntCount}', '28'::jsonb),
        '{stages,3,seizeAntCount}', '70'::jsonb),
        '{stages,4,seizeAntCount}', '92'::jsonb)
from (select version, balance from public.game_config order by version desc limit 1) as latest
where jsonb_path_query_array(latest.balance, '$.stages[*].seizeAntCount') <> '[0, 10, 28, 70, 92]'::jsonb;

-- 확인: owner_strengths가 0, 10, 28, 70, 92이면 된다.
select version, jsonb_path_query_array(balance, '$.stages[*].seizeAntCount') as owner_strengths
from public.game_config order by version desc limit 1;
