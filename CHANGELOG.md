# Changelog

## v0.5.5 — first public release

Released under the MIT License.

- Native Windows 11 taskbar storage meter for one to four fixed drives; safe notification-area fallback when there is no verified free taskbar gap.
- Compact anchored flyout with all-drive cards, history charts, and optional bounded watched-folder scans.
- Rounded controls, custom scrolling, appearance live preview, dynamically wrapped preferences and reliable outside-click handling. Physical dropdown selection, taskbar toggle and Esc were checked on the target Windows 11 system.
- Production packaging rebuild retains the verified v0.5.5 interface and monitoring logic; adds an independent icon, x64 manifest, standard local/portable state, stable instance guard and clean quit command. Removes private trial diagnostics and temporary trial commands.
- 69 automated native checks and 2 synthetic NTFS junction checks; exact production rebuild and isolated portable launch/quit checked. Other taskbar configurations, physical multiple-drive beyond the tested pair, notification behavior, high-contrast/light themes, and formal accessibility integration need further testing.

The app is unsigned. No installer, automatic startup, account, network service or cleanup action is included.
