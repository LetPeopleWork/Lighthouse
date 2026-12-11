"""Probe of the Units migration on SQLite: does it lose anything, what does a rebuild cost, is the number counter safe.

Not Lighthouse's schema: the smallest tables that show each kind of reference.
  python3 units_migration_probe.py <empty work directory>
"""
import os, random, sqlite3, sys, threading, time

OLD = """
create table Teams(Id integer primary key autoincrement, Name text, Wip int);
create table Portfolios(Id integer primary key autoincrement, Name text, Size int,
  OwningTeamId int references Teams(Id) on delete set null);
create table WorkItems(Id integer primary key, TeamId int not null references Teams(Id) on delete cascade, Body text);
create table Transitions(Id integer primary key, WorkItemId int not null references WorkItems(Id) on delete cascade);
create index it on Transitions(WorkItemId);
create table Features(Id integer primary key, Ref text);
create table FeaturePortfolio(FeaturesId int references Features(Id) on delete cascade,
  PortfoliosId int references Portfolios(Id) on delete cascade, primary key(FeaturesId, PortfoliosId));
create table Deliveries(Id integer primary key, PortfolioId int not null references Portfolios(Id) on delete cascade);
create table Reports(Id integer primary key, TeamId int references Teams(Id), PortfolioId int references Portfolios(Id),
  check ((TeamId is null) <> (PortfolioId is null)));
create table Snapshots(Id integer primary key, OwnerType int, OwnerId int);
"""
# A rebuild as EF Core does it on SQLite: new table, copy, drop, rename, with enforcement off.
MIGRATE = """
pragma foreign_keys=off;
begin;
create table Units(LevelId int not null, Id int not null, Name text, Wip int, Size int, OwningTeamLevelId int, OwningTeamId int,
  primary key(LevelId, Id), foreign key(OwningTeamLevelId, OwningTeamId) references Units(LevelId, Id) on delete set null);
insert into Units select 1, Id, Name, Wip, null, null, null from Teams;
insert into Units select 2, Id, Name, null, Size, case when OwningTeamId is null then null else 1 end, OwningTeamId from Portfolios;
create table UnitNumbers(Next int not null);
insert into UnitNumbers select coalesce(max(seq), 0) + 1 from sqlite_sequence where name in ('Teams','Portfolios');
create table n(Id integer primary key, TeamId int not null, UnitLevelId int not null default 1, Body text,
  foreign key(UnitLevelId, TeamId) references Units(LevelId, Id) on delete cascade);
insert into n(Id, TeamId, Body) select Id, TeamId, Body from WorkItems; drop table WorkItems; alter table n rename to WorkItems;
create index iw on WorkItems(TeamId, UnitLevelId);
create table n(FeaturesId int references Features(Id) on delete cascade, UnitLevelId int not null default 2, PortfoliosId int not null,
  primary key(FeaturesId, UnitLevelId, PortfoliosId), foreign key(UnitLevelId, PortfoliosId) references Units(LevelId, Id) on delete cascade);
insert into n(FeaturesId, PortfoliosId) select * from FeaturePortfolio; drop table FeaturePortfolio; alter table n rename to FeaturePortfolio;
create table n(Id integer primary key, PortfolioId int not null, UnitLevelId int not null default 2,
  foreign key(UnitLevelId, PortfolioId) references Units(LevelId, Id) on delete cascade);
insert into n(Id, PortfolioId) select * from Deliveries; drop table Deliveries; alter table n rename to Deliveries;
create table n(Id integer primary key, LevelId int not null, UnitId int not null,
  foreign key(LevelId, UnitId) references Units(LevelId, Id) on delete cascade);
insert into n select Id, case when TeamId is null then 2 else 1 end, coalesce(TeamId, PortfolioId) from Reports; drop table Reports; alter table n rename to Reports;
alter table Snapshots add column LevelId int;
update Snapshots set LevelId = OwnerType + 1;
commit;
pragma foreign_keys=on;
"""
def names(db, sql): return sorted(db.execute(sql).fetchall())
BEFORE = ["select w.Id, 'T' || t.Id, t.Name from WorkItems w join Teams t on t.Id = w.TeamId",
  "select x.FeaturesId, 'P' || p.Id, p.Name from FeaturePortfolio x join Portfolios p on p.Id = x.PortfoliosId",
  "select d.Id, 'P' || p.Id, p.Name from Deliveries d join Portfolios p on p.Id = d.PortfolioId",
  "select r.Id, 'T' || t.Id, t.Name from Reports r join Teams t on t.Id = r.TeamId union select r.Id, 'P' || p.Id, p.Name from Reports r join Portfolios p on p.Id = r.PortfolioId",
  "select s.Id, 'T' || t.Id, t.Name from Snapshots s join Teams t on s.OwnerType = 0 and t.Id = s.OwnerId union select s.Id, 'P' || p.Id, p.Name from Snapshots s join Portfolios p on s.OwnerType = 1 and p.Id = s.OwnerId",
  "select p.Id, t.Name, p.Size from Portfolios p left join Teams t on t.Id = p.OwningTeamId", "select Id, WorkItemId from Transitions"]
