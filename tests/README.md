# Automated and manual checks

Build `dist\DiskPulse.exe` with the root `Build.cmd`, then create a new empty local directory dedicated to testing and run:

```powershell
New-Item -ItemType Directory -Path ".\qa"
.\dist\DiskPulse.exe --self-test ".\qa"
```

The executable creates a unique subdirectory containing synthetic files, isolated test settings and sample PNGs. It does not read any private watched folders. It uses the local Windows fixed-drive capacity API for a few capacity/selection checks. Public release previews use only illustrative synthetic samples. The process exit code and generated results.txt report success or failure.

Tests cover folder metadata and reparse-point safety, capacity history, settings, 1–4 drive layouts, taskbar gap calculation, the anchored flyout, dropdown selection and custom rounded scrolling, settings-label wrapping and click-away containment/intent logic. The QA report also separates physical Windows tests from synthetic and unverified cases.

Do not commit the `qa` folder or any live/portable/local data folder.