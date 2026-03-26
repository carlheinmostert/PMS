# Test Report -- 2026-03-26 (commit bcd3443)

## Summary

| Tier | Passed | Failed | Total | Duration |
|------|--------|--------|-------|----------|
| Tier 1: Unit/Integration | 148 | 0 | 148 | 10.1s |
| Tier 2: E2E (Playwright) | -- | -- | -- | (skipped) |
| **Total** | **148** | **0** | **148** | **10.1s** |

## All Tests

### PMS.Api.Tests (8/8 all passed)

| Test | Result | Duration |
|------|--------|----------|
| GoalsControllerTests.Create_goal_returns_201 | PASS | 12ms |
| GoalsControllerTests.Create_goal_with_boolean_kr_via_api | PASS | 40ms |
| GoalsControllerTests.Employee_list_filtered_by_role | PASS | 32ms |
| GoalsControllerTests.Employee_sees_only_own_goals | PASS | 16ms |
| GoalsControllerTests.Get_nonexistent_goal_returns_404 | PASS | 4ms |
| GoalsControllerTests.HRAdmin_sees_all_goals | PASS | 834ms |
| GoalsControllerTests.Unauthenticated_request_returns_401 | PASS | 2ms |
| GoalsControllerTests.Update_boolean_kr_clamps_value | PASS | 50ms |

### PMS.Application.Tests (49/49 all passed)

| Test | Result | Duration |
|------|--------|----------|
| CreateGoalCommandTests.Create_goal_forces_boolean_kr_target_to_1 | PASS | 11ms |
| CreateGoalCommandTests.Creates_goal_with_key_results | PASS | 1ms |
| CreateGoalCommandTests.Throws_when_employee_not_found | PASS | 8ms |
| UpdateGoalProgressCommandTests.Update_progress_clamps_boolean_kr_to_0_or_1 | PASS | 3ms |
| UpdateGoalProgressCommandTests.Updates_key_result_current_value | PASS | 8ms |
| UpdateGoalProgressCommandTests.Updates_manual_progress | PASS | 63ms |
| GetOrganogramQueryHandlerTests.Handle_ReturnsEmployeeAndDepartmentNodes | PASS | 1ms |
| GetOrganogramQueryHandlerTests.Handle_SetsIsDepartmentHead_WhenEmployeeIsHead | PASS | 19ms |
| ImportEngineTests.Ambiguous_department_name_produces_error | PASS | 7ms |
| ImportEngineTests.Creates_new_employee_when_not_found | PASS | 2ms |
| ImportEngineTests.Creates_new_when_no_id_or_sage_id | PASS | 1ms |
| ImportEngineTests.Deactivates_employee_via_status_field | PASS | 1ms |
| ImportEngineTests.HireDate_comparison_uses_date_only | PASS | 1ms |
| ImportEngineTests.Matches_by_id_when_present | PASS | 2ms |
| ImportEngineTests.Matches_by_sage_id_when_no_id | PASS | 3ms |
| ImportEngineTests.New_department_available_for_employee_resolution | PASS | 2ms |
| ImportEngineTests.Resolves_department_by_name | PASS | 2ms |
| ImportEngineTests.Resolves_head_by_email_on_department | PASS | 8ms |
| ImportEngineTests.Resolves_manager_by_email | PASS | 3ms |
| ImportEngineTests.Unknown_department_name_produces_error | PASS | 79ms |
| ImportEngineTests.Unknown_manager_email_produces_error | PASS | 1ms |
| ImportEngineTests.Updates_existing_employee_when_data_changed | PASS | 0ms |
| GoalDetailFlowTests.Back_to_goals_routes_to_goal_progress | PASS | 0ms |
| GoalDetailFlowTests.Preserves_flow_state_in_response | PASS | 61ms |
| GoalDetailFlowTests.Shows_goal_details_with_actions_list | PASS | 8ms |
| GoalDetailFlowTests.Update_progress_routes_to_kr_update_for_kr_goal | PASS | 1ms |
| GoalDetailFlowTests.Update_progress_routes_to_simple_update_for_no_kr_goal | PASS | 0ms |
| GoalProgressFlowTests.Goal_guid_input_routes_to_goal_detail_with_flow_state | PASS | 2ms |
| GoalProgressFlowTests.Goals_returned_as_list_message_with_menu_row | PASS | 1ms |
| GoalProgressFlowTests.Home_routes_to_main_menu | PASS | 0ms |
| GoalProgressFlowTests.Main_menu_text_routes_to_main_menu | PASS | 0ms |
| GoalProgressFlowTests.No_goals_returns_empty_message_with_menu_button | PASS | 1ms |
| KrUpdateFlowTests.Boolean_kr_shows_yes_no_buttons | PASS | 64ms |
| KrUpdateFlowTests.Cancel_returns_to_goal_detail | PASS | 0ms |
| KrUpdateFlowTests.Empty_input_shows_kr_list | PASS | 4ms |
| KrUpdateFlowTests.Kr_guid_input_transitions_to_value_entry | PASS | 0ms |
| KrUpdateFlowTests.Valid_number_updates_kr_and_returns_to_goal_detail | PASS | 2ms |
| MainMenuFlowTests.Default_input_shows_buttons_with_three_options | PASS | 0ms |
| MainMenuFlowTests.Home_input_routes_to_main_menu | PASS | 2ms |
| MainMenuFlowTests.My_goals_input_routes_to_goal_progress | PASS | 0ms |
| MainMenuFlowTests.Text_fallback_1_routes_to_goal_progress | PASS | 1ms |
| SimpleGoalUpdateFlowTests.Cancel_returns_to_goal_detail_with_flow_state | PASS | 0ms |
| SimpleGoalUpdateFlowTests.Empty_input_shows_prompt_with_cancel_button | PASS | 67ms |
| SimpleGoalUpdateFlowTests.Invalid_input_shows_error_message | PASS | 0ms |
| SimpleGoalUpdateFlowTests.Valid_number_updates_progress_and_returns_to_goal_detail | PASS | 0ms |
| PinAuthServiceTests.HashPin_produces_different_hashes_for_same_pin | PASS | 40ms |
| PinAuthServiceTests.VerifyPin_returns_false_for_malformed_hash | PASS | 0ms |
| PinAuthServiceTests.VerifyPin_returns_false_for_wrong_pin | PASS | 46ms |
| PinAuthServiceTests.VerifyPin_returns_true_for_correct_pin | PASS | 40ms |

