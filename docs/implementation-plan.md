# LockerPro Onboarding and Configuration Experience Implementation Plan

## 1. Purpose of this plan

This document describes a detailed implementation plan for improving the first-time experience of LockerPro by introducing a guided onboarding flow before the main configuration screen becomes visible. The goal is to make the app easier to understand, reduce confusion for new users, and help users make the right choices early so the app feels more intuitive and useful from the first launch.

The implementation should focus on a polished, guided experience that:

- explains what the app does in plain language,
- helps the user choose a usage style such as Gaming or Work,
- introduces the schedule concept in a simple way,
- provides sensible default values,
- gives users control over optional behaviors such as snooze, reminders, and sound alerts,
- preserves a smooth experience for returning users who already know the app.

---

## 2. Core product goals

### 2.1 Primary goals

1. Make the app approachable for first-time users.
2. Guide users through setup without overwhelming them.
3. Help users understand the purpose of work/rest schedules.
4. Make configuration choices feel intentional rather than technical.
5. Ensure the app remains simple and clean while still being flexible.

### 2.2 Secondary goals

1. Reduce support friction caused by unclear first-time setup.
2. Improve onboarding completion rates.
3. Create a consistent experience between first launch and later configuration changes.
4. Preserve the current app behavior and settings model while enhancing the flow around it.

---

## 3. Proposed user experience flow

### 3.1 Welcome screen

The first screen shown to a first-time user should be a welcome experience with a friendly introduction.

This screen should:

- greet the user with a simple welcome message,
- explain that the app helps manage screen locking and rest reminders,
- explain that it can be configured for work-focused usage or gaming-focused usage,
- reassure the user that setup is quick and optional settings can be adjusted later,
- include a clear call-to-action such as “Get Started” or “Continue”.

The tone should feel calm, helpful, and encouraging. The message should not be too long. It should explain the app in a way that a new user can understand immediately without reading a manual.

### 3.2 Usage choice screen

After the welcome screen, the user should be asked a simple onboarding question:

- How would you like to use this app?
- Options: Gaming or Work

This selection should not be treated as a purely aesthetic choice. It should influence the default configuration values shown later in the setup process.

For example:

- If the user selects Work, the experience can default to a standard work-oriented schedule and label the time blocks more clearly as work hours and rest hours.
- If the user selects Gaming, the experience can default to a more relaxed evening schedule and use terminology aligned with gaming habits.

The screen should be simple, with one clear choice and a short explanation under each option.

### 3.3 Schedule explanation screen

Before the user is asked to set actual times, the app should explain what the schedule means.

This screen should clearly describe that:

- the app uses a “work ends at” time and a “rest ends at” time,
- the schedule controls when the app transitions between work and rest behavior,
- weekday and weekend schedules can be configured separately,
- the defaults are meant to be a good starting point.

The explanation should be plain-language and not overly technical. The screen should help the user understand why the settings matter without forcing them to read detailed documentation.

### 3.4 Schedule setup screen

The next step should let the user configure the weekday and weekend schedule.

This screen should show:

- weekday schedule setup,
- weekend schedule setup,
- clear labels such as “Work Ends At” and “Rest Ends At”,
- guidance that the defaults are 10:00 PM and 7:00 AM.

The screen should be structured in a simple way:

- one section for weekday schedule,
- one section for weekend schedule,
- optional note explaining that these can be adjusted later in the settings menu.

The defaults should be prefilled so the user does not need to think about every value immediately.

### 3.5 Preferences screen

The final onboarding screen should present optional experience settings in a simple and easy-to-scan format.

The user should be able to review and turn on or off:

- Snooze settings, default: on
- Break reminders, default: off
- Sound alerts, default: on

Each option should include a short explanation so the user understands what it means.

The onboarding should end with a clear action such as:

- “Finish Setup”
- “Start Using LockerPro”

Once completed, the app should transition into its normal running state and the configured values should be saved.

---

## 4. Functional requirements

### 4.1 Welcome experience

- A welcome screen should appear on first launch when the app has not yet been configured.
- The screen should be visually distinct from the main configuration screen.
- It should include a short explanation of the app’s purpose.
- It should include a button to continue to onboarding.

### 4.2 Usage selection

- The user should be able to choose between Gaming and Work.
- The choice should influence default values or the wording shown later in the flow.
- The selection should be saved as part of the user’s settings.

### 4.3 Schedule guidance

- The onboarding should explain the schedule concept before asking for actual times.
- The app should present default values for weekdays and weekends.
- The default values should align with the current app behavior: 10:00 PM and 7:00 AM.

### 4.4 Preferences selection

- The user should see the three preference options clearly.
- Each option should have a default value that is already selected or unselected based on the desired experience.
- The values should be easy to change before finishing onboarding.

### 4.5 Return users

