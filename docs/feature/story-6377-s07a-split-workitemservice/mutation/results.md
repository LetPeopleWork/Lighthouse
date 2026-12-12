# Mutation testing — 6377 (split WorkItemService)

## S1

Run 2026-12-12 against `main` @ `66c9a8189`. Gate is 80 % kill rate on the slice's files. Backend only: the slice
changes no frontend file, so the frontend gate is N/A.

| stack | score | tested | killed | survived | no coverage | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET) | **79.75 %** | 79 | 63 | 9 | 7 | 0 | 2 m 52 s |
| Backend, kill round (Stryker.NET) | **100 %** | 79 | 79 | 0 | 0 | 0 | 2 m 45 s |

Configs: `stryker.6377.s1.backend.json` (first run), `stryker.6377.s1.killround.json` (the same plus the three new
test classes). The first run's "will be tested" line said 72 and the score counts 7 no-coverage mutants on top, hence 79.
The kill round re-ran the same three files in full, so its score is the whole slice's score, not a narrowed one.

### Backend

| file | first run killed / survived / no coverage | first run | kill round |
| --- | --- | --- | --- |
| `RemainingWorkRefresh.cs` | 52 / 5 / 0 | 91.2 % | 57 of 57 killed |
| `DefaultFeatureSize.cs` | 11 / 3 / 0 | 78.6 % | 14 of 14 killed |
| `PortfoliosFedByTeam.cs` | 0 / 1 / 7 | 0 % | 8 of 8 killed |

The filter lists unit classes only: `WorkItemServiceTest`, `WorkItemServiceFetchDecisionTest`,
`DefaultSizedWorkReadsThePortfolioOnceTest`, `DefaultFeatureSizingOverrideStatesTest`, `DefaultFeatureSizingTest`,
`ZeroDefaultFeatureSizeTest`, `FeatureHasNoChildWorkItemsYetTest`, `WorkItemDomainEventsGoldTest`. Every acceptance,
integration, host and container suite is out (`check-stryker-config.py` said OK for both configs). The integration
classes that exercise `PortfoliosFedByTeam` through a host stay out, which is why that file showed 0 % at first:
the unit builder hands it a team that feeds no portfolio.

Comparison with the moved code's earlier record: no earlier run scored these methods as a whole. The 5687 run
(`epic-5687-faster-updates`) scored `WorkItemService.cs` at 73.5 % over other lines, and bug 6697 killed 6 of 6
hand-applied mutants on the `remainingWork <= 0` guard, which sits in `RemainingWorkRefresh.AssignExtrapolatedWorkToTeams`
and stays killed here. So the survivors below were already missing tests before the move; the move added none.

### Closed by this pass

New unit tests, no host started, each killing the mutants named (the kill round shows each one now killed):

| mutant (file, line) | test | what it pins |
| --- | --- | --- |
| `DefaultFeatureSize` 23, `Remove` dropped | `DefaultFeatureSizeTest.Loading_the_Portfolio_again_forgets_the_default_size_worked_out_before` | a second pass over the Portfolio sizes from the Features closed since, not from the remembered value |
| `DefaultFeatureSize` 67, `f.Size > 0` to `>= 0` | `DefaultFeatureSizeTest.A_Feature_that_closed_with_no_work_does_not_count_towards_the_percentile` | closed Features of size 0 are left out of the percentile sample |
| `DefaultFeatureSize` 81, `Add` dropped | `DefaultFeatureSizeTest.The_percentile_is_worked_out_once_however_often_the_default_size_is_asked` | the closed Features are read once per pass |
| `RemainingWorkRefresh` 29, `Save()` dropped | `RemainingWorkRefreshTest.A_refresh_saves_the_Features_it_changed` | the refresh saves once |
| `RemainingWorkRefresh` 79, `<` to `<=` | `RemainingWorkRefreshTest.A_Feature_in_an_override_state_whose_real_work_equals_the_default_size_keeps_its_real_work` | real work equal to the default size is kept |
| `RemainingWorkRefresh` 117, `FirstOrDefault` to `First` | `RemainingWorkRefreshTest.Default_work_goes_to_every_Team_when_no_Team_that_holds_work_is_known_any_more` | a Team that worked on a Feature and is gone no longer breaks the pass |
| `RemainingWorkRefresh` 153, warning dropped or emptied | `RemainingWorkRefreshTest.A_default_sized_Feature_with_no_Team_to_give_work_to_is_reported_as_a_warning` | the warning names the Feature and the Portfolio |
| `PortfoliosFedByTeam` 18, 24, 26, 39, 40, 45 (all 8) | the four scenarios of `PortfoliosFedByTeamTest` | Portfolio skipped when gone; refreshed when found; the Team's own connection is not read again; another connection is read once for several Portfolios; a deleted connection gives no default size |

I did not run each mutant by hand against the new tests; the kill round applied all 79 mutants and killed every
one, which is the check each test carries. Before the round the three new classes passed on their own (11 of 11).

### Accepted survivors

None. The kill round has no survivor and no no-coverage mutant in the slice's files. The slice's `// Stryker disable`
lines were moved with the code and stay: 49 mutants are ignored across the three files (35 + 10 + 4), each behind an inline
justification (trace log lines) the code already carried.

### Not mutated

`WorkItemService.cs` itself: the slice only removes code from it, so there is nothing new to score there.
