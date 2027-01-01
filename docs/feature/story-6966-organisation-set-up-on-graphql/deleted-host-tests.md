# Host tests deleted in Story 6966, and what proves their rules now

One row per deleted test. Test names are of the classes in `Lighthouse.Backend.Tests` unless a path says otherwise.
"Oracle" is `Acceptance/OrganisationSetUpOverGraphQl/BlackoutCalendarOverGraphQlTest`.

## A-S2, blackout days and recurring rules

| Deleted test | Rule | Proven now by |
|---|---|---|
| `BlackoutPeriodsControllerAuthorizationTests` and `RecurringBlackoutRulesAuthorizationTests`: `GetAll_AsNonPremiumUser_DoesNotReturn403` (2) | Reading needs no Premium | `Reading_the_calendar_is_open_without_a_right_or_Premium` in `BlackoutPeriodsControllerTest` and `RecurringBlackoutRulesControllerTest` |
| The same two classes: `Create_`, `Update_`, `Delete_AsNonPremiumUser_Returns403` (6) | A change without Premium answers 403 | `A_change_is_for_a_System_Admin_with_a_Premium_license` in both controller tests (the guard is on the action); `LicenseGuardAttributeTest.LicenseGuard_RequirePremium_UserIsNotPremium_ReturnsForbid` (what the guard answers) |
| `RecurringBlackoutRulesLifecycleIntegrationTest.EditRule_WeekendsBecomeEveryFourthFriday_...` | A new and an edited rule are listed as they are | Oracle `A_new_recurring_rule_is_stored_and_announced_once` and `An_edited_recurring_rule_is_stored_and_announced_once`, both read back through the REST controller; `RecurringBlackoutRulesControllerTest.A_change_that_was_made_answers_as_it_did` (status). "Friday every 4 week(s)" was text the deleted test put together itself; the product never shows it |
| `...DeleteRule_RemovesItFromTheList` | A deleted rule is gone | Oracle `A_deleted_recurring_rule_is_gone_and_announced_once`; the status as above |
| `...DeleteRule_UnknownId_Returns404` | 404 | `RecurringBlackoutRuleServiceTest.Delete_UnknownId_IsNotFoundWithId`, `RecurringBlackoutRulesControllerTest.Delete_UnknownId_ReturnsNotFoundWithTheSentence` |
| `...CreateRule_WithNoWeekdays_...` and `...WithIntervalBelowOne_...` | 400 with the sentence | `RecurringBlackoutRuleServiceTest.Create_InvalidDto_IsRefusedAndDoesNotPersist` (both rows, exact sentence), `RecurringBlackoutRulesControllerTest.Create_RuleNotAccepted_ReturnsBadRequestWithTheSentence` |
| `...CreateRule_WithEndBeforeStart_...` | 400 with the sentence | `RecurringBlackoutRuleServiceTest.Create_EndBeforeStart_IsRefused`, the same controller test |
| `RecurringBlackoutRulesDeliveryIntegrationTest`: `...DateStepsOverTheRecurringSpan` and `...IdenticalToEquivalentOneOffPeriod` | Rule days shift a Feature's date, as one-off days do | `BlackoutPeriodServiceTest.GetEffectiveBlackoutDays_WithRecurringWeekendRule_...` (rules become ordinary days), `BlackoutForecastShiftDeliveryDtoTest.FeatureWithFutureBlackoutDays_...` (days shift the date), `DeliveriesControllerTest.GetByPortfolio_ABlackoutPeriodBeforeAFeatureIsDone_ShowsTheShiftedDate` (the days reach the row) |
| `...LikelihoodComputedOnTheWorkingDayCount` | Blackout days are not counted in the likelihood | `BlackoutForecastShiftDeliveryDtoTest.TwoBlackoutDaysBeforeTheTargetDate_AreNotCountedInTheLikelihood` |
| `...WeekendRuleWithoutEnd_DeliveryAndFeatureDatesMatchWhenForecastRunsPastTheTargetDate` | A rule counts past the target date | `BlackoutForecastShiftDeliveryDtoTest.WeekendRuleWithoutEnd_CountsPastTheTargetDateAsFarAsTheForecastRuns` |
| `...OneOffPeriodAfterTheTargetDate_DeliveryAndFeatureDatesMatch` | One-off days count past the target date | `BlackoutPeriodServiceTest.GetEffectiveBlackoutDays_NoRecurringRules_ReturnsExactlyTheOneOffPeriods` (the window leaves none out), then as in the row above |
| `...TwoTeamsWithLongTails_DeliveryDatesSkipEveryWeekend` | The days reach as far as the Delivery runs | `BlackoutForecastShiftDeliveryDtoTest.WeekendRuleWithoutEnd_TwoTeamsWithLongTails_CountsAsFarAsTheDeliveryRuns` |
| `RecurringBlackoutRulesWriteBackIntegrationTest`: shifted date, same as one-off (2) | What is written back skips rule days | `BlackoutForecastShiftWriteBackTest.ForecastWriteBackPlan_WeekendRule_WritesTodayPlusWorkingDaysSkippingEveryWeekend` and `..._FeatureWithFutureBlackoutDays_WritesTheShiftedDate` |
| `...NoRecurringRulesAndNoOneOffPeriods_WritesTheUnchangedDate` | Without blackout days the date stays | `BlackoutForecastShiftWriteBackTest.ForecastWriteBackPlan_FeatureWithNoBlackoutPeriods_WritesTheUnchangedDate` |
