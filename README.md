# DiskPulse

**See free storage directly on your Windows 11 taskbar.** DiskPulse is a lightweight, local-first storage monitor for Windows 11 x64. It fits alongside other native taskbar tools and keeps your drive capacity and folder-growth history within one click.

[**Download DiskPulse.exe**](https://github.com/cmontianofiberhome-tech/DiskPulse/releases/latest/download/DiskPulse.exe) · [Portable ZIP](https://github.com/cmontianofiberhome-tech/DiskPulse/releases/latest/download/DiskPulse-win-x64.zip) · [Website](https://cmontianofiberhome-tech.github.io/DiskPulse/) · [Releases and checksums](https://github.com/cmontianofiberhome-tech/DiskPulse/releases)

<img src="docs/images/taskbar.png" alt="Illustrative DiskPulse taskbar layouts for one, two, three and four drives" width="900">

*All screenshots use illustrative storage data. DiskPulse is independent of Flexense and its DiskPulse product; this is specifically a Windows 11 taskbar free-space monitor.*

## Features

- **Native taskbar meter:** Choose one to four local fixed drives. One or two drives fit in one column; three or four use a compact two-column stack. If Explorer cannot provide a verified gap, the app uses the notification-area icon rather than covering other apps or floating above the desktop.
- **Compact flyout:** Click the widget to see every ready local fixed drive, not only the ones selected for the meter. View free and total capacity, percentage free, and comparative history. Escape or an outside click closes the flyout; you can reopen it from the taskbar.
- **Appearance controls:** Adjust the font, progress-bar length and thickness, row spacing, and optional background transparency with a preview before applying.
- **Local history and alerts:** Capacity refreshes every 10 seconds; recorded samples are taken at most every five minutes while running and kept up to 30 days. Configurable low-space and folder-growth notifications.
- **Optional watched folders:** Choose the folders you want to measure, scan manually or opt into timed rescans, and sort by size or growth. No whole-drive scanning or file deletion.

<p>
  <img src="docs/images/dashboard.png" alt="Illustrative overview showing four drive-capacity cards and history chart" width="390">
  <img src="docs/images/appearance.png" alt="Illustrative appearance editor with preview and four drive layout" width="360">
</p>

## Getting started

1. Download **DiskPulse.exe** from the official release above. It is portable: no installer, admin account or account sign-in is needed.
2. Run the executable. Look for the storage meter in your primary taskbar or the DiskPulse icon under **Show hidden icons** in the notification area.
3. Click it to open the flyout. Select **Taskbar drives…** to choose one to four drives, and **Appearance** to customize the display.
4. To stop, right-click the meter or tray icon and choose **Quit DiskPulse**. Closing the flyout alone keeps monitoring.

**Requirements:** Windows 11 x64 and the inbox .NET Framework desktop runtime (4.8 or newer). Other Windows configurations are not guaranteed. The current release is unsigned, so Windows may show a reputation or publisher warning. Verify the source and [release checksum](https://github.com/cmontianofiberhome-tech/DiskPulse/releases/latest/download/SHA256SUMS.txt) before running, and follow your own organization’s security policy.

### Portable data mode

Normal launch keeps preferences and local history under `%LOCALAPPDATA%\DiskPulse-StorageMonitor\state.xml`. To store state beside the executable instead, use:

```powershell
.\DiskPulse.exe --portable
```

This writes to a `DiskPulse-data` folder beside the executable. The normal and portable instances share one per-session instance guard. You can request the running app to exit cleanly with `DiskPulse.exe --quit`. To remove DiskPulse, quit it and manually remove only its executable/extracted files; optionally remove its own data folder if you no longer want stored preferences/history. Nothing registers at login.

## Privacy and measurement

DiskPulse performs its monitoring locally. It does not upload data, contact a web service, track other apps, or delete monitored files. It reads only Explorer's accessibility geometry/control classes to find room for its own child window; no injection or shell setting edits. While the flyout is visible, it briefly checks current mouse-button state and pointer position to detect outside clicks; no global keyboard monitoring, hooking, or click logging. The check stops when the flyout is hidden.

Drive free space uses Windows-reported available capacity. Optional watched-folder scans count logical file lengths—not necessarily allocated disk bytes—and skip junctions, symbolic links and reparse points. Hard-linked files may count more than once, and overlapping watched folders should not be added together. Partial/unavailable scans are identified; only complete scans update growth baselines. No whole-drive scanning by default. Folder paths and results remain on your PC.

## Build from source

Use the built-in Windows x64 .NET Framework compiler and inbox WinForms/UI Automation assemblies:

```powershell
.\Build.cmd
```

The output is `dist\DiskPulse.exe` with the embedded icon and Windows manifest. No package restore or paid dependency is required. The source, build command, and synthetic test harness are included; compiler-generated timestamps/identities may vary across builds. See [test instructions](tests/README.md) and [QA scope](tests/QA.md).

## Project notes

DiskPulse follows the visual and own-window taskbar approach of the same author's [NetBar](https://github.com/cmontianofiberhome-tech/NetBar) and [QuotaPulse](https://github.com/cmontianofiberhome-tech/QuotaPulse). The prior tools remain separate projects.

This is the first public test release, **v0.5.5**. [Release notes](CHANGELOG.md).

## Source availability

The source is public for inspection. No additional license grant is provided at this time. DiskPulse is free to download and use; other projects retain their own licensing terms.