### PMS.Domain.Tests (24/24 all passed)

| Test | Result | Duration |
|------|--------|----------|
| ConversationSessionTests.Expire_sets_status_and_clears_flow | PASS | 0ms |
| ConversationSessionTests.IsExpired_returns_false_within_timeout | PASS | 0ms |
| ConversationSessionTests.IsExpired_returns_true_after_timeout | PASS | 13ms |
| ConversationSessionTests.New_session_defaults_to_Active | PASS | 2ms |
| EmployeeTests.Employee_can_have_multiple_roles_via_flags | PASS | 0ms |
| EmployeeTests.Employee_default_preferred_channel_is_Web | PASS | 1ms |
| EmployeeTests.Employee_FullName_returns_first_and_last | PASS | 13ms |
| EmployeeTests.Employee_soft_delete_sets_IsDeleted_and_DeletedAt | PASS | 0ms |
| EmployeeTests.New_employee_has_default_role_Employee | PASS | 1ms |
| GoalTests.Goal_defaults_to_Individual_type | PASS | 16ms |
| GoalTests.Goal_progress_calculated_from_key_results | PASS | 1ms |
| GoalTests.Goal_with_no_key_results_uses_manual_progress | PASS | 0ms |
| GoalTests.New_goal_defaults_to_Draft_status | PASS | 2ms |
| KeyResultTests.Boolean_KR_progress_ignores_target_value | PASS | 0ms |
| KeyResultTests.Boolean_KR_progress_is_0_when_current_is_0 | PASS | 0ms |
| KeyResultTests.Boolean_KR_progress_is_100_when_current_ge_1 | PASS | 0ms |
| KeyResultTests.Progress_capped_at_100_percent | PASS | 8ms |
| KeyResultTests.Progress_percentage_calculated_correctly | PASS | 0ms |
| KeyResultTests.Zero_target_returns_zero_progress | PASS | 0ms |
| NotificationTests.CanRetry_false_when_max_retries_exceeded | PASS | 0ms |
| NotificationTests.CanRetry_true_when_failed_under_max | PASS | 0ms |
| NotificationTests.MarkFailed_increments_retry_count | PASS | 0ms |
| NotificationTests.MarkSent_sets_status_and_timestamp | PASS | 0ms |
| NotificationTests.New_notification_defaults_to_Pending | PASS | 16ms |

