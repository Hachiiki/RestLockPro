# 🎨 RestLock UI/UX Design System

This document outlines the design language, architectural patterns, and component usage for the RestLock WPF application. The goal is to maintain a consistent, premium, and native **Windows 11 Fluent Design** experience across all screens.

---

## 1. Technology Stack

The UI is built entirely on a modern, clean .NET 10 WPF stack:

| Layer | Technology |
|---|---|
| **Framework** | .NET 10.0 (`net10.0-windows`) |
| **UI Library** | `WPF-UI` (by lepo.co) v4.3.0 — Native Windows 11 Fluent controls, Mica backdrops, vector icons |
| **Architecture** | MVVM via `CommunityToolkit.Mvvm` 8.4.2 |
| **DI** | `Microsoft.Extensions.Hosting` for loose coupling and testable UI code |

---

## 2. Core Design Philosophy

RestLock moves away from the "legacy" default WPF look. It follows the Windows 11 design language, which prioritizes:

- **Quiet & Restrained:** Color is used sparingly for accents and warnings, not for decoration. Backgrounds are muted.
- **Depth & Material:** Uses **Mica** (a translucent, blurred desktop backdrop) to make windows feel integrated into the OS.
- **Native Geometry:** Standardized corner radii (`8px` for windows/cards, `4px` for internal elements) and 1px subtle borders.
- **Zero Custom Control Templates:** We do not write `<ControlTemplate>` blocks. We use WPF UI's built-in controls and properties (`Appearance`, `Icon`) to guarantee OS-native styling.

---

## 3. Global Theming (`App.xaml`)

The theme is applied globally in `App.xaml` to ensure every standard WPF control inherits the Windows 11 Dark Mode look.

- **Dictionaries:** `ui:ThemesDictionary Theme="Dark"` and `ui:ControlsDictionary`.
- **Font:** `Segoe UI Variable Display` (The native Windows 11 system font).
- **Palette:**

| Token | Color |
|---|---|
| **Window Base** | Transparent (allows Mica to show through) |
| **Card / Dialog Base** | `#1C1C1C` / `#2C2C2C` |
| **Borders** | `#3F3F3F` or WPF UI's `ControlElevationBorderBrush` |
| **Primary Text** | `#FFFFFF` |
| **Secondary Text** | `#C5C5C5` / `#808080` |
| **Accent (Action)** | Windows Blue (`#4CC2FF` or `Appearance="Primary"`) |
| **Accent (Danger)** | Red (`#FF4444` or `Appearance="Danger"`) |
| **Accent (Warning)** | Yellow (`#FFB900`) |

---

## 4. Architectural Rules (MVVM)

To keep UI code testable and clean:

1. **Empty Code-Behind:** `xaml.cs` files must remain almost empty. They only contain the constructor (to wire up `DataContext` and `RequestClose` actions) and strict OS-level overrides (like `OnPreviewKeyDown` to block Alt+F4).
2. **No UI Logic in ViewModels:** ViewModels expose data (`ObservableProperty`) and commands (`RelayCommand`), but never manipulate UI elements directly.
3. **Window Instantiation:** Windows are instantiated via Dependency Injection, passing the ViewModel into the Window's constructor.

---

## 5. Window Taxonomy

RestLock uses three distinct window structures based on the required user experience.

### A. Full-Screen Overlays (System Interrupts)

*Used for:* `LockScreenWindow`, `CountdownWindow`, `UnlockOverlay`

| Property | Value |
|---|---|
| **Structure** | `WindowState="Maximized"`, `WindowStyle="None"`, `Topmost="True"` |
| **Behavior** | Takes over the entire monitor. Cannot be dragged, resized, or closed normally. Used when the app forces a rest period. |
| **Styling** | `WindowBackdropType="Mica"`. No Title Bar. Typography is massive (42pt–140pt) to ensure visibility from a distance. |

### B. Dialog Windows (Alerts & Notifications)

*Used for:* `WarningWindow`, `BreakReminderWindow`

| Property | Value |
|---|---|
| **Structure** | Fixed `Height` and `Width`, `WindowStartupLocation="CenterScreen"`, `WindowCornerPreference="Round"` |
| **Behavior** | Topmost, but does not cover the whole screen. Allows the user to see their work around the edges. Contains a `ui:TitleBar` so it feels like a native OS dialog. |
| **Styling** | `WindowBackdropType="Mica"`. Centered content. Uses `ui:SymbolIcon` (e.g., `Alert24`, `Coffee24`) to anchor the visual hierarchy. |

