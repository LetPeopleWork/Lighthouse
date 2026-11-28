import os
import re
import subprocess
import sys

R = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
B = "Lighthouse.Backend/Lighthouse.Backend/"
TEAM_SAVE = B + "API/Helpers/TeamExtensions.cs"
PORTFOLIO_SAVE = B + "API/Helpers/PortfolioExtensions.cs"
PARENT_SAVE = B + "API/Helpers/WorkTrackingSystemOptionsOwnerExtensions.cs"
DIGEST = B + "Modules/WorkItems/Domain/FetchFingerprint.cs"
SERVICE = B + "Modules/WorkItems/Application/WorkItemService.cs"
TEAM_UPDATER = B + "Services/Implementation/BackgroundServices/Update/TeamUpdater.cs"
PORTFOLIO_UPDATER = B + "Services/Implementation/BackgroundServices/Update/PortfolioUpdater.cs"

TEAM_SEAM = "FullyQualifiedName~Slice05FetchFingerprintTest.Every_fetch_shaping_team_setting_the_operator_saves_reaches_the_team"
PORTFOLIO_SEAM = "FullyQualifiedName~Slice05FetchFingerprintTest.Every_fetch_shaping_portfolio_setting_the_operator_saves_reaches_the_portfolio"
DIGEST_ROWS = "FullyQualifiedName~FetchFingerprintTest.For_ARegisteredPropertyChanges"
SKELETON = "FullyQualifiedName~Slice05FetchFingerprintTest.A_query_edit_makes_the_next_refresh_download_everything_again"
PORTFOLIO_KEPT = ("FullyQualifiedName~Slice05FetchFingerprintTest.A_portfolio_whose_query_changed_keeps_the_features_it_already_stored"
                  "|FullyQualifiedName~Slice05FetchFingerprintTest.A_portfolio_that_moves_to_a_different_connection_starts_from_nothing")

