# zhasni

**Sleep, hibernate or shut down your Windows PC on a timer.** *Zhasni* is Slovak for "turn off the light".

[Slovenská verzia](README.sk.md) · [Download](https://github.com/biscuit-pixel/zhasni/releases/latest)

![zhasni: setting a timer and counting down](https://raw.githubusercontent.com/biscuit-pixel/zhasni/main/docs/en.png)

*Screenshots taken in dry-run mode.*

## Install

1. Download the zip from the [latest release](https://github.com/biscuit-pixel/zhasni/releases/latest) and extract it.
2. Run `zhasni.exe`. There is no installer, and it doesn't need admin rights.

It needs 64-bit Windows 10 or 11 with .NET Framework 4.8, which current versions of Windows include.

The app isn't code-signed, so Windows SmartScreen may warn you the first time. If you'd rather not run a downloaded file, [build it yourself](#build); it takes one command.

## Use

1. **Pick what happens:** sleep, hibernate or shut down. Options your PC doesn't support are greyed out.
2. **Pick when:**
   - **in a while:** drag the dial from 1 minute to 10 hours, scroll to adjust by a minute, or use a preset.
   - **at exactly:** type a 24-hour time such as `23:30`, `2330` or `7`. If that time has already passed today, it means tomorrow.
3. **Press Enter to start.** During a countdown you can add 10 minutes, or press Esc to cancel.

Closing the window during a countdown hides it in the tray, and the timer keeps running. Quitting from the tray menu cancels the timer.

Switch between Slovak and English in the title bar. At first, the app uses Slovak if Windows is in Slovak or Czech, and English otherwise. After that, it remembers your choice.

## Good to know

- **One-minute warning.** The window comes to the front with a sound, but doesn't take keyboard focus.
- **No surprise after waking.** If the PC was asleep when the timer ended, it stays on. If you wake it during the last minute, you get a full minute to cancel.
- **It keeps the PC awake until the timer ends.** Windows won't go to sleep from inactivity during a countdown, but the screen can still turn off. The app doesn't check whether a render or download has finished.
- **Unsaved work can stop a shutdown.** "Close unsaved work too" forces apps to close, and **you lose anything unsaved**. This option is never remembered.
- **No network access.** The only file it saves is `%LOCALAPPDATA%\zhasni\nastavenia.txt`, with your last action, duration and language.

## Command-line options

| Option | What it does |
| --- | --- |
| `--dry-run` | Runs normally, but doesn't sleep, hibernate or shut down the PC when the timer ends. Doesn't save settings. |
| `--lang en` or `--lang sk` | Sets the language when the app starts, instead of the saved one. |

## Build

It uses the C# compiler that comes with Windows, so you don't need an SDK or any packages:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This builds `zhasni.exe` and runs the tests. The tests never sleep, hibernate or shut down the PC. Add `-Package` to create the release zip in `dist`. Quit zhasni before building, because Windows can't replace a running app.

| File | Contents |
| --- | --- |
| `src/Engine.cs` | Countdown, time parsing and dial scale, with no UI |
| `src/Power.cs` | Windows power functions |
| `src/Controls.cs` | Controls in the møušn style |
| `src/App.cs` | Window, tray icon and settings |
| `src/Lang.cs` | Language selection |

## License

The code is under the [MIT License](LICENSE). **The møušn name and logo, including the files in `assets`, aren't covered by it. All rights to them are reserved.** Replace them if you publish your own version.

The app includes Bitcount Prop Single, Bricolage Grotesque and Martian Mono, under the SIL Open Font License 1.1. The license texts are in `fonts` in this repository, and in `licenses` in the release zip.