### C. Application Windows (Configuration & Dashboards)

*Used for:* `SettingsWindow`, `PreviewDashboardWindow`

| Property | Value |
|---|---|
| **Structure** | Standard resizable window or `NoResize`. Contains a full `ui:TitleBar`. |
| **Behavior** | The primary interactive hub for the user. |
| **Styling** | Uses `TabControl` for categorization. Uses `ui:CardControl` and `ui:CardExpander` to group related settings into neat, rounded rectangles (mimicking the Windows 11 Settings app). |

---

## 6. Component Usage Guidelines

### Buttons

Always use `<ui:Button>`. Never use standard `<Button>` without styling.

| Action | Appearance |
|---|---|
| **Primary** (e.g., "Save & Start", "Become a Pro") | `Appearance="Primary"` (Windows Blue) |
| **Danger** (e.g., "Shut down") | `Appearance="Danger"` (Red) |
| **Secondary / Dismiss** (e.g., "Dismiss", "Skip Break") | `Appearance="Secondary"` (Subtle Gray / Transparent) |
| **Icons** | Always include an `Icon` property (e.g., `Icon="Power24"`) where applicable |

### Icons

Always use `<ui:SymbolIcon>`. Do not use emojis or custom SVG paths.

- **Sizing:** `16` or `20` for inline text/icons, `24` for standard UI elements, `32`–`56` for dialog headers.
- **Naming:** Microsoft Fluent System Icons (e.g., `LockClosed24`, `WeatherMoon24`).

### Layout & Cards

- Do not use raw `Border` elements for grouping unless absolutely necessary. Prefer `<ui:CardControl>` or `<ui:CardExpander>`.
- *Note on WPF UI v4:* `CardControl` does not support a `Footer` property. To place complex content inside a card, wrap it in a `<StackPanel>` and place it as the `Content` of the `CardControl`.

### Progress Bars

Always use the standard `<ProgressBar>`. WPF UI automatically styles it with a sleek, thin Windows 11 appearance. Do not create custom gradient progress bars.

---

## 7. Advanced & Custom Effects

### The Holographic Hover Effect (Premium Feature)

Used exclusively for the "Get RestLock Pro" card on the Lock Screen. Creates a premium, eye-catching call-to-action.

**Architecture:** A `Grid` containing three overlapping layers:

1. `HoloGlow` — A `Border` with a rainbow `LinearGradientBrush` and a `BlurEffect` (Opacity 0 by default).
2. `CardRoot` — The actual dark glass card containing the button.
3. `HoloBorder` — A `Border` with a 2px transparent rainbow border (Opacity 0 by default).

**Animation:** Triggered by `Mouse.MouseEnter` via XAML `Storyboard`:

- Scales `CardRoot` to `1.08`
- Rotates `CardRoot` to `2` degrees
- Fades in the Glow and Shimmer layers
- Spins the `HoloBorder` gradient infinitely (`0` to `360` degrees)

**Reset:** `Mouse.MouseLeave` reverses all animations back to default.

---

## 8. System Tray Integration

RestLock uses WinForms `NotifyIcon` for the system tray because WPF lacks a native tray icon.

- **Modern Menu Hack:** To avoid the legacy WinForms `ContextMenuStrip` look, we intercept `_notifyIcon.MouseUp`.
- We then construct a native WPF `System.Windows.Controls.ContextMenu`, populate it with `ui:SymbolIcon` menu items, and display it using `Placement="MousePoint"`.
- This ensures the right-click tray menu perfectly matches the Windows 11 Dark / Mica theme of the rest of the application.

---

## 9. Known Constraints & Best Practices

| Constraint | Guidance |
|---|---|
| **Mica Requirement** | To use `WindowBackdropType="Mica"`, the window must inherit from `ui:FluentWindow`, have `Background="Transparent"`, and ideally `ExtendsContentIntoTitleBar="True"`. |
| **Topmost Locking** | For full-screen lock screens, a `DispatcherTimer` runs every 500ms to force `Topmost = true` and `Activate()`, preventing users from bypassing the lock via Alt+Tab or Task Manager. |
| **Resource Cleanliness** | Unused converters (like `ProgressToWidthConverter`) should be deleted from the codebase in favor of native WPF UI controls (`<ProgressBar>`) to reduce maintenance overhead. |
