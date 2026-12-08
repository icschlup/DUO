# Windows validation

[Português (Brasil)](VALIDACAO.md) · **English** · [Build and test commands](../README.en.md#build-and-test)

## December 8, 2026 checks

The session-list build passed **174 checks**. Synthetic logs simulated two Codex conversations and one Claude Code conversation. Tests covered ordering, latest activity, duplicate logs, click and Enter targets, pause, language switching, scrolling with a fourth session, completion, cancellation, expiry and the empty state. Navigation targets were intercepted during the test. The guide screenshots use only simulated data.

The suite passed **161 checks** on the dual-monitor workstation. Tests clicked the bubble with the navigation target intercepted, matched a Claude Desktop native ID, rejected ambiguous mappings and distinguished completion from cancellation. Simulated clock advances covered the three snooze intervals, early wake and wake after full screen. Simulated revisions confirmed that detecting a change offers installation. Local monitoring and window startup were checked separately from update downloads.

## Published build, December 7, 2026

The **Waiting for you** build passed **135 checks** on the dual-monitor workstation. Real WinForms windows covered each display in an isolated test desktop. The suite checked hiding, restoration at the original position, visibility on the other display, an ordinary maximized window and manual tray hiding. Mouse movement exercised each hand's tooltip, including a 0% weekly quota with its local reset date. Synthetic session records exercised approvals, concurrent requests, matching replies, cancellation and expiry. All twelve mascot/state combinations were rendered.

The activity-reaction build passed **106 checks** on the dual-monitor workstation. Synthetic session files exercised new input, tool results, overlapping sessions, completion, cancellation and expiry. An end-to-end fixture created a new Codex session file while the mascot was idle and observed **Receiving → Processing → Idle** in the window. Rendering checks covered all nine mascot/state combinations. The animated examples in the user guides use these synthetic fixtures.

The build with three distinct play sequences passed **79 checks** on the dual-monitor workstation. On each display the test checked the same window throughout the movement, disappearance, reappearance and return to the exact starting point. For Byte it also checked vertical alignment and claw marks. The piloted saucer, brighter HAL lens and sliding cat were rendered and inspected. Tests also checked the three icons, saved selection and the original DUO robot as the default. Installation and reinstallation ran in Windows PowerShell, with the Start menu shortcut target verified.

On the interactive desktop a second launch exited successfully. During 55 seconds of sampling, at most one mascot window was visible and its handle stayed the same. Earlier GUI preview tests displayed additional WinForms windows alongside the live app, a possible explanation for earlier sightings. Previews now run on a separate Windows desktop without switching the user's visible desktop.

The GUI suite passed **54 checks**. It verifies each hand independently, including 0% in the five-hour window, fallback to the weekly quota and expiry of stale readings. The mascot returns to its starting coordinates after a portal run. Tests open **About** in all four languages, verify the author credit **Iago (bIGboSs) Schlup** and exercise the menu with the mascot hidden in the tray. The red lens, icon and hand percentages were inspected with synthetic data. A separate executable test confirmed single-instance behavior, zero child processes during 11 seconds of polling and normal shutdown.

## Earlier runs on the same workstation

| Check | Observation |
| --- | --- |
| Local build | The .NET Framework C# compiler produced the executable with warnings treated as errors. The PE header identified the GUI subsystem. |
| Live Codex | The collector found a token count and a valid weekly quota. The five-hour quota was unavailable. One initial pass read 1,100,142 bytes of JSONL and the immediately following pass read zero. |
| Live Claude | The projects directory existed. Its files were outside the current activity window and no current quota snapshot was available. |
| Historical Claude | An independent Node.js reader summed eligible local messages. With the test clock set one millisecond after the latest eligible message, its five-hour total matched the C# collector. Only the timestamp and numeric total were passed through a pipe. |
| Desktop process | The GUI window opened, the second invocation exited and a Windows Job Object reported exactly one total and one active process for 11 seconds. This count includes short-lived children. The window closed normally on a Windows close message. |
| GUI with synthetic data | Rendering exercised independent provider readings. Menu actions changed the HUD, animation and always-on-top settings, saved test preferences, hid the window and restored it. |

The initial GUI suite passed 24 checks, including partial lines across reads, malformed or oversized records, Claude cache-token components and deduplication, independent Codex limit buckets, zero and expired quotas, cursor caching and truncation, file removal and preference recovery.

A second run also passed 24 checks and the independent Claude comparison. Codex read 7,272,633 bytes initially and zero on the next pass. The live process used 0.203 CPU seconds over 15.03 seconds and had a 55.3 MiB working set at the end.

The compact-mode build passed 31 checks including click versus drag, saved position, collapsing the panel, movement, return and disabling play. The same 11-second process check and historical Claude comparison passed. Codex read 10,701,414 bytes initially and zero on the next pass. The process used 0.172 CPU seconds in 15.06 seconds and had a 49.5 MiB working set at the end. These are individual workstation samples.

## Coverage and privacy

Both Claude quota windows and the Codex five-hour quota were exercised with synthetic data. The historical comparison validates the local token calculation. It does not measure a subscription allowance. No authenticated provider calls or paid usage were needed for these checks.

No long-duration, battery, WSL or mixed-DPI monitor test was performed. Hide and restore were exercised via the menu shared with the tray. Explorer controls where the tray icon appears. Real usage logs, credentials, user configuration and copies of upstream repositories are outside the published tree. Build output is ignored by Git. The local portable executable is unsigned. [DUO rights](../LICENSE.md#english)
