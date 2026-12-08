# DUO

[Português (Brasil)](README.md) · **English**

DUO is a Windows desktop pet by **Iago (bIGboSs) Schlup**. Its orange half tracks Claude Code and its green half tracks Codex. Each hand shows the percentage of quota its provider has used, when available. Click the alien to see token counts and the five-hour and seven-day limits. Its right eye is a HAL 9000-inspired red lens with an amber core.

![DUO in compact mode](docs/duo-compacto.png) ![English usage panel](docs/duo-demo-en.png)

*Both screenshots use sample data.*

## Run DUO on Windows

### One-command installation

In **PowerShell** on Windows with .NET Framework 4.8 and its C# compiler, run:

```powershell
& ([scriptblock]::Create((Invoke-RestMethod 'https://raw.githubusercontent.com/icschlup/DUO/main/install.ps1')))
```

This downloads and runs the installer from the official repository. It builds DUO, installs it in `%LOCALAPPDATA%\Programs\DUO`, adds **DUO** to the Start menu and starts the mascot. It installs for the current user without administrator rights. To update, select **Quit DUO** and repeat the command. To uninstall, quit DUO and remove the installation directory and its Start menu shortcut. From a local source checkout, run `.\install.ps1` to install that copy. [Read the installer](install.ps1)

### Portable and source copies

- **From the source repository**, download or clone the code, run `build.cmd` on Windows with .NET Framework 4.8 and its C# compiler, then open `bin\DUO.exe`.
- **From a portable package**, extract the ZIP and double-click `DUO.exe`. The application uses the installed .NET Framework 4.8 and runs under your Windows account. It starts when you open it. Opening it again brings the existing mascot back.

## Use the mascot

Right-click the mascot or its tray icon and open **Mascot**. The sprite and tray icon change immediately and DUO saves your choice. All three show the same metrics and have their own animations.

| Mascot | Play sequence |
| --- | --- |
| **DUO** (default) | The original robot disappears, reappears piloting a saucer elsewhere on the monitor and flies back to its starting point. |
| **HAL 9000** | The lens gives a bright red pulse. The camera disappears, reappears elsewhere and glides back to its starting point. |
| **Byte** | The robot cat enters a portal and reappears directly above its starting point. It clings to the screen and slips back down in short bursts, leaving temporary claw marks. The jump height depends on the room available above the cat. |

![HAL 9000 with sample data](docs/hal.png) ![Byte the robot cat with sample data](docs/byte.png)

### Local session reactions

Enable **Options → Animate mascot** to see what happens when Claude Code or Codex receives a request. The panel summarizes activity across both services. Hover over the mascot to see each provider separately.

| Mascot | Idle | Receiving | Processing | Waiting for you |
| --- | --- | --- | --- | --- |
| **DUO** | A light scans the visor. | An envelope arrives at the antenna. | A two-row keyboard unfolds and the robot types with alternating hands. | Raises a hand beside a question bubble. |
| **HAL 9000** | A glint moves across the lens. | The iris opens. | A pulse travels along connections between three layers of nodes. | The lens turns amber. |
| **Byte** | Curls its tail and blinks slowly. | One ear perks up. | Its paws tap a lilac keyboard and individual keys light up. | Raises a paw and shows its pink pad. |

![The four activity states for DUO, HAL 9000 and Byte](docs/reactions.gif)

**Receiving** lasts up to four seconds from the recorded event. Claude Code triggers it when a user message is submitted. Codex can trigger it on a message or the start of a turn, including an automatic turn. DUO reacts to local records. It does not monitor typing before submission.

**Processing** indicates ongoing work. A tool result can keep a session active. When one session finishes or is cancelled, other sessions keep their own states. If the final event is missing, activity expires after ten minutes without a new signal. Automatic play waits until sessions are idle. To keep activity reactions only, leave **Animate mascot** on and turn off **Play hide-and-seek**.

### Controls

#### Ongoing sessions

Click the mascot to expand the panel. Each active Codex or Claude Code conversation has its own row with the provider, the end of the session ID, the activity state and the time since its last signal. The project folder name appears when the client records it. **Waiting for you** conversations come first. Within each group the newest activity appears first.