### PMS.Infrastructure.Tests (14/14 all passed)

| Test | Result | Duration |
|------|--------|----------|
| GoalDeadlineReminderJobTests.Creates_reminder_for_goals_due_in_7_days | PASS | 623ms |
| GoalDeadlineReminderJobTests.Does_not_create_duplicate_reminders | PASS | 21ms |
| GoalDeadlineReminderJobTests.Does_not_create_reminder_for_goals_due_beyond_7_days | PASS | 20ms |
| NotificationDispatchJobTests.Dispatches_pending_notifications | PASS | 31ms |
| NotificationDispatchJobTests.Ignores_already_sent_notifications | PASS | 614ms |
| SessionExpiryJobTests.Does_not_expire_already_completed_sessions | PASS | 603ms |
| SessionExpiryJobTests.Does_not_expire_recently_active_sessions | PASS | 39ms |
| SessionExpiryJobTests.Expires_sessions_inactive_for_30_minutes | PASS | 1ms |
| RepositoryTests.AddAsync_persists_entity | PASS | 41ms |
| RepositoryTests.FindAsync_filters_correctly | PASS | 604ms |
| RepositoryTests.Soft_deleted_entities_are_filtered_by_default | PASS | 6ms |
| ExcelImportProviderTests.Reads_departments_from_Excel | PASS | 23ms |
| ExcelImportProviderTests.Reads_employees_from_Excel | PASS | 10ms |
| ExcelImportProviderTests.Returns_empty_when_no_departments_sheet | PASS | 1.0s |

### PMS.Web.Tests (38/38 all passed)

| Test | Result | Duration |
|------|--------|----------|
| ClickToEditFieldTests.Cancel_RevertsValueAndFiresValueChanged | PASS | 12ms |
| ClickToEditFieldTests.DirtyIndicator_ShownWhenDirty | PASS | 3ms |
| ClickToEditFieldTests.HideCancel_HidesCancelButtonInEditingMode | PASS | 15ms |
| ClickToEditFieldTests.IsDirty_FalseAfterMarkSaved | PASS | 3ms |
| ClickToEditFieldTests.IsDirty_TrueWhenValueChangedFromOriginal | PASS | 4ms |
| ClickToEditFieldTests.IsEditing_RendersEditTemplateAndCancelButton | PASS | 5ms |
| ClickToEditFieldTests.NotReadOnly_NotEditing_ShowsEditableSpanWithPencil | PASS | 2ms |
| ClickToEditFieldTests.PlaceholderText_ShownInPlaceholderSpan | PASS | 2ms |
| ClickToEditFieldTests.ReadOnly_RendersBoldText_NoPencil | PASS | 2ms |
| ClickToEditFieldTests.ReadOnly_WithNavigateUrl_RendersAnchorLink | PASS | 279ms |
| ClickToEditFieldTests.ShowSageTooltip_RendersAmberIcon | PASS | 6ms |
| EntitySelectorTests.Clear_SetsValueToNull | PASS | 71ms |
| EntitySelectorTests.NotReadOnly_RendersMudAutocomplete | PASS | 2ms |
| EntitySelectorTests.ReadOnly_NoValue_ShowsDash | PASS | 1ms |
| EntitySelectorTests.ReadOnly_WithSageLabel_ShowsSyncedFromSage | PASS | 1ms |
| EntitySelectorTests.ReadOnly_WithValue_ShowsDisplayText | PASS | 231ms |
| EntitySelectorTests.ShowOverrideWarning_RendersAmberTooltip | PASS | 2ms |
| InlineChildEditorTests.AddItem_IncreasesRowCount | PASS | 63ms |
| InlineChildEditorTests.DeleteItem_RemovesRow | PASS | 7ms |
| InlineChildEditorTests.EmptyItems_ShowsNoItemsMessage | PASS | 278ms |
| InlineChildEditorTests.NotReadOnly_ShowsAddButtonWithCustomLabel | PASS | 3ms |
| InlineChildEditorTests.ReadOnly_CellsDontShowPencil | PASS | 2ms |
| InlineChildEditorTests.ReadOnly_HidesAddAndDeleteButtons | PASS | 2ms |
| InlineChildEditorTests.RendersTableWithCorrectColumnHeaders | PASS | 4ms |
| LinkableCollectionTests.CollapsedByDefault | PASS | 2ms |
| LinkableCollectionTests.Expanded_NotReadOnly_ShowsSearchBar | PASS | 325ms |
| LinkableCollectionTests.Expanded_ReadOnly_NoSearchNoUnlink | PASS | 1ms |
| LinkableCollectionTests.ReadOnly_EmptyExpanded_ShowsNoItemsMessage | PASS | 2ms |
| LinkableCollectionTests.ShowOverrideWarning_RendersWarningDiv | PASS | 4ms |
| RelatedCollectionTests.ClickHeader_TogglesExpanded | PASS | 4ms |
| RelatedCollectionTests.CollapsedByDefault_NoListVisible | PASS | 1ms |
| RelatedCollectionTests.Expanded_EmptyItems_ShowsNoItemsMessage | PASS | 9ms |
| RelatedCollectionTests.Expanded_ShowsItemsWithDisplayText | PASS | 269ms |
| RelatedCollectionTests.ShowsCountBadge | PASS | 4ms |
| NavMenuTests.EmployeeRole_SeesDashboardAndGoals_NoOrganisationNoAdmin | PASS | 1ms |
| NavMenuTests.ExecutiveRole_SeesDashboardOrganisationGoals_NoAdministration | PASS | 2ms |
| NavMenuTests.HRAdminRole_SeesAllSectionsIncludingAdministration | PASS | 259ms |
| NavMenuTests.ManagerRole_SeesDashboardOrganisationAndGoals | PASS | 1ms |

