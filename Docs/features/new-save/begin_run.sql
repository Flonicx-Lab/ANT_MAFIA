-- 옛 형식 진행을 보관하고 begin_run을 바꾼다. 실행해 보지 않았다.
-- 게임이 새 형식으로 이어하기를 연결하기 전에 서버를 먼저 바꾼다.

-- 1) 실행 전 확인: progress 열이 jsonb 인지, begin_run 이 security definer(prosecdef = true)인지 본다.
--    security definer 가 아니면 정책이 없는 보관 표에 쓸 수 없으므로 멈춘다.
select data_type from information_schema.columns
where table_schema = 'public' and table_name = 'run_progress' and column_name = 'progress';

select prosecdef, pg_get_functiondef(oid) from pg_proc
where proname = 'begin_run' and pronamespace = 'public'::regnamespace;

-- 2) 보관 표를 만든다. 정책을 두지 않아 클라이언트는 읽고 쓸 수 없다.
create table if not exists public.run_progress_old (like public.run_progress);
alter table public.run_progress_old enable row level security;

-- 3) 1)에서 읽은 begin_run 정의를 여기에 붙이고, 진행이 있으면 AM001 로 거절하는 검사 바로 앞에
--    아래 두 문장을 넣어 create or replace 로 실행한다.
--
--   insert into public.run_progress_old
--   select * from public.run_progress
--   where user_id = auth.uid() and not (progress ? 'heist');
--
--   delete from public.run_progress
--   where user_id = auth.uid() and not (progress ? 'heist');
