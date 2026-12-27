# L2 Saga Club Launcher

A multilingual Windows launcher that installs, updates, verifies and opens a separate L2 Saga Club game client. The application uses WPF and .NET Framework. The portable package and the installer are built from the same source.

**Review candidate 1.6.1 is unsigned.** There is no current SignPath sponsorship or certificate. See the [Code signing policy](docs/SIGNING.md) and [Privacy policy](docs/PRIVACY.md).

## Using the launcher

- Use a supported Windows system with .NET Framework 4.6.1 or later. Use the latest supported framework available through Windows Update. The installer checks the runtime before continuing.
- For a new installation, run `L2SagaClub-Setup.exe`, choose a language and review the automatic update and desktop shortcut options. The machine-wide installer requires elevation. Install the launcher outside the game folder.
- For portable use, extract the entire portable ZIP before launching `SagaLauncher.exe`. It runs in the normal user context. To reuse a client, put the launcher files next to `system` or in a child folder named `Launcher`. Recognition checks for `system/l2.exe`, `SysTextures` and at least one of `Textures` or `Maps`. Linked folders can prevent recognition.
- For an empty installation, select **Download**. The launcher checks the requested size and tries local drives C and D. If necessary, it asks you to select a drive. You can also select an existing writable game directory in Settings.
- With a recognized client, the default startup behavior checks the update index and downloads changes. Close the game before modifying its files. Use **Verify files** to check for changes and the repair option for a full check. Use **Play** to start the configured game. Use **Open folder** to check the selected location.
- To disable automatic checks, clear the setup option or set `AutoCheck=false` under `[Update]` in `launcher.ini`. Manual update, folder selection and play actions may still contact the update server.
- Back up screenshots and preferences before uninstalling. The combined uninstaller permanently removes **everything in the confirmed game directory**. Close the game, use Settings or the installed Windows uninstaller, then verify the exact path before confirming. To remove only a standalone portable copy, close it and remove only its extracted files. See [local data](docs/PRIVACY.md).

## Trust boundary

The client, game protection, live content server and publisher infrastructure are separate from this codebase. No client or anti-cheat binary is included in the repository or submitted for signing. This project includes public URLs for the production feed. Running a normal launcher can download external software or change the selected game directory. Use a separate test profile and client for evaluation.

Review `src/Saga.Launcher/launcher.ini` before distribution. The launcher uses HTTPS, checks relative paths and downloaded file hashes, and restricts update destinations. SHA-256 checks against the feed depend on trusting that feed. The manifest has no independent digital signature. Protect the server, configuration and write access to game folders. A signature on the launcher does not authenticate external game files.

## Build on Windows

Use a clean checkout on 64-bit Windows with Windows PowerShell 5.1, .NET Framework 4.8 build tools, the exact .NET SDK in [global.json](global.json), and Inno Setup 6.7.1 or newer in the 6.7 series. Install the English, Brazilian Portuguese, Spanish and Russian language files. Set `INNO_ISCC` to the full path to `ISCC.exe` for a nonstandard installation. NuGet restores locked dependencies from nuget.org.

```powershell
.\build.ps1
.\tests\Run.ps1
```

Use `.\build.ps1 -SkipInstaller` for a portable-only build. Unsigned local packages go to `dist/unsigned`. The tests run a WPF preview against temporary local fixtures and a simulated HTTP handler. They do not run the game or exercise a live signing service. Use the separate [review and signing workflow](docs/SIGNING.md) for approved releases.

## Source and license

[MIT](LICENSE) applies to the project source, including its artwork generator in `ci/Artwork.cs`. We generate the icon and scenes during the build. WPF can use installed TL fonts or Windows fallback fonts. Font files and the original game artwork are excluded. No rights to third-party game software, titles or trademarks are granted. Newtonsoft.Json is included under its own [MIT notice](src/Saga.Launcher/THIRD-PARTY-NOTICES.txt).

Review changes to code, project files, dependencies, workflows, artwork and endpoints together. Never contribute keys, user data, logs, runtime downloads or private infrastructure. Report suspected security issues privately to the repository owner before disclosing details.
