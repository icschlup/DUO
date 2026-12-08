# Architecture and references

[Português (Brasil)](ARQUITETURA.md) · **English** · [User guide](../README.en.md)

## Reference implementations

**Codex Pet Desktop** separates an Electron main process, a preload contract and a React renderer. The main process owns the translucent window, tray, preferences and lifecycle. Its session monitor checks today and yesterday, tracks up to ten recently modified files and starts within the last 512 KiB of each. It retains a cursor and up to 64 KiB of partial-line data. Its default polling interval is one second. This bounds startup work but can miss an older event or an excluded file. Another provider talks to an app server over standard input/output to request account limits and daily usage. DUO uses the local-log approach. [Session monitor](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/main/codex-session-monitor.ts) · [RPC provider](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/core/codex/usage-provider.ts) · [App-server process](https://github.com/zxy19960316/codex-pet-desktop/blob/c2f5a072a9c7341bb6290229cfb35ca7bd34cfd2/src/core/codex/app-server-process.ts)

**Claude Code Usage Monitor** separates Python discovery, normalization, analysis, orchestration and terminal output. It filters JSONL events by time, deduplicates by message and request IDs when available and distinguishes input, output, cache creation and cache reads. Its analytical layer calculates session blocks, pace and estimates. Worker threads and caching reduce repeated queries, though a full analysis can revisit old data. [Reader](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/data/reader.py) · [Orchestrator](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/monitoring/orchestrator.py) · [Analysis](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/data/analysis.py)

The monitor distinguishes estimated limits, status line captures and an optional experimental OAuth query. DUO uses only an existing status line capture for Claude percentages. On Windows the upstream WSL detector can invoke `wsl --list --quiet`; the cause of console flashes on the earlier installation was never measured. The interval and size comparisons above describe source code. No comparative CPU or memory benchmark was performed. [Status line capture](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/output/official.py) · [Optional API query](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/output/api_usage.py) · [WSL discovery](https://github.com/Maciek-roboblog/Claude-Code-Usage-Monitor/blob/c59a83bf943f329f0e61f1a29c760353ee1860a5/src/claude_monitor/utils/wsl.py)

## How DUO works

1. **Startup.** The PE executable uses the Windows GUI subsystem. A named mutex identifies the user in the local Windows session. A second launch signals the first window to reappear and exits.
2. **Polling.** Independent background readers handle Claude and Codex. A one-shot timer schedules the next cycle after both return. Recent activity polls every two seconds. The idle interval doubles to a maximum of 60 seconds. Hidden windows use a minimum of 15 seconds when caught up. Pending reads resume after 400 ms. Hidden windows stop animating.
3. **Discovery.** Each reader periodically scans its own directory tree and skips reparse points. Windows file notifications can trigger an earlier scan when a session file appears, moves or disappears. With the mascot visible and animated, file changes can also wake the collector between regular polls. Codex monitors files modified in the last 24 hours, even in older session folders, starting within the last 2 MiB. Claude selects files modified in the last six hours and reads them from the beginning for its rolling five-hour count.
4. **Incremental reads.** Each cursor tracks byte offset, file timestamps and a partial UTF-8 line. Each cycle allows up to 1 MiB per file and 8 MiB per provider, rotating the starting file if the budget runs out. A byte filter runs before JSON parsing. Lines over 2 MiB are skipped through the next newline. Truncation, a new creation time or a same-size rewrite with a changed modification time resets the cursor. The status line capture is cached by size and modification time.
5. **Aggregation.** Claude entries are deduplicated across files by message ID and expired even when files stop changing. Codex selects the latest token count and quota snapshot by their respective event timestamps. It accepts an absent limit ID or the `codex` bucket and maps explicit windows of 300 and 10,080 minutes. Other product buckets do not overwrite these quotas. Percentages outside 0–100 and stale or reset windows are discarded.
6. **Presentation.** WinForms draws the original pixel grid at integer scales. The tray icon derives from the same grid. Each hand displays a fresh five-hour quota when available, otherwise a fresh seven-day quota. The right lens pulses with Codex activity. During play, DUO emerges within the current monitor's working area and runs back to its starting coordinates. The shared menu handles settings, language, manual play and **About**. Preferences are written with an atomic file replacement.

## Operational limits

For the session list, each reader groups records by verified conversation ID and uses the latest signal when transcripts are duplicated. When the ID is unavailable, the file distinguishes the row locally. Navigation still requires a verifiable identity. The panel uses the same incremental reads as the activity reactions.

Each session file tracks successful completion and pending-decision deadlines. Clicking a bubble builds links only from UUIDs. For Claude Desktop, its local index must map a transcript ID to one active native record. Renewal requires two readings for the same window duration and a capture after the previous deadline. Snooze stores a UTC deadline in preferences; presentation mode still governs visibility when it expires.

For installation, the public script resolves `main`, downloads that exact revision and embeds its identifier in the compiled executable. The background update check reads the public GitHub reference. Only a confirmed update starts a helper. It prepares the replacement before signalling the running instance to exit.

DUO correlates explicit decision requests and their results by identifier within each session file. Waiting takes priority over receiving or processing. Each hand reuses the selected quota reading for its reset tooltip and hit area. Presentation detection examines visible windows in stacking order on the mascot's monitor, excludes the desktop shell and DUO's own windows, and tracks automatic hiding separately from manual tray use.

The activity tracker keeps timestamps per session file. That lets one session finish while another continues. The panel gives a recent incoming request priority over processing, and processing priority over idle. Automatic play yields to activity, while manually selected play can run to completion. Token and quota tracking keep their own freshness rules.

- Missing permissions, disabled logs, archived sessions, profiles outside the configured roots and events outside the initial tail can leave values empty. New files wait for discovery and polling.
- Claude totals describe usage recorded in that profile, including compatible routed models. Records without valid IDs or timestamps and oversized lines are skipped. Large histories can take several cycles to index. Memory use grows with recent messages and files.
- A larger replacement file that preserves its creation time can look like an append. Restarting DUO rebuilds the cache. Files copied with an artificially old modification time may fall outside discovery.
- The latest Codex event can belong to any tracked local session. DUO reports observed usage. Account balances, billing estimates, approval detection, agent control and cross-machine synchronization are outside its scope.
- DUO's process design addresses consoles opened by its own collector. Independently installed tasks and monitors have their own lifecycle.

| File | Responsibility |
| --- | --- |
| `src/Program.cs` | GUI entry point, single instance and window restoration |
| `src/Telemetry.cs` | Discovery, incremental reads, normalization and freshness |
| `src/Desktop.cs` | HUD, tray, preferences, scheduling, interaction and About dialog |
| `src/Alien.cs` and `src/Mascots.cs` | Pixel grids for DUO, the HAL 9000 camera and Byte, palettes and animation states |
| `src/UiText.cs` | Interface strings for all four languages |
| `src/Reactions.cs` | Pixel animation frames for receiving, processing and idle states |
| `tests/` | Synthetic fixtures, historical comparison and Windows tests |