Click a row or select it with the keyboard and press **Enter** to open that conversation. DUO uses the same verified session target as the decision bubble. Up to three rows are visible at once. Scroll for more. Sessions leave the list when they finish, are cancelled or expire. **Pause monitoring** freezes the list and disables opening rows until monitoring resumes.

![Two Codex conversations and one Claude Code conversation with sample data](docs/sessions.png)

**Open a pending decision.** Hover over the question bubble for the provider and minutes spent waiting. Click it or select **Open pending session**. When more than one conversation needs attention, choose by provider and short ID. DUO first looks for a single terminal window whose title contains the complete session UUID. Codex Desktop uses its local thread link. For Claude Desktop, DUO matches the Claude Code transcript ID to the native desktop session. If the client is unavailable or the mapping is missing or ambiguous (for example, a terminal-only session), DUO identifies the original session for you. Answer in the client.

**Task completed.** For four seconds, DUO salutes, HAL closes its iris and Byte stretches. A successful recorded turn completion triggers the animation. Aborts and errors do not. A pending decision takes priority.

**Quota renewed.** The provider's hand sparkles for six seconds when a fresh reading after the previous reset confirms a later five-hour or seven-day window. The clock reaching the reset time alone does not trigger it.

**Snooze.** From the mascot or tray menu, select **Snooze → 15, 30 or 60 min**. DUO saves the deadline and monitoring continues unless paused separately. **Wake now** ends the snooze early. If the deadline falls during a full-screen presentation on the mascot's monitor, DUO returns when full screen ends.

![DUO saluting, HAL closing its iris and Byte stretching](docs/completion.gif)

**Updates.** The installed app checks the public GitHub revision of `icschlup/DUO` about 30 seconds after startup, then every six hours. A failed check is retried after one hour. Any change to `main`, including a documentation update, makes **Update now…** available. DUO avoids repeating the same revision's tray notification. Use **Check for updates** for a manual check or turn off **Automatically check for updates**. After confirmation, the installer downloads and builds the selected revision before closing the mascot, updates the per-user installation and reopens it with your preferences. A portable build with no recorded revision offers installation of the official build on a manual check.

**Waiting for you** takes priority while an explicit decision is pending. Claude Code records questions and plan approvals through `AskUserQuestion` and `ExitPlanMode`. DUO also recognizes structured Codex approval, permission and input requests when the client writes them to its session logs. A matching result, turn completion or a ten-minute timeout clears the request. Answer in the original client. Some clients show confirmations only in their own UI, outside the files DUO reads.

**Quota reset time.** Hover over a hand or its percentage. The tooltip shows the provider, percentage used, **five-hour** or **seven-day** window and reset date and time in your local time zone. It uses the same reading as the hand, including 0%. When only a weekly reading is available, the tooltip shows the weekly reset.

**Presentation mode per monitor** is enabled by default. When an app fills the mascot's monitor, DUO hides in the tray and restores its previous position when full screen ends. A presentation on the other display leaves DUO visible. A normal maximized window also leaves it visible. Choosing **Hide in tray** keeps the mascot hidden until you select **Show mascot**. Right-click the tray icon to turn presentation mode off.

| Action | How it works |
| --- | --- |
| View usage | Hover over the alien for a summary. Click it once to open the panel. Hover over a provider's row for reading and reset times. Click **−** to collapse the panel. |
| Move or hide DUO | Drag the mascot or panel and release it to save its position. Right-click the mascot or tray icon for **Hide in tray** and **Always on top**. Double-click the tray icon to bring it back. |
| Play | After about 45 seconds without interaction in compact mode, the selected mascot performs its play sequence on the current monitor. Moving the pointer onto the mascot interrupts automatic play. **Play now** starts immediately, even with the pointer over the mascot. Click or drag to interrupt it. |
| Keep DUO in place | Turn off **Play hide-and-seek** and leave **Animate mascot** on to keep blinking. Manual play requires animation and hide-and-seek to be enabled and monitoring to be active. |
| Change language | The default is Brazilian Portuguese. Open **Opções → Idioma → English** to switch. Brazilian Portuguese, English, Simplified Chinese and Russian are available. DUO remembers your choice. |
| Find settings and credits | Click **Options** or right-click the mascot or tray icon. **About** shows the author and explains where each provider's data comes from. With the mascot focused, **F10** opens the menu. **Esc** collapses the panel or hides the compact mascot in the tray. |

