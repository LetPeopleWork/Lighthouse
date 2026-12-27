# Executable via the kind harness chart/tests/upgrade-path/backup-restore.sh, which drives the application's
# own backup and restore over HTTP on a real kind cluster: bundled Postgres 18 on the previous chart release,
# bundled Postgres 19 on this chart. Its summary line reports observed, assertions_failed and setup_failed.
# The harness is optional, run locally or by the optional chart workflow.

Feature: A backup keeps working across the move of the bundled Postgres from 18 to 19
  As a self-hoster running the bundled Postgres (platform-operator)
  I want to restore a backup taken before the chart upgrade into the upgraded database, and to take and restore new backups on it
  So that I keep a working recovery path across the major upgrade

  Scenario: A backup taken before the upgrade restores into the upgraded database and replaces later changes
    Given the previous chart release runs Postgres 18 with my data and a marker
    And I have taken a backup in Settings > Database Management and downloaded it
    And I have written one more table after the backup
    And I have upgraded the chart so the database runs Postgres 19
    When I restore the downloaded backup, and confirm it when Lighthouse says that it cannot verify the backup
    Then the restore completes
    And my marker is present and every table has the rows it had when the backup was taken
    And the table written after the backup is gone

  Scenario: A fresh backup on the upgraded chart restores to the state it was taken in
    Given the chart runs Postgres 19 with my data and a marker
    And I have taken a backup and downloaded it
    And I have written one more table after the backup
    When I restore the downloaded backup
    Then the restore completes
    And my marker is present and every table has the rows it had when the backup was taken
    And the table written after the backup is gone