- Users who already completed onboarding should not be forced through the flow again.
- Returning users should go directly to the main app experience or configuration screen.
- Existing settings should remain intact.

---

## 5. Existing app areas that should be considered

The current application already contains several related building blocks. The implementation should fit naturally into the existing structure rather than introducing a disconnected experience.

### 5.1 Existing settings model

The app already has a settings model that includes:

- weekday schedule,
- weekend schedule,
- snooze settings,
- break reminders,
- sound alerts,
- configuration state.

The onboarding flow should use these existing concepts rather than create a parallel system.

### 5.2 Existing UI structure

The UI already has a configuration window and an associated view model. The onboarding experience should either:

- be implemented as a new dedicated window or step-based experience, or
- be integrated into the existing configuration flow in a more guided way.

The recommended approach is a dedicated onboarding experience that is launched only when the app is first run and has not yet been configured.

### 5.3 Existing startup behavior

The app already uses configuration state to determine whether the app is ready to start fully. The onboarding flow should connect to that existing behavior so that first-time users are guided through setup before the app becomes fully active.

---

## 6. Recommended implementation workflow

### Phase 1: Define the onboarding experience structure

Start by defining the screens and the order in which they appear.

The planned order is:

1. Welcome screen
2. Usage selection screen
3. Schedule explanation screen
4. Schedule setup screen
5. Preferences screen
6. Completion step

Each step should have a clear purpose and should not feel repetitive.

### Phase 2: Map onboarding choices to existing settings

Create a clear mapping between each onboarding step and the underlying settings object.

Examples:

- Usage selection updates a mode or preference that influences default schedule wording or default values.
- Schedule setup populates weekday and weekend schedule values.
- Preferences screen controls the boolean flags for snooze, reminders, and sound alerts.

The mapping should be explicit so that each choice has a direct impact on saved settings.

### Phase 3: Design the onboarding UI

The onboarding UI should feel light, structured, and easy to follow.

Important design principles:

- use a simple visual hierarchy,
- keep each screen focused on one main action,
- avoid too much text on each page,
- use clear headings and short explanatory text,
- make the primary action obvious,
- maintain consistent spacing and visual rhythm.

### Phase 4: Implement onboarding launch logic

The app should detect whether the user has completed initial setup.

If the app is running for the first time and has not yet been configured:

- show the onboarding flow,
- allow the user to progress through the steps,
- save the selected values when completed.

If the user already completed onboarding:

- skip the flow,
- open the normal app experience.

### Phase 5: Save and apply settings

When the onboarding flow is completed:

- all selected values should be saved,
- the app should mark itself as configured,
- the scheduler and main app behavior should start using the saved configuration.

This ensures the onboarding is not just a visual experience but a real setup process.

### Phase 6: Integrate with existing configuration screen

Once onboarding is working, the existing configuration screen should remain available for later editing.

The configuration screen should:

- continue to display schedules and preference controls,
- allow the user to refine choices after onboarding,
- reflect the values previously selected during onboarding.

This creates a consistent experience where onboarding gives a guided start and settings later provide full control.

---

## 7. Suggested screen-by-screen behavior

### 7.1 Welcome screen behavior

Purpose:
- establish trust and explain the app.

Content:
- welcome heading,
- short app description,
- short explanation that setup takes only a few steps,
- button to continue.

### 7.2 Usage selection behavior

Purpose:
- help the user choose a context that fits how they will use the app.

Content:
- two option cards or buttons: Gaming and Work,
- one-sentence explanation under each,
- a clear “Continue” button once one is selected.

### 7.3 Schedule explanation behavior

Purpose:
- teach the user what the schedule does before asking for values.

Content:
- short explanation of the schedule model,
- one paragraph for weekday and weekend behavior,
- a note that defaults are already provided.

### 7.4 Schedule setup behavior

Purpose:
- let the user confirm or adjust the schedule.

Content:
- separate weekday and weekend sections,
- editable time values for work ends and rest ends,
- defaults prefilled at 10:00 PM and 7:00 AM,
- simple helper text explaining the meaning of each value.

### 7.5 Preferences behavior

Purpose:
- let the user quickly enable or disable optional features.

Content:
- toggle or checkbox for snooze,
- toggle for break reminders,
- toggle for sound alerts,
- concise explanation under each option.

### 7.6 Completion behavior

Purpose:
- confirm that setup is complete.

Content:
- short success message,
- button to finish and start using the app.

---

## 8. Suggested defaults and behavior rules

### 8.1 Default usage mode

The default experience should be neutral and friendly. The app can use a general default until the user selects a mode.

Recommended behavior:

- If Work is selected, the flow can emphasize productivity and structured breaks.
- If Gaming is selected, the flow can emphasize flexibility and evening usage.

### 8.2 Default schedule values

The default values should be:

- Weekday work ends at: 10:00 PM
- Weekday rest ends at: 7:00 AM
- Weekend work ends at: 10:00 PM
- Weekend rest ends at: 7:00 AM

