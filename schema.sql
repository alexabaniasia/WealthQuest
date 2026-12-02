-- WealthQuest: complete setup. Safe to run on a fresh Supabase project.
create table if not exists profiles (
  id uuid primary key references auth.users(id) on delete cascade,
  username text not null, avatar_url text,
  virtual_balance numeric not null default 10000, xp int not null default 0, level int not null default 1,
  streak_days int not null default 0, last_login_date timestamptz, portfolio text default '{}');
create unique index if not exists profiles_username_key on profiles (lower(username));
create table if not exists lesson_progress (
  id uuid primary key default gen_random_uuid(), user_id uuid references profiles(id) on delete cascade,
  skill_id int not null, mini_lesson_index int not null, completed bool default false, net_profit_loss numeric default 0);
create table if not exists transactions_log (
  id uuid primary key default gen_random_uuid(), user_id uuid references profiles(id) on delete cascade,
  title text not null, amount_delta numeric not null, category text, created_at timestamptz default now());

create table if not exists quiz_results (
  id uuid primary key default gen_random_uuid(), user_id uuid references profiles(id) on delete cascade,
  skill_id int not null, perfect bool not null default false, unique (user_id, skill_id));

alter table profiles enable row level security;
alter table quiz_results enable row level security;
alter table lesson_progress enable row level security;
alter table transactions_log enable row level security;

drop policy if exists "read profiles" on profiles;
drop policy if exists "insert own profile" on profiles;
drop policy if exists "update own profile" on profiles;
drop policy if exists "own lessons" on lesson_progress;
drop policy if exists "read own log" on transactions_log;
drop policy if exists "write own log" on transactions_log;
drop policy if exists "own quiz results" on quiz_results;
drop policy if exists "delete own log" on transactions_log;
create policy "own quiz results" on quiz_results for all to authenticated using (user_id = auth.uid()) with check (user_id = auth.uid());
create policy "delete own log" on transactions_log for delete to authenticated using (user_id = auth.uid());
create policy "read profiles" on profiles for select to authenticated using (true);
create policy "insert own profile" on profiles for insert to authenticated with check (id = auth.uid());
create policy "update own profile" on profiles for update to authenticated using (id = auth.uid()) with check (id = auth.uid());
create policy "own lessons" on lesson_progress for all to authenticated using (user_id = auth.uid()) with check (user_id = auth.uid());
create policy "read own log" on transactions_log for select to authenticated using (user_id = auth.uid());
create policy "write own log" on transactions_log for insert to authenticated with check (user_id = auth.uid());

create or replace function public.handle_new_user() returns trigger
language plpgsql security definer set search_path = public as $$
begin
  insert into public.profiles (id, username)
  values (new.id, coalesce(new.raw_user_meta_data->>'username', split_part(new.email, '@', 1)));
  return new;
end; $$;
drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created after insert on auth.users for each row execute function public.handle_new_user();
-- Demo build: game rules run in the browser. Add server-side validation before a public launch.

-- Lets a signed-in player delete their own account (cascades to all their data).
create or replace function public.delete_my_account() returns void
language plpgsql security definer set search_path = public, auth as $$
begin delete from auth.users where id = auth.uid(); end; $$;
revoke all on function public.delete_my_account() from public, anon;
grant execute on function public.delete_my_account() to authenticated;

-- Bank & Loans
alter table profiles add column if not exists savings numeric not null default 0;
alter table profiles add column if not exists savings_at timestamptz;
alter table profiles add column if not exists loan_balance numeric not null default 0;
alter table profiles add column if not exists loan_apr numeric not null default 0;
alter table profiles add column if not exists loan_payment numeric not null default 0;
alter table profiles add column if not exists loan_at timestamptz;
alter table profiles add column if not exists credit_score int not null default 650;
alter table profiles add column if not exists net_worth numeric not null default 10000;

-- Times stored as Unix seconds (time-zone proof)
alter table profiles add column if not exists savings_ts bigint;
alter table profiles add column if not exists loan_ts bigint;
alter table profiles add column if not exists claim_ts bigint;