To remove the portable app, select **Quit DUO** and delete the extracted files. Position, language and display preferences are stored in `%LOCALAPPDATA%\DuoAlien\preferences.json`.

## How DUO gets your usage

Sign in to Codex with your ChatGPT account, or sign in to Claude Code, and use a session in the same Windows profile as DUO. The mascot discovers the local session records automatically. Browser-only conversations fall outside its coverage.

| Source | What DUO displays | Where it reads |
| --- | --- | --- |
| Claude Code projects | A rolling five-hour sum of input, output, cache-read and cache-creation tokens. Repeated message IDs are counted once using the latest update. | `%CLAUDE_CONFIG_DIR%\projects\**\*.jsonl`, defaulting to `%USERPROFILE%\.claude\projects`. |
| Claude Code quotas | Five-hour and seven-day percentages when the status line records them. To enable this optional integration, install Claude Code Usage Monitor and configure the Claude Code status line to run `claude-monitor --statusline`. Token counts work independently. | `%USERPROFILE%\.claude-monitor\statusline\latest.json`. [Monitor instructions](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor#basic-usage) |
| Codex sessions | The latest `last_token_usage.total_tokens` value. Quota percentages come from the `rate_limits` included in local `token_count` events. | `%CODEX_HOME%\sessions\**\*.jsonl`, defaulting to `%USERPROFILE%\.codex\sessions`. |

The orange hand shows Claude usage and the green hand shows Codex usage. Each prefers the five-hour quota and falls back to the weekly quota. **0%** is a valid reading. When neither window is valid, the hand is empty and the corresponding panel cells show **—**. A quota expires at its reset time or when the capture is more than ten minutes old.

An antenna turns gray when its source has no measurements or monitoring is paused. A bright point signals token activity in the last 90 seconds. The eyes react independently. A fresh quota at or above 85% triggers an exclamation mark. Pausing monitoring freezes the panel and closes the eyes.

If data is missing, check the client's session directory and read permissions. Allow the next discovery cycle to complete. For missing Claude percentages, check that the status line capture exists and is recent. For Codex, the client may emit only one quota window. Restart DUO after changing directory environment variables. DUO monitors the configured local profile. WSL distributions, remote installations and other Windows users require separate consideration.

## Build and test

From a Command Prompt in the repository root, run these commands. The scripts use the .NET Framework compiler and Windows libraries.

```bat
build.cmd
tests\test.cmd
```

The build produces `bin\DUO.exe`. The test script rebuilds it and produces `bin\DuoChecks.exe`. Close any running copy from this build directory first.

| Check | Command |
| --- | --- |
| Local sources, with aggregate availability output | `tests\test.cmd --live` |
| GUI executable, single instance, child-process count over 11 seconds and shutdown | `tests\test.cmd --desktop` |
| Render the UI with sample data and exercise its menus | `tests\test.cmd --preview "%TEMP%\duo-demo.png"` |
| Compare historical Claude totals with an independent reader, after compiling the tests | `node tests\compare-claude.cjs` |

For the desktop test, quit DUO first. For previews, choose a writable destination where the generated screenshots may be replaced. [Validation results](docs/VALIDATION.md) · [Architecture and references](docs/ARCHITECTURE.md)

## Privacy and distribution

Anyone, including a business, can use, modify and share DUO free of charge. Internal business use is permitted. Commercialization or sale of DUO and modified versions is prohibited. [License terms](LICENSE.md#english)

The collector reads shared local JSONL files inside the GUI process and keeps usage and pending-session data in memory. Preferences include the mascot's position, snooze deadline and update notification state. Clicking a bubble passes a session identifier to the registered desktop client. The GitHub update check requests only the public repository revision. It does not send session IDs, prompts, quotas or credentials. Local usage monitoring requires no provider calls, authentication-file access or hook installation. The portable executable is unsigned. [DUO rights](LICENSE.md#english) · [Third-party notices](THIRD_PARTY_NOTICES.md#english)
