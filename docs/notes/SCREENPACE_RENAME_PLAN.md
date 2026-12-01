# ScreenPace Rename Plan

Verification: The Release build has zero warnings and all 160 tests pass. A copy of v1.8.0 data migrated byte-for-byte and loaded its saved per-monitor brightness. The Release executable showed the legacy-instance dialog while v1.8.0 was running. The per-user installer checks are recorded in section 4.

Screenshots from an isolated Phase 1 run: [window](../../artifacts/rename-verification/screenpace-window.png), [tray tooltip](../../artifacts/rename-verification/screenpace-tray-tooltip.png), and [tray menu](../../artifacts/rename-verification/screenpace-tray-menu.png).

Notes from Phase 1:
- Phase 2 handles legacy settings and startup registration in `Services/UpgradeMigration.cs`.
- Uncommitted work that existed before the rename (color system, layout and test changes, new poster and trailer) is preserved, and will be part of the Phase 5 commit.
- `Assets/screenpace.svg` is the editable artwork for the new application icon. The project embeds `Assets/screenpace.ico`. Use that export when building the ScreenPace installer in Phase 3.
- The old trailer capture script compiles against the old names; update it when the trailer is remade.

Release: **v2.0.0**. Publisher: **Azrinfreeman**.

## 1. Goal

Rename **HzSwitcher** to **ScreenPace** everywhere the user sees it, in the code, the installer and the GitHub repo, and give the repo a professional description.

The rename must not break anything for current users. When someone upgrades from v1.8.0:
- their settings and per-monitor brightness are kept
- "Start with Windows" keeps working
- they end up with one app, one set of shortcuts and one Add/Remove Programs entry

## 2. What carries the old name today

| Area | Where | What changes |
|---|---|---|
| Project and exe | `HzSwitcher.csproj` (`AssemblyName`, `RootNamespace`, `Product`, `Company`) | `ScreenPace.csproj`, which builds `ScreenPace.exe` |
| Namespaces | 60+ `.cs` files (`namespace HzSwitcher.*`, plus fully qualified `HzSwitcher.Native.*` calls in `TrayApp.cs` and the tests) | `ScreenPace.*` |
| Embedded sounds | `Services/AlwaysOnTopSoundService.cs:15-16` (`HzSwitcher.Assets.pin.wav`) | The resource names follow the root namespace |
| Tests | `tests/HzSwitcher.Tests/` (project, namespace, temp-folder prefixes) | `tests/ScreenPace.Tests/` |
| Single-instance names | `Program.cs:6,11` (`Local\HzSwitcher.SingleInstance`, `.ShowWindow`) | `Local\ScreenPace.*` |
| **Settings and log folder** | `Services/Log.cs:7` and the settings store: `%APPDATA%\HzSwitcher` | `%APPDATA%\ScreenPace`, **with migration** |
| **Startup entry** | `TrayApp.cs:13` (`RunName`), plus installer line 43 | Value `ScreenPace`, **with migration** |
| Text users see | Tray tooltip (`TrayApp.cs:665`), balloons (`:445`), "Open HzSwitcher" menu item (`:452`), window and dialog titles, diagnostics report, About text | "ScreenPace" |
| Installer | `artifacts/installer/HzSwitcher.iss` | `ScreenPace.iss`. Upgrade handling is in section 4 |
| Docs | `README.md`, `CHANGELOG.md`, `Assets/SOUNDS.md` | Rewritten for ScreenPace |
| Old design docs | `*_IMPLEMENTATION.md`, `IMPLEMENTATION_PLAN.md`, `FLICKER_REDUCTION.md` | **Left as they are**, as historical records. The README notes "formerly HzSwitcher" |
| Trailer and poster | `docs/HzSwitcher-Trailer-55s.mp4`, `docs/poster.png` | **Not changed now.** They will be remade with the new name later, as a separate task |
| GitHub repo | `Azrinfreeman/HzSwitcher` | `Azrinfreeman/ScreenPace`, with a new description and topics (section 5) |

## 3. Upgrade compatibility (in-app)

These run once, at startup, before settings load:

1. **Settings folder:**
   - If `%APPDATA%\ScreenPace` is missing and `%APPDATA%\HzSwitcher` exists, copy the old folder to the new one.
   - If the ScreenPace folder already exists with only logs or other files and has no `settings.json`, import the missing settings file and retain its existing files.
   - Leave the old folder untouched as a backup.
   - Log the migration.
   - If the copy fails, fall back to reading the old folder, so the user never loses settings.