K = "case u.LevelId when 1 then 'T' else 'P' end || u.Id, u.Name"
AFTER = [f"select w.Id, {K} from WorkItems w join Units u on u.LevelId = w.UnitLevelId and u.Id = w.TeamId",
  f"select x.FeaturesId, {K} from FeaturePortfolio x join Units u on u.LevelId = x.UnitLevelId and u.Id = x.PortfoliosId",
  f"select d.Id, {K} from Deliveries d join Units u on u.LevelId = d.UnitLevelId and u.Id = d.PortfolioId",
  f"select r.Id, {K} from Reports r join Units u on u.LevelId = r.LevelId and u.Id = r.UnitId",
  f"select s.Id, {K} from Snapshots s join Units u on u.LevelId = s.LevelId and u.Id = s.OwnerId",
  "select p.Id, t.Name, p.Size from Units p left join Units t on t.LevelId = p.OwningTeamLevelId and t.Id = p.OwningTeamId where p.LevelId = 2", "select Id, WorkItemId from Transitions"]
def build(r):
    db = sqlite3.connect(":memory:", isolation_level=None); db.execute("pragma foreign_keys=on"); db.executescript(OLD)
    T = list(range(1, r.randint(1, 6) + 1)); P = list(range(1, r.randint(1, 6) + 1))
    for t in T: db.execute("insert into Teams values(?,?,?)", (t, f"team{t}", r.randint(1, 5)))
    for p in P: db.execute("insert into Portfolios values(?,?,?,?)", (p, f"pf{p}", r.randint(1, 50), r.choice(T + [None])))
    if len(T) > 1 and r.random() < .5:  # a deleted unit: its number must not come back
        db.execute("delete from Teams where Id=?", (T.pop(),))
    for i in range(r.randint(0, 12)):
        db.execute("insert into WorkItems values(?,?,?)", (i, r.choice(T), "x")); db.execute("insert into Transitions values(?,?)", (i, i))
        db.execute("insert into Features values(?,?)", (i, f"F{i}"))
        for p in P:
            if r.random() < .4: db.execute("insert into FeaturePortfolio values(?,?)", (i, p))
        db.execute("insert into Deliveries values(?,?)", (i, r.choice(P)))
        db.execute("insert into Reports values(?,?,?)", (i, r.choice(T), None) if r.random() < .5 else (i, None, r.choice(P)))
        k = r.randint(0, 1); db.execute("insert into Snapshots values(?,?,?)", (i, k, r.choice([T, P][k])))
    return db
r = random.Random(6455); lost = dangling = reused = wrong = 0
for _ in range(500):
    db = build(r); seen = max(v for v, in db.execute("select seq from sqlite_sequence where name in ('Teams','Portfolios')"))
    old = [names(db, q) for q in BEFORE]; db.executescript(MIGRATE)
    lost += old != [names(db, q) for q in AFTER]; dangling += bool(db.execute("pragma foreign_key_check").fetchall())
    reused += db.execute("select Next from UnitNumbers").fetchone()[0] <= seen
    # wrong rule, must be caught: every snapshot filled as level 2
    db.execute("update Snapshots set LevelId = 2"); wrong += old[4] != names(db, AFTER[4])
print(f"500 random databases: references changed in {lost}, dangling in {dangling}, number reused in {reused}; wrong fill rule caught in {wrong}")

work = sys.argv[1]; os.makedirs(work, exist_ok=True); path = os.path.join(work, "big.db")
if os.path.exists(path): os.remove(path)
db = sqlite3.connect(path, isolation_level=None); db.execute("pragma journal_mode=wal"); db.execute("pragma foreign_keys=on"); db.executescript(OLD); db.execute("begin")
for t in range(1, 101): db.execute("insert into Teams values(?,?,1)", (t, "t")); db.execute("insert into Portfolios values(?,?,1,?)", (t, "p", t))
body = "x" * 1500
db.executemany("insert into WorkItems values(?,?,?)", ((i, i % 100 + 1, body) for i in range(300000)))
db.executemany("insert into Transitions values(?,?)", ((i, i % 300000) for i in range(1500000))); db.execute("commit")
size = os.path.getsize(path) / 1e6; t = time.time(); db.executescript(MIGRATE); took = time.time() - t
t = time.time(); bad = db.execute("pragma foreign_key_check").fetchall()
print(f"300,000 work items of 1.5 KB, 1,500,000 transitions ({size:.0f} MB): migrated in {took:.1f} s, key check {time.time()-t:.1f} s, dangling {len(bad)}, transitions kept {db.execute('select count(*) from Transitions').fetchone()[0]}")
# the counter, 8 writers at once
got = []; lock = threading.Lock()
def take():
    c = sqlite3.connect(path, isolation_level=None, timeout=30)
    for _ in range(50):
        c.execute("begin immediate"); n = c.execute("update UnitNumbers set Next = Next + 1 returning Next - 1").fetchone()[0]
        c.execute("insert into Units(LevelId, Id, Name) values(?,?,'new')", (random.choice([1, 2, 3]), n)); c.execute("commit")
        with lock: got.append(n)
ts = [threading.Thread(target=take) for _ in range(8)]; [x.start() for x in ts]; [x.join() for x in ts]
print(f"8 writers, 400 units: {len(set(got))} different numbers, lowest {min(got)}")
db.execute("delete from Units where LevelId=1 and Id=1"); left = db.execute("select OwningTeamLevelId, OwningTeamId from Units where LevelId=2 and Id=1").fetchone()
print(f"deleting Team 1: Portfolio 1 stays, its owning team is {left}; its work items left {db.execute('select count(*) from WorkItems where TeamId=1').fetchone()[0]}")
db.close(); os.remove(path)
