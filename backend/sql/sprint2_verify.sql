-- Sprint 2 database verification + demo.  Everything runs inside one transaction and is ROLLED BACK at the end,
-- so your database is left untouched.  (To keep the demo data instead, change the last line to COMMIT.)
--
-- Run:  docker exec -i pitaya-postgres psql -U pitaya_admin -d pitaya_pro < sprint2_verify.sql
\set ON_ERROR_STOP off
\pset pager off
begin;

-- ---------- demo data (rows marked "real" come from the professor's tracker; the rest are illustrative) ----------
insert into "AspNetUsers" ("Id","FirstName","LastName","CreatedAtUtc","EmailConfirmed","PhoneNumberConfirmed","TwoFactorEnabled","LockoutEnabled","AccessFailedCount")
  values ('demo','Demo','Grower',now(),false,false,false,false,0);
insert into farms (user_id, farm_name, region) values ('demo','Demo farm','Darwin');
insert into farm_blocks (farm_id, block_name) select farm_id, b from farms, unnest(array['Home','Work']) b where user_id='demo';
insert into varieties (variety_name) values ('Physical Graffiti'),('Red Meg'),('Purple Meg'),('Hawaiian Orange');

insert into plants (block_id, variety_id, planting_date)
  select b.block_id, v.variety_id, date '2025-01-15'
  from farm_blocks b join varieties v on (b.block_name='Home' and v.variety_name='Physical Graffiti')
                                       or (b.block_name='Work' and v.variety_name in ('Red Meg','Purple Meg'));

-- Tracker "Log" rows.  Row 2 is the real row from dragon_fruit_tracker.xlsx.
insert into plant_observations (block_id, variety_id, plant_id, observation_date, stage, growth, bud_count, flower_count, fruit_count, notes)
select b.block_id, v.variety_id,
       (select p.plant_id from plants p where p.block_id = b.block_id and p.variety_id = v.variety_id limit 1),
       x.d::date, x.stage, x.growth, x.bud, x.flower, x.fruit, x.notes
from (values
  ('Home','Physical Graffiti','2026-09-01','Bud',   'Normal',5,0,0,'illustrative'),
  ('Home','Physical Graffiti','2026-09-08','Flower','Normal',2,1,0,'First flower opened at night'),   -- real row
  ('Work','Red Meg',         '2026-09-08','Bud',   'Min',   3,0,0,'illustrative'),
  ('Work','Red Meg',         '2026-09-15','Flower','Normal',1,4,0,'illustrative'),
  ('Work','Purple Meg',      '2026-09-15','Bud',   'Normal',6,0,0,'illustrative')
) as x(loc,var,d,stage,growth,bud,flower,fruit,notes)
join farm_blocks b on b.block_name=x.loc join varieties v on v.variety_name=x.var;

\echo
\echo '=== 1. Tables and row counts ==='
select 'farms' t, count(*) from farms union all select 'farm_blocks',count(*) from farm_blocks
union all select 'varieties',count(*) from varieties union all select 'plants',count(*) from plants
union all select 'plant_observations',count(*) from plant_observations;

\echo
\echo '=== 2. Tracker Log, newest first ==='
select o.observation_date, b.block_name as location, v.variety_name, o.stage, o.growth, o.bud_count, o.flower_count, o.fruit_count, o.notes
from plant_observations o join farm_blocks b using (block_id) left join varieties v using (variety_id)
order by o.observation_date desc, b.block_name;

\echo
\echo '=== 3. "Current" totals per location: latest observation per (location, variety) ==='
with latest as (
  select distinct on (block_id, variety_id) *
  from plant_observations
  order by block_id, variety_id, observation_date desc, observation_id desc)
select b.block_name as location, sum(bud_count) as buds, sum(flower_count) as flowers, sum(fruit_count) as fruit
from latest l join farm_blocks b using (block_id)
group by b.block_name order by b.block_name;

\echo
\echo '=== 3b. The tracker Summary sheet formula (sum of ALL rows whose Stage matches) for comparison ==='
select b.block_name as location,
  coalesce(sum(bud_count)    filter (where stage='Bud'),0)    as buds,
  coalesce(sum(flower_count) filter (where stage='Flower'),0) as flowers,
  coalesce(sum(fruit_count)  filter (where stage='Fruit'),0)  as fruit
from plant_observations o join farm_blocks b using (block_id)
group by b.block_name order by b.block_name;

\echo
\echo '=== 4. Constraint checks: each of the next 5 statements must ERROR ==='
savepoint s; insert into varieties (variety_name) values ('Red Meg');                      -- duplicate variety name
rollback to s;
savepoint s; insert into plant_observations (block_id, observation_date, stage)
  select block_id, '2026-09-20', 'Sprouting' from farm_blocks limit 1;                     -- stage not in the tracker dropdown
rollback to s;
savepoint s; insert into plant_observations (block_id, observation_date, growth)
  select block_id, '2026-09-20', 'Huge' from farm_blocks limit 1;                          -- growth not in the tracker dropdown
rollback to s;
savepoint s; insert into plant_observations (block_id, observation_date, flower_count)
  select block_id, '2026-09-20', -3 from farm_blocks limit 1;                              -- negative count
rollback to s;
savepoint s; delete from varieties where variety_name='Physical Graffiti';                 -- variety still used by plants
rollback to s;

\echo
\echo '=== 5. Delete rules ==='
\echo '-- deleting the Red Meg plant keeps its 2 observations; their plant_id becomes NULL:'
select count(*) as obs_before from plant_observations;
delete from plants where variety_id = (select variety_id from varieties where variety_name='Red Meg');
select count(*) as obs_after, count(*) filter (where plant_id is null) as obs_without_plant from plant_observations;

\echo '-- deleting the user cascades through farm -> blocks -> plants -> observations:'
delete from "AspNetUsers" where "Id"='demo';
select (select count(*) from farms) farms, (select count(*) from farm_blocks) blocks,
       (select count(*) from plants) plants, (select count(*) from plant_observations) observations,
       (select count(*) from varieties) varieties_kept;

rollback;