2. **Startup entry:** if the `HzSwitcher` Run value exists, write a `ScreenPace` value pointing to the new exe and keep the original `--minimized` flag. An existing ScreenPace entry takes precedence. Remove the old value after the ScreenPace entry is in place.
3. **Old instance:** if v1.8.0 is running, ScreenPace asks the user to exit it and stops before loading settings. ScreenPace holds the legacy mutex for the rest of its session so v1.8.0 also detects an existing instance.

Tests cover each step: a fresh install, an upgrade with an old folder, a failed copy, and an existing Run value.

## 4. Installer (Inno Setup)

- **Keep the same `AppId` GUID.** Inno then treats this as an upgrade of the existing install, and Add/Remove Programs shows one entry, now named ScreenPace.
- `AppName` becomes ScreenPace and `AppPublisher` becomes Azrinfreeman. The output file is `ScreenPace-Setup-2.0.0.exe`.
- The `Company` field in the project file also becomes Azrinfreeman, so the exe's file properties match.
- The upgrade defaults to `...\Programs\ScreenPace` and a ScreenPace Start menu group. Later ScreenPace installs reuse the previous directory and group. Upgrades use the same per-user or all-users mode as the existing installation.
- After the new install is registered, Setup removes the registered legacy executable, Start menu and desktop shortcuts, and obsolete uninstaller files. It removes the old directory if it is empty.
- Setup writes the new Run value before deleting the legacy one. It preserves an existing startup command's windowed or minimized mode. Fresh installs offer an opt-in task.
- Windows Restart Manager closes running copies at the registered upgrade path and the new install path. Uninstall closes ScreenPace. A portable HzSwitcher running from another directory can be exited from its tray menu before launching ScreenPace.
- The app migrates settings at first launch. Setup and uninstall leave `%APPDATA%` intact.

Build the installer with Inno Setup 6.7.4 after publishing the self-contained Windows executable:

```powershell
dotnet publish ScreenPace.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o artifacts\2.0.0
ISCC.exe /DAppVersion=2.0.0 artifacts\installer\ScreenPace.iss
```

The v1.8.0 installer was upgraded in temporary install directories. The tests checked the shared uninstall entry, renamed shortcuts, removal of legacy files, both startup modes, and the legacy settings file hash. Additional checks covered a fresh install with startup off and on, uninstall cleanup, and Restart Manager closing a test process at the registered legacy path. The tests inspected the startup commands without signing out. All-users installation was not exercised.

## 5. GitHub repo

**Rename** `Azrinfreeman/HzSwitcher` to `Azrinfreeman/ScreenPace`:
- GitHub redirects old links, clones and release downloads automatically.
- The local `origin` remote gets the new URL.
- Old releases (v1.5.0 to v1.8.0) stay as they are. The new release notes say "ScreenPace (formerly HzSwitcher)".

**Description** (option A, extended for OLED; the facts are checked in section 5a):

> Smart refresh rate and brightness control for Windows. Smooth when you need it, battery-friendly when you don't, with optional idle dimming that helps reduce OLED burn-in risk.

Fallback if you prefer it shorter: option A as written before, "Smart refresh rate and brightness control for Windows. Smooth when you need it, battery-friendly when you don't."

### 5a. OLED wording: what is true and what is not

What ScreenPace actually does that matters for OLED (checked in the code):
- The auto power-saver can lower brightness to a level you choose when you are idle or watching video (`SaverBrightness` in `SettingsStore.cs`, applied in `TrayApp.cs:227`). It restores brightness when you come back.
- This is **off by default** (`SaverBrightness = -1`). You switch it on yourself.
- Brightness changes use DDC/CI, WMI, or software dimming. Some OLED monitors lock brightness in certain picture modes, so how well it works depends on the monitor.

What OLED manufacturers say:
- Lower brightness is a recommended burn-in safeguard. **BenQ** builds an "Idle Dimmer" into its OLED monitors that lowers brightness during inactivity for this reason. **Acer** and **Philips** also list lowering brightness in their burn-in guidance.
- They describe it as one measure among several, alongside pixel refresh, hiding static elements such as the taskbar, and screen savers. It reduces risk; it does not prevent burn-in.

Claims we **can** make:
- "Optional idle dimming that helps reduce OLED burn-in risk."
- "Dims your screen while you're away, as OLED makers recommend."

