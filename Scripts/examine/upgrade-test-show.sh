#!/usr/bin/env bash
# Shows what the general upgrade test does with a filled database of an older release, and what a developer sees who adds a
# migration that changes stored data. Everything runs in a throwaway worktree of the committed revision; the checkout stays
# as it is.
# Usage: upgrade-test-show.sh <repository>
set -euo pipefail
repo="$1"
here="$repo/Scripts/examine"
source "$here/throwaway-tests.sh"

reminder="FullyQualifiedName~MigrationsThatChangeDataExtendTheUpgradeTest.EveryNewMigrationThatChangesStoredDataIsCoveredByTheUpgradeTest"
upgrade_tests="FullyQualifiedName~UpgradeFromAnOlderReleaseTest.|FullyQualifiedName~UpgradeFromAnOlderReleaseOnPostgresTests."

# add_migration <name> <statement of its Up method>: the same migration for both databases
add_migration() {
  local project
  for project in Sqlite Postgres; do
    cat > "$backend/Lighthouse.Migrations.$project/Migrations/20991231235959_$1.cs" <<CS
using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

[DbContext(typeof(LighthouseAppContext))]
[Migration("20991231235959_$1")]
public class $1 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        $2
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
CS
  done
  echo "  $1, added to both migration projects: $2"
}

remove_migration() {
  rm "$backend"/Lighthouse.Migrations.{Sqlite,Postgres}/Migrations/"20991231235959_$1.cs"
}

# failures_of <label> <lines per message>
failures_of() {
  awk -v most="$2" '
    /^  Failed / { sub(/ \[[^]]*\]$/, ""); print "  failed:" substr($0, 9); next }
    /^  Error Message:/ { inside = 1; lines = 0; next }
    /^  Stack Trace:/ { inside = 0 }
    inside && NF && lines++ < most { print "  " $0 }' "$work/$1.log"
}

newest_of() {
  sed 's|.*/||; s|\.cs$||' | grep -E '^2[0-9]+_' | grep -v Designer | LC_ALL=C sort | tail -1
}

needs_docker
make_the_tree test-databases-recorder.cs upgrade-test-show.cs
build "the tests"

heading "The release the upgrade starts from"
start="$(sed -n 's/.*A filled installation as release \([0-9.]*[0-9]\) left it.*/\1/p' "$backend/Lighthouse.Backend.Tests/Data/InstallationOfAnOlderRelease.cs")"
echo "the upgrade test says it starts from release ${start:-(not found in its comment)}"
if [ -n "$start" ] && git -C "$repo" rev-parse --verify --quiet "v$start^{commit}" >/dev/null; then
  echo "release v$start is from $(git -C "$repo" log -1 --format=%cs "v$start") according to git"
  for project in Sqlite Postgres; do
    echo "  the newest $project migration in it: $(git -C "$repo" ls-tree --name-only "v$start" "Lighthouse.Backend/Lighthouse.Migrations.$project/Migrations/" | newest_of)"
  done
else
  echo "git has no tag v$start here, so its newest migration cannot be shown; fetch the tags with 'git fetch --tags'"
fi
for project in Sqlite Postgres; do
  echo "the newest $project migration in this revision: $(find "$backend/Lighthouse.Migrations.$project/Migrations" -name '*.cs' | newest_of)"
done

for database in SQLite:OnSqlite Postgres:OnPostgres; do
  heading "A filled database of that release, upgraded to the newest version on ${database%%:*}"
  run_tests "${database#*:}" "FullyQualifiedName~ExaminerLooksAtTheUpgrade.${database#*:}"
  cat "$work/${database#*:}.says"
done

heading "The upgrade test itself, on both databases"
run_tests upgrade "$upgrade_tests" "may fail"
result_of upgrade
failures_of upgrade 6
sed -n 's/^  Passed \(.*\) \[.*\]$/  passed: \1/p' "$work/upgrade.log" | LC_ALL=C sort

heading "A developer adds a migration"
echo "without a new migration, the check that reminds a developer:"
run_tests reminder-none "$reminder" "may fail"
echo "  $(result_of reminder-none)"
echo "with a migration that only adds a column:"
add_migration ExaminerAddsAColumn 'migrationBuilder.AddColumn<string>(name: "Examined", table: "Features", nullable: true);'
run_tests reminder-column "$reminder" "may fail"
echo "  $(result_of reminder-column)"
failures_of reminder-column 20
remove_migration ExaminerAddsAColumn
echo "with a migration that changes stored data:"
add_migration ExaminerOverwritesNames "migrationBuilder.Sql(\"UPDATE \\\"Features\\\" SET \\\"Name\\\" = 'overwritten' WHERE \\\"Id\\\" > 2; DELETE FROM \\\"DeliveryNotes\\\";\");"
run_tests reminder-data "$reminder" "may fail"
echo "  $(result_of reminder-data)"
failures_of reminder-data 20

heading "For comparison, an upgrade that loses data"
echo "the migration above overwrites two names and deletes a note, so the upgrade test has something to find"
build "the migration that loses data"
run_tests loses "$upgrade_tests" "may fail"
result_of loses
failures_of loses 6
