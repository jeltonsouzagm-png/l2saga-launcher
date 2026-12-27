# Privacy policy

This policy covers the launcher and its installer. It does not describe the game client, game account system or anti-cheat software. Check the applicable operator's terms before using those services.

## Update requests

With a configured game directory, opening the application can automatically check for and download updates. Disable that behavior using the installer checkbox or by setting `AutoCheck=false` in the `[Update]` section of `launcher.ini` before starting it. The installer records its preference in `install-options.ini`. An explicit opt-out in either file disables startup checks.

Actions such as selecting a game folder, downloading, verifying, repairing or launching the game can trigger HTTPS requests. The default origin is [downloads.l2saga.club](https://downloads.l2saga.club/manifest.json), served via Cloudflare. The network service receives the connection IP address, request time, requested object or manifest path and launcher version in the User-Agent. Such requests can reveal which game content is being fetched. Server logs and retention are controlled by the service operator and its providers. See [Cloudflare privacy information](https://www.cloudflare.com/privacypolicy/).

The launcher does not intentionally upload local logs, file contents or player settings. The website and community links open external pages at the user's request. See [L2 Saga Club](https://l2saga.club/home) and [Discord privacy information](https://discord.com/privacy). Changing the local configuration may direct traffic to other providers.

## Local information

The launcher examines drives, free space, installation locations, file metadata, checksums and running game processes to select a safe destination, check for changes and avoid modifying files in use. Windows setup registers the uninstaller and Start menu entry and can add a desktop shortcut.

Preferences, language, client paths, per-client profiles, caches and diagnostics are stored under `%LOCALAPPDATA%\L2SagaClub`. Examples are `settings.json`, `launcher.log`, `launcher-diagnostic.log` and its rotated copy. Diagnostics can include local paths, Windows account names in paths, filenames, version, process IDs and exceptions. Review and redact private details before sharing. Paths encoded for the uninstaller are reversible.

Uninstalling can leave profile files and temporary `%TEMP%\L2SagaClub-Uninstall-*` helper directories. After all related processes close, you can remove these items if you no longer use any launcher copy on this account. Removing the shared profile resets saved settings across copies. Back up personal files before confirming deletion of the game directory.

For privacy questions, contact the project maintainer privately through the [project website](https://l2saga.club/home). Never post credentials or unredacted logs in a public issue.