BREAKS = [
    ('S1 the query is not copied from the save onto a Team', TEAM_SAVE, 'team.DataRetrievalValue = teamSetting.DataRetrievalValue;', '_ = teamSetting.DataRetrievalValue;',
     [TEAM_SEAM]),
    ('S2 the work item types are not copied from the save onto a Team', TEAM_SAVE, 'team.WorkItemTypes = teamSetting.WorkItemTypes;', '_ = teamSetting.WorkItemTypes;',
     [TEAM_SEAM]),
    ('S3 the finished-work cutoff is not copied from the save onto a Team', TEAM_SAVE, 'team.DoneItemsCutoffDays = teamSetting.DoneItemsCutoffDays;', '_ = teamSetting.DoneItemsCutoffDays;',
     [TEAM_SEAM]),
    ('S4 the not-started states are not copied from the save onto a Team', TEAM_SAVE, 'team.ToDoStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.ToDoStates));', '_ = StateListEntries.Trimmed(teamSetting.ToDoStates);',
     [TEAM_SEAM]),
    ('S5 the in-progress states are not copied from the save onto a Team', TEAM_SAVE, 'team.DoingStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.DoingStates));', '_ = StateListEntries.Trimmed(teamSetting.DoingStates);',
     [TEAM_SEAM]),
    ('S6 the finished states are not copied from the save onto a Team', TEAM_SAVE, 'team.DoneStates = team.NormalisedStatesFor(StateListEntries.Trimmed(teamSetting.DoneStates));', '_ = StateListEntries.Trimmed(teamSetting.DoneStates);',
     [TEAM_SEAM]),
    ('S7 the state mappings are not copied from the save onto a Team', TEAM_SAVE, 'team.StateMappings = teamSetting.StateMappings', 'team.StateMappings = teamSetting.StateMappings.Take(0)',
     [TEAM_SEAM]),
    ('S8 the query not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.DataRetrievalValue = portfolioSetting.DataRetrievalValue;', '_ = portfolioSetting.DataRetrievalValue;',
     [PORTFOLIO_SEAM]),
    ('S9 the work item types not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.WorkItemTypes = portfolioSetting.WorkItemTypes;', '_ = portfolioSetting.WorkItemTypes;',
     [PORTFOLIO_SEAM]),
    ('S10 the finished-work cutoff not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.DoneItemsCutoffDays = portfolioSetting.DoneItemsCutoffDays;', '_ = portfolioSetting.DoneItemsCutoffDays;',
     [PORTFOLIO_SEAM]),
    ('S11 the not-started states not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.ToDoStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.ToDoStates));', '_ = StateListEntries.Trimmed(portfolioSetting.ToDoStates);',
     [PORTFOLIO_SEAM]),
    ('S12 the in-progress states not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.DoingStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.DoingStates));', '_ = StateListEntries.Trimmed(portfolioSetting.DoingStates);',
     [PORTFOLIO_SEAM]),
    ('S13 the finished states not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.DoneStates = project.NormalisedStatesFor(StateListEntries.Trimmed(portfolioSetting.DoneStates));', '_ = StateListEntries.Trimmed(portfolioSetting.DoneStates);',
     [PORTFOLIO_SEAM]),
    ('S14 the state mappings not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.StateMappings = portfolioSetting.StateMappings', 'project.StateMappings = portfolioSetting.StateMappings.Take(0)',
     [PORTFOLIO_SEAM]),
    ('S15 the owning-team field not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.TakeFeatureOwnerFieldAsSent(portfolioSetting.FeatureOwnerSource, portfolioSetting.FeatureOwnerAdditionalFieldDefinitionId);', '_ = portfolioSetting.FeatureOwnerSource;',
     [PORTFOLIO_SEAM]),
    ('S16 the size-estimate field not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.TakeSizeEstimateFieldAsSent(portfolioSetting.SizeEstimateSource, portfolioSetting.SizeEstimateAdditionalFieldDefinitionId);', '_ = portfolioSetting.SizeEstimateSource;',
     [PORTFOLIO_SEAM]),
    ('S17 the dependency field not copied from the save onto a Portfolio', PORTFOLIO_SAVE, 'project.TakeDependencyFieldAsSent(portfolioSetting.DependencyFieldSource, portfolioSetting.DependencyOverrideAdditionalFieldDefinitionId);', '_ = portfolioSetting.DependencyFieldSource;',
     [PORTFOLIO_SEAM]),
    ('S18 the parent field is not copied from the save onto a Team or a Portfolio', PARENT_SAVE, 'owner.TakeParentOverrideAsSent(settings.ParentOverrideSource, owner.ParentOverrideFieldAsSent(settings));', '_ = settings;',
     [TEAM_SEAM, PORTFOLIO_SEAM]),
    ('D1 the query leaves the digest', DIGEST, '                queryOwner.DataRetrievalValue,', '                string.Empty,',
     [DIGEST_ROWS]),
    ('D2 the work item types leaves the digest', DIGEST, 'Unordered(queryOwner.WorkItemTypes, BetweenItems),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D3 the finished-work cutoff leaves the digest', DIGEST, 'Render(queryOwner.DoneItemsCutoffDays),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D4 the not-started states leaves the digest', DIGEST, 'Unordered(queryOwner.ToDoStates, BetweenItems),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D5 the in-progress states leaves the digest', DIGEST, 'Unordered(queryOwner.DoingStates, BetweenItems),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D6 the finished states leaves the digest', DIGEST, 'Unordered(queryOwner.DoneStates, BetweenItems),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D7 the state mappings leaves the digest', DIGEST, 'Render(queryOwner.StateMappings),', 'Render(queryOwner.StateMappings.Take(0).ToList()),',
     [DIGEST_ROWS]),
    ('D8 the parent sources leaves the digest', DIGEST, 'RenderParentSources(queryOwner.TheEffectiveParentSources()),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D9 the owning-team field leaves the digest', DIGEST, 'Render(portfolio?.FeatureOwnerAdditionalFieldDefinitionId),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D10 the size-estimate field leaves the digest', DIGEST, 'Render(portfolio?.SizeEstimateAdditionalFieldDefinitionId),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('D11 the dependency field leaves the digest', DIGEST, 'Render(portfolio?.DependencyOverrideAdditionalFieldDefinitionId),', 'string.Empty,',
     [DIGEST_ROWS]),
    ('K1 a Team never downloads the whole query after an edit (kept host row: the refresh skeleton)', SERVICE, 'RefreshWorkItems(team, fetchShape.Changed)', 'RefreshWorkItems(team, false)',
     [SKELETON]),
    ('K2 the stored refresh record of a Team keeps another mode (kept host row: the refresh skeleton)', TEAM_UPDATER, 'Mode = outcome.Mode,', 'Mode = SyncMode.Delta,',
     [SKELETON]),
    ('K3 the stored refresh record of a Team keeps no fetched count (kept host row: the refresh skeleton)', TEAM_UPDATER, 'RecordsFetched = outcome.RecordsFetched,', 'RecordsFetched = 0,',
     [SKELETON]),
    ('K4 the stored refresh record of a Portfolio keeps another mode (kept host rows of the Portfolio)', PORTFOLIO_UPDATER, 'Mode = outcome.Mode,', 'Mode = SyncMode.Delta,',
     [PORTFOLIO_KEPT]),
    ('K5 the stored refresh record of a Portfolio keeps no scanned count (kept host rows of the Portfolio)', PORTFOLIO_UPDATER, 'RecordsScanned = outcome.RecordsScanned,', 'RecordsScanned = 0,',
     [PORTFOLIO_KEPT]),
    ('K6 the stored refresh record of a Portfolio keeps no fetched count (kept host rows of the Portfolio)', PORTFOLIO_UPDATER, 'RecordsFetched = outcome.RecordsFetched,', 'RecordsFetched = 0,',
     [PORTFOLIO_KEPT]),
    ('K7 the stored refresh record of a Portfolio is marked failed (kept host rows of the Portfolio)', PORTFOLIO_UPDATER, 'Success = success,', 'Success = false,',
     [PORTFOLIO_KEPT]),
]

only = sys.argv[1:]
for name, path, old, new, own in BREAKS:
    if only and name.split()[0] not in only:
        continue
    full = os.path.join(R, path)
    src = open(full, encoding="utf-8").read()
    if src.count(old) != 1:
        print(f"=== {name}\nSKIPPED: the line occurs {src.count(old)} times in {path}")
        continue
    open(full, "w", encoding="utf-8").write(src.replace(old, new))
    try:
        p = subprocess.run(["env", "-u", "LinearAPIKey", "dotnet", "test", "Lighthouse.Backend/Lighthouse.Backend.Tests",
                            "-c", "Debug", "--filter", "|".join(own)], cwd=R, capture_output=True, text=True,
                           timeout=900)
        out = p.stdout + p.stderr
        print("=== " + name, flush=True)
        for line in out.splitlines():
            if re.match(r"\s*(Failed [A-Za-z]|.*error [A-Z]+[0-9]+|These saved)", line):
                print(line.strip()[:260])
        found = re.findall(r"(?:Failed!|Passed!).*", out)
        print(found[-1] if found else "NO SUMMARY (the edit did not compile)", flush=True)
    finally:
        subprocess.run(["git", "checkout", "--", path], cwd=R, check=True)

clean = subprocess.run(["git", "diff", "--stat", "--", B], cwd=R, capture_output=True, text=True).stdout.strip()
print("=== production files after the breaks: " + ("git diff is clean" if not clean else "NOT CLEAN\n" + clean))