These default values should appear as prefilled values in the schedule setup step.

### 8.3 Default preference values

Recommended defaults:

- Snooze settings: on
- Break reminders: off
- Sound alerts: on

These defaults should be reflected in both onboarding and the regular settings screen.

---

## 9. Data and state handling

### 9.1 Onboarding state

The app should track whether onboarding has already been completed.

This can be represented through the existing configuration state, or through a dedicated onboarding completion flag if the team prefers a more explicit approach.

### 9.2 Settings persistence

The onboarding values should be stored using the same persistence layer used by the current settings implementation.

That means:

- onboarding choices should be saved as part of the same settings object,
- the regular settings screen should continue to read from the same source of truth,
- later edits should update those saved values properly.

### 9.3 Behavior when settings are changed later

If the user changes settings after onboarding:

- the new values should be saved immediately,
- the onboarding state should not be reset,
- the app should continue to behave normally.

---

## 10. UX writing guidance

The onboarding copy should be clear, descriptive, and encouraging. The language should avoid sounding overly technical or intimidating.

### 10.1 Tone guidelines

Use:

- simple language,
- short sentences,
- direct instructions,
- helpful explanations.

Avoid:

- jargon,
- overly long paragraphs,
- confusing terminology,
- technical implementation details.

### 10.2 Example message structure

Welcome screen example:

- “Welcome to LockerPro”
- “This app helps you manage rest, focus, and screen locking in a simple way.”
- “Let’s set up the basics in just a few steps.”

Usage choice example:

- “How would you like to use LockerPro?”
- “Choose Work for a productivity-focused setup or Gaming for a more relaxed evening schedule.”

Schedule explanation example:

- “Your schedule helps define when your work period ends and when your rest period begins.”
- “You can customize it for weekdays and weekends.”

---

## 11. Visual and interaction design guidance

### 11.1 Screen structure

Each onboarding step should have:

- a heading,
- a short explanation,
- the main controls or choices,
- a button to continue.

### 11.2 Navigation pattern

The flow should be linear and easy to follow.

Recommended navigation behavior:

- “Back” available on later steps,
- “Continue” moves to the next screen,
- “Skip” should not be required but could be made available only if appropriate,
- a progress indicator could be used if the team wants a more guided experience.

### 11.3 Consistency with the rest of the app

The onboarding experience should feel like part of the same product, not like a separate app. It should use the same visual style, spacing, and interaction patterns as the existing UI.

---

## 12. Testing strategy

### 12.1 Functional testing

Test that:

- onboarding appears on first launch,
- the user can move forward and back between steps,
- each selection updates the saved settings correctly,
- defaults are shown as expected,
- the app marks itself as configured after completion,
- returning users do not see onboarding again.

### 12.2 UX testing

Review the experience for:

- clarity,
- speed,
- emotional tone,
- consistency,
- ease of understanding.

### 12.3 Edge cases

Ensure the app handles:

- first launch with no saved configuration,
- repeat launch after setup,
- manual changes from the settings screen,
- empty or invalid time values,
- interrupted flow or cancellation.

---

## 13. Rollout plan

### 13.1 Implementation order

1. Implement the onboarding screen structure.
2. Add the welcome and usage selection experience.
3. Add schedule explanation and schedule setup steps.
4. Add preference toggles.
5. Connect onboarding choices to saved settings.
6. Ensure first-run logic works correctly.
7. Test the full experience end-to-end.
8. Refine copy and layout based on feedback.

### 13.2 Acceptance criteria

The onboarding experience is complete when:

- a first-time user can successfully complete setup,
- the selected values are persisted correctly,
- the app launches correctly after setup,
- the configuration screen still works after onboarding,
- returning users do not get stuck in the onboarding loop.

---

## 14. Risks and mitigation

### 14.1 Risk: onboarding feels too long

Mitigation:
- keep each screen short,
- avoid unnecessary choices,
- make the flow easy to skip or complete quickly.

### 14.2 Risk: defaults do not feel relevant

Mitigation:
- use the Work/Gaming distinction to tailor the experience,
- keep default values simple and familiar.

### 14.3 Risk: configuration becomes confusing

Mitigation:
- explain each setting in plain language,
- use consistent labels,
- keep optional settings visible but not overwhelming.

### 14.4 Risk: first-run logic breaks existing behavior

Mitigation:
- integrate carefully with the current configuration state,
- test both new and existing user paths.

---

## 15. Final recommended outcome

The final result should be a guided onboarding experience that feels welcoming, clear, and useful. The app should introduce itself in a friendly way, help the user choose how they want to use it, guide them through the schedule setup with sensible defaults, and let them decide whether to enable snooze, break reminders, and sound alerts.

This will make the app easier to understand at first launch while preserving the flexibility of the existing configuration experience for more advanced users.
