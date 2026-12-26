# v0.5.5 QA notes

## Exact production rebuild

- Native Windows 11 x64, PE machine AMD64 / PE32+. Embedded application icon and version metadata. Manifest requests `asInvoker` and Per-Monitor DPI awareness. Authenticode status: unsigned.
- All 69 automated native self-tests passed on the packaged production source/binary. The synthetic test directory was separate from user settings and watched folders.
- Two additional synthetic NTFS checks passed: a junction pointing outside the watch folder was not followed; selecting the junction itself did not produce a complete reading.
- Clean production portable smoke: copied the exact executable into a brand-new QA directory, started `--portable`, confirmed app-local state creation, no watched folders, automatic folder scanning disabled, privacy-preserving folder alerts enabled, and the stable production instance mutex. A native child was visible inside the actual Windows taskbar. `--quit` cleanly exited that production instance.
- Windows fixed-drive capacity is read from the OS. All website/README screenshot values are illustrative synthetic data, not live capacity from a personal device.

## Verified live interaction in the preceding v0.5.5 trial

The same UI and monitoring implementation was exercised on Windows 11 with two real local fixed drives before production packaging. The native child, anchored flyout, actual dropdown selection, Esc, inside click, widget close/reopen, and outside-click dismissal (a verified blank Explorer taskbar gap and a temporary nonactivating neutral test pad) worked. Committed private trial settings were not copied into the production/public artifact.

The production rebuild changes the entry point, icon, Windows manifest, and version/company packaging metadata; it removes private trial diagnostics and retains the verified UI logic.

The notification toggle's full wrapped label and independently positioned Choose drives button were verified in the physical app; a narrower 360px flyout with 125%-equivalent text was tested synthetically. The settings scroll area remains accessible when its content exceeds the viewport.

## Site QA

- Exact browser viewports: 1440px desktop and 390px mobile; no horizontal overflow across the staged pages.
- All local images decoded successfully. All four interactive layout-preview buttons updated the selected state, image and description.
- No analytics or third-party scripts; only static site assets and an optional link to GitHub releases.

## Limitations

One physical Windows 11 taskbar configuration was tested. Additional hardware/Windows/DPI/auto-hide/multi-monitor layouts, third/fourth physical drives, real notification-balloon behavior, formal screen-reader interoperability, light/high-contrast theme appearance, and physical widget drag need further device testing. Folder scans are optional and read-only. The app is unsigned and is not an installer or a Windows service.

## Audit scope

The public source and page text contain no personal filesystem paths, credentials or private trial diagnostics. A source review also found no network client, spawned renderer/service, registry writes, or monitored-file deletion API. Local pointer-state checking is limited to currently visible flyout dismissal and does not record input.