Claims we **must not** make:
- "Prevents burn-in" or "protects your OLED". Nothing removes the risk completely.
- "Lower refresh rates reduce burn-in." There is no manufacturer guidance saying so. The refresh-rate side is about power and battery life only.
- "OLED care" as a headline feature. ScreenPace has no pixel shift, taskbar hiding or screen-off feature.

The README gets a short "Using an OLED screen?" section:
- how to turn on idle dimming
- the same honest wording as above
- a note to keep the monitor's own care features on (pixel refresh, logo dimming)

Sources: [BenQ: protecting OLED against burn-in](https://www.benq.com/en-ph/support/downloads-faq/faq/product/application/monitor-faq-kn-00096.html), [Acer OLED burn-in statement](https://www.acer.com/us-en/support/warranty/oled-panel-burn-in-statement.html), [Samsung OLED monitor burn-in](https://www.samsung.com/us/support/troubleshoot/TSG10003240/), [Philips OLED care guide (PDF)](https://www.documents.philips.com/assets/20250603/90c03cc97dba48ed8432b2f1009ca50b.pdf)

**Topics:** keep `portfolio`, `portfolio-featured` and `portfolio-tools`, and add:
- `windows`, `windows-11`, `tray-app`
- `refresh-rate`, `display`, `brightness`, `oled`
- `battery-saver`, `dotnet`, `winforms`

**Homepage:** the latest release page, or `screenpace.app` if you buy the domain.

**README:** a new consumer-focused intro with:
- a one-line pitch and the poster
- a "What it does" list: smooth when gaming, saves battery when idle or watching video, optional idle dimming (OLED-friendly, section 5a), per-app profiles, brightness, pin any window on top, hotkeys
- the "Using an OLED screen?" section
- download and install steps, and the system requirements
- a "Formerly HzSwitcher" note with the upgrade behaviour

## 6. Phases

Each phase ends with a check and your "proceed".

| # | Phase | Check |
|---|---|---|
| 1 | Code rename: project, namespaces, resources, tests, mutex names, text users see | `dotnet build` and `dotnet test` pass; screenshots show "ScreenPace" in the window, tray tooltip and menu |
| 2 | Migration code for the settings folder, Run key and old instance, plus tests | Tests pass; manual upgrade test with a copy of a real v1.8.0 settings folder |
| 3 | Installer changes | Install v1.8.0, then run the new installer over it: one entry in Add/Remove Programs, one install folder, shortcuts renamed, startup still works, settings kept |
| 4 | Docs: new README (including the OLED section), CHANGELOG entry for v2.0.0, `SOUNDS.md` | You review the README text |
| 5 | GitHub: commit, rename the repo, update the remote, set the description, topics and homepage, publish the v2.0.0 release with the installer | Old URL redirects; the release page shows `ScreenPace-Setup-2.0.0.exe` |
| 6 | Rename the local folder `E:\Projects\2026Projject\Done\HzSwitcher` to `...\Done\ScreenPace` | Git still works with `safe.directory` set to the new path; the build still works |

Phase 6 notes:
- Close every program that has the folder open first, including this session, editors and Explorer windows. Otherwise Windows refuses the rename.
- Claude Code keeps its notes per folder path. I copy them to the new path's notes folder before the rename, so nothing is lost.
- After the rename, open a new session in the new folder.

## 7. Risks

| Risk | Mitigation |
|---|---|
| Users lose settings after upgrading | Copy, don't move; fall back to the old folder; tested with a real v1.8.0 folder |
| Two copies running, or two startup entries | The installer kills both exe names and deletes the old Run value; the app migrates the value and checks the old mutex |
| Windows SmartScreen treats the new exe name as a new, unknown app | The exe was already unsigned, so the warning doesn't get worse. Code signing would fix it, but is out of scope |
| Missed old names in text users see | After Phase 1, search the built app and the source for "HzSwitcher"; only migration code, the changelog and historical docs may still contain it |
| Broken links to the old repo | GitHub redirects old links. Don't create a new repo named `HzSwitcher` afterwards, because that would break the redirect |
| OLED wording overclaims | Only the "can" claims in section 5a are used, and idle dimming is always called optional |



## 8. Decisions (made 2026-11-30)

1. **Version:** v2.0.0.
2. **Repo description:** option A, extended with the OLED wording in section 5.
3. **Publisher:** Azrinfreeman.
4. **Trailer and poster:** left as they are now and remade later as a separate task.
5. **Local folder:** renamed to `ScreenPace` in Phase 6.