### PMS.WhatsApp.Tests (15/15 all passed)

| Test | Result | Duration |
|------|--------|----------|
| GoalFlowTests.Goal_progress_shows_list_message | PASS | 377ms |
| GoalFlowTests.Select_goal_shows_detail | PASS | 60ms |
| GoalFlowTests.Submit_kr_progress_updates_goal | PASS | 140ms |
| GoalFlowTests.Update_progress_prompt_for_kr_goal | PASS | 119ms |
| MainMenuTests.After_pin_setup_shows_main_menu_buttons | PASS | 316ms |
| MainMenuTests.My_goals_button_transitions_to_goal_progress | PASS | 117ms |
| NavigationTests.Back_from_goal_detail_returns_to_progress | PASS | 187ms |
| NavigationTests.Home_from_goal_flow_returns_to_menu | PASS | 132ms |
| NavigationTests.Message_log_created_for_inbound | PASS | 274ms |
| PinFlowTests.First_message_prompts_for_pin | PASS | 62ms |
| PinFlowTests.Invalid_pin_shows_error | PASS | 105ms |
| PinFlowTests.Valid_pin_creates_pin_and_shows_menu | PASS | 398ms |
| WebhookBasicTests.Status_notification_returns_200_without_processing | PASS | 25ms |
| WebhookBasicTests.Unknown_phone_returns_not_registered_message | PASS | 348ms |
| WebhookBasicTests.Webhook_verification_returns_challenge | PASS | 316ms |

## Manual Testing Required

The following acceptance criteria have no automated coverage and require manual verification:

| Phase | Criteria | Description |
|-------|----------|-------------|
| T1 | WA-PIN | PIN setup via real WhatsApp device |
| T1 | WA-MENU | Menu buttons render on actual phone |
| T1 | WA-GOALS | Goal list renders on actual phone |
| T1 | WA-DETAIL | Goal detail renders on actual phone |
| T1 | WA-UPDATE-SIMPLE | Progress update via actual phone |
| T1 | WA-UPDATE-KR | KR update via actual phone |
| T1 | EX1-EX16 | Excel export visual verification |

## Coverage Notes

- **Mapped criteria:** 0 distinct criteria IDs found in test names
- **Unmapped tests:** 148 tests without criteria prefix
- **Test projects:** 6
- **Report generated:** 2026-03-26 13:52:36
