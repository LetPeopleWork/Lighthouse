// S1 upgrade: today's kind-keyed connection defaults are re-keyed by level.
// Claim: no unit switches between follow and own, and every unit's effective value of every setting
// that applies on its level stays the same. Atoms: kindDefault ~ WorkTrackingSystemConnection.*ForTeams/*ForPortfolios,
// levelDefault ~ the new LevelDefaults rows, follows/own ~ Unit SettingSource + Own* columns,
// applies ~ the setting catalogue (M25, M27), level ~ Unit.LevelId.
module level_default_rekey {
  val Settings = Set("parent", "estimation", "size", "owner", "dependency")
  val Levels = Set(1, 2, 3)
  val Units = Set(1, 2, 3, 4)
  val Vals = Set(0, 1, 2) // 0 = no value (the tracker's own parent / no field)

  // Catalogue: parent sources and estimation on every level; the other three only right above the leaf.
  pure def applies(l: int, s: str): bool = s == "parent" or s == "estimation" or l == 2
  // Today a leaf unit (Team) holds only parent sources and estimation; an upper unit (Portfolio class, any level >= 2) all five.
  pure def holds(l: int, s: str): bool = l >= 2 or s == "parent" or s == "estimation"
  pure def kindOf(l: int): str = if (l == 1) "leaf" else "upper"

  var level: int -> int
  var follows: int -> (str -> bool)
  var own: int -> (str -> int)
  var kindDefault: str -> (str -> int)
  var levelDefault: int -> (str -> int)
  var followsBefore: int -> (str -> bool)
  var effBefore: int -> (str -> int)
  var migrated: bool

  pure def oldEff(lv: int, f: bool, o: int, kd: str -> (str -> int), s: str): int =
    if (f) kd.get(kindOf(lv)).get(s) else o

  // After the re-key: a following unit reads its level's default where the setting applies; where it does not
  // apply (levels 3+ for size, owner, dependency) a following unit reads no value (DS4, recommended).
  pure def newEff(lv: int, f: bool, o: int, ld: int -> (str -> int), s: str): int =
    if (not(f)) o else if (applies(lv, s)) ld.get(lv).get(s) else 0

  action init = {
    nondet lv = Units.setOfMaps(Levels).oneOf()
    nondet fs = Units.setOfMaps(Settings.setOfMaps(Set(true, false))).oneOf()
    nondet os = Units.setOfMaps(Settings.setOfMaps(Vals)).oneOf()
    nondet kd = Set("leaf", "upper").setOfMaps(Settings.setOfMaps(Vals)).oneOf()
    all {
      level' = lv, follows' = fs, own' = os, kindDefault' = kd,
      levelDefault' = Levels.mapBy(l => Settings.mapBy(s => 0)),
      followsBefore' = fs,
      effBefore' = Units.mapBy(u => Settings.mapBy(s => oldEff(lv.get(u), fs.get(u).get(s), os.get(u).get(s), kd, s))),
      migrated' = false,
    }
  }

  // The migration: level 1 takes the leaf default, every upper level (2 and higher) the upper default, for each
  // setting the catalogue offers there. Nothing on a unit is written.
  action migrate = all {
    not(migrated),
    levelDefault' = Levels.mapBy(l => Settings.mapBy(s => if (applies(l, s)) kindDefault.get(kindOf(l)).get(s) else 0)),
    migrated' = true,
    level' = level, follows' = follows, own' = own, kindDefault' = kindDefault,
    followsBefore' = followsBefore, effBefore' = effBefore,
  }

  action step = migrate

  // Nobody switches between follow and own.
  val NoSourceFlip = Units.forall(u => Settings.forall(s => follows.get(u).get(s) == followsBefore.get(u).get(s)))

  // Every setting a unit holds and that applies on its level keeps its effective value.
  val EffectivePreserved = migrated implies Units.forall(u => Settings.forall(s =>
    (holds(level.get(u), s) and applies(level.get(u), s)) implies
      newEff(level.get(u), follows.get(u).get(s), own.get(u).get(s), levelDefault, s) == effBefore.get(u).get(s)))

  // The stronger claim, also over settings that do NOT apply on a unit's level. Expected to be REFUTED:
  // a level-3 unit following today's Portfolio Dependency default reads none afterwards (question DQ1).
  val EffectivePreservedEverywhere = migrated implies Units.forall(u => Settings.forall(s =>
    holds(level.get(u), s) implies
      newEff(level.get(u), follows.get(u).get(s), own.get(u).get(s), levelDefault, s) == effBefore.get(u).get(s)))
}
