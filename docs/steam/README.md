# UNDERTOW: Echoes of Elis — Steam

Everything Steam needs for 3.1.1: store/library images, Steamworks.NET (achievements, overlay, language), Steam Cloud,
and the achievement list to type into Steamworks. Store text (English + Turkish) and content warnings: `store_text.md`.

## 1. Store and library images

Made from the studio's key art. Sizes checked against Steamworks "Graphical Assets" (all files measured, 3.1.1):

| File | Steam slot | Required | File is | OK |
|---|---|---|---|---|
| header_capsule_920x430.png | Header Capsule | 920 × 430 | 920 × 430 | ✔ |
| small_capsule_462x174.png | Small Capsule | 462 × 174 | 462 × 174 | ✔ (title still readable) |
| main_capsule_1232x706.png | Main Capsule | 1232 × 706 | 1232 × 706 | ✔ |
| vertical_capsule_748x896.png | Vertical Capsule | 748 × 896 | 748 × 896 | ✔ |
| library_capsule_600x900.png | Library Capsule | 600 × 900 | 600 × 900 | ✔ |
| library_header_920x430.png | Library Header | 920 × 430 | 920 × 430 | ✔ |
| library_hero_3840x1240.png | Library Hero (no text) | 3840 × 1240 | 3840 × 1240 | ✔ (upscaled from 1672 px, see note) |
| library_logo_1280.png | Library Logo (transparent, title only) | 1280 wide (or 720 high), PNG with alpha | 1280 × 692, RGBA, 87 % transparent | ✔ |
| page_background_1438x810.png | Page Background (optional) | 1438 × 810 | 1438 × 810 | ✔ |
| app_icon_184.jpg | Community / app icon | 184 × 184 JPG | 184 × 184 JPG | ✔ |

## 2. Steamworks.NET

Version 3.1.1 pins Steamworks.NET 2025.165.0 in Packages/manifest.json. Unity Package Manager needs Git access to github.com at build time. The active bridge is in Assets/_Project/Scripts/Runtime/Core/Steam. The copy here is for reference. Do not add a second copy. To exclude calls at compile time set DISABLESTEAMWORKS. The 37 localized records in achievement_localization.csv are a worksheet for Steamworks, not a one-click import file. Capture real gameplay for the store page. The offline render gallery is for development review only.

### App id (`steam_appid.txt` only — never typed into code)
- **Testing:** Steamworks.NET's editor script writes `steam_appid.txt` with **480** (Valve's public test app "Spacewar")
  into the project folder. Put your real App ID there once you have it. For a test build outside Steam, put the same file
  next to `Undertow.exe`. With 480 the game starts Steam and the overlay, but our achievement names do not exist in
  Spacewar: the log says `SetAchievement("…") failed` — expected.
- **Shipping:** do **not** ship the `steam_appid.txt` next to the exe (Valve's rule). Optional: put the real App ID in
  `Assets/_Project/Resources/Undertow/Steam/steam_appid.txt` (a text file with just the number). Then a copy started
  outside Steam asks Steam to relaunch it (`SteamAPI.RestartAppIfNecessary`). Without that file the game simply runs
  without Steam features when started outside Steam (DRM-free behaviour).

### What the game does with Steam
- **Boot:** `SteamAPI.Init`. If Steam is not running the game goes on (achievements stay local; they are sent next time).
- **Language:** on the very first start (no language chosen yet) the game follows Steam's language
  (`english, turkish, german, french, spanish/latam, brazilian/portuguese, russian, schinese, japanese, koreana`).
- **Achievements:** every local unlock is queued and sent with `SetAchievement` + one `StoreStats`. When Steam's stats
  arrive at start, the two lists are merged both ways: achievements unlocked before Steam was installed/while offline
  are sent, and ones Steam has but this PC's profile lacks are taken over silently.
- **Overlay:** Shift+Tab pauses the game (like losing window focus).
- **Shutdown:** pending achievements are stored, then `SteamAPI.Shutdown` on quit.
- **Testing reset:** in the editor / development builds `Game.Achievements.ResetAllForTesting()` clears the local
  profile and calls `ClearAchievement` for every id.

## 3. Achievements (Steamworks → Stats & Achievements)

API name = the game's id (lowercase, as below). Enter each one with its English name/description, add the Turkish
translation (and the other 8 languages from `Resources/Undertow/Loc/<lang>.txt`, keys `ach.<id>.title/.desc`),
tick *Hidden* where marked, upload the two 256 × 256 icons, then **Publish**.

See achievement_localization.csv for the game's authoritative names and descriptions. Verify all triggers on a Steam test branch.

Endings: internal ids are old 1.x names; `ending_answer` = Homecoming, `ending_surface` = Sister, `ending_undertow` = Keeper.

## 4. Steam Cloud (Auto-Cloud, no code)

Where the game writes (Unity `Application.persistentDataPath`, company `LenstedReal`, product `Undertow: Echoes of Elis`
— the product name is kept from 1.x so old saves are found):

| OS | persistentDataPath |
|---|---|
| Windows | `%USERPROFILE%/AppData/LocalLow/LenstedReal/<product folder>/` |
| Steam Deck / Linux via Proton | the same Windows path inside the game's Proton prefix (`steamapps/compatdata/<appid>/pfx/…`) |
| Linux native (if ever built) | `~/.config/unity3d/LenstedReal/<product folder>/` |
| macOS (if ever built) | `~/Library/Application Support/LenstedReal/<product folder>/` |

`<product folder>` is the product name with the characters Windows forbids replaced by Unity (the `:`), most likely
`Undertow_ Echoes of Elis`. **Check it once on a real install** (open `%USERPROFILE%\AppData\LocalLow\LenstedReal\`
after starting the game) and type exactly that name below; or use the "safe" variant that does not need it.

Files (all under that folder):

| File | Cloud | Why |
|---|---|---|
| `Saves/slot0.json`, `slot1.json`, `slot2.json` (+ `.bak`) | **yes** | the 3 save slots and their backups |
| `Saves/chapter2.json` … `chapter4.json` (+ `.bak`) | **yes** | chapter select (a chapter opens when reached) |
| `Saves/profile.json` (+ `.bak`) | **yes** | local achievements, endings seen, radio calls / clippings found |
| `bindings.json` | optional | key bindings (same keyboard on every PC? then yes) |
| `settings.json` | **no** | resolution, quality, gamma: belong to the machine |
| `*.tmp`, `*.corrupt`, `session.lock`, `Player.log` | **no** | temporary / diagnostics |

Steamworks → App Admin → Cloud → *Steam Cloud Settings*: Byte quota **10 MB**, Number of files **40**
(the saves are a few KB each). Then *Auto-Cloud* → *Root paths*, one row each:

| Root | Subdirectory | Pattern | OS | Recursive |
|---|---|---|---|---|
| WinAppDataLocalLow | `LenstedReal/Undertow_ Echoes of Elis/Saves` | `*.json` | Windows | no |
| WinAppDataLocalLow | `LenstedReal/Undertow_ Echoes of Elis/Saves` | `*.json.bak` | Windows | no |
| WinAppDataLocalLow | `LenstedReal/Undertow_ Echoes of Elis` | `bindings.json` | Windows | no (optional) |

Safe variant (does not depend on the exact product folder name): Root `WinAppDataLocalLow`, Subdirectory `LenstedReal`,
Recursive **yes**, patterns `slot*.json`, `slot*.json.bak`, `chapter*.json`, `chapter*.json.bak`, `profile.json`,
`profile.json.bak`.

Root overrides (only if native Linux/macOS builds are ever shipped): override `WinAppDataLocalLow` for Linux to the
home root with `.config/unity3d/` in front of the subdirectory, and for macOS to the Application Support root (pick the
exact root names from the dropdown in Steamworks). Steam Deck running the Windows build through Proton should need no
override (test it once on a Deck).

Why it is safe with Cloud: each file is written to `.tmp`, flushed, then swapped in (the old one becomes `.bak`); reading
tries main → `.tmp` → `.bak`, and a damaged main file is moved to `.corrupt` so it can never overwrite a good backup.
"Continue" picks the slot by the save time written inside the file, not by file dates (Cloud rewrites those).
Every save has `"version": 4`; saves from 1.x (`version` 3 or none) still load: the chapter they were in starts again
from its beginning (the 2.0 maps changed), everything from earlier chapters is kept, and a one-time note says so.

## 5. Test checklist (needs Unity + Steam; none of this could be run where the code was written)
1. Start outside Steam without a development App ID. Verify local play and saves.
2. With the package + `steam_appid.txt` = 480, Steam running: log `Steam: on, app 480`; Shift+Tab opens the overlay and
   pauses; achievements log `SetAchievement failed` (Spacewar has other names) — expected.
3. With the real App ID and the achievements published: unlock `photographer` (photo mode, take a picture) → Steam toast.
4. Delete `Saves/profile.json` with Steam on → restart → unlocked achievements come back from Steam.
5. Cloud: play on PC A, quit, start on PC B → same slots, chapters and achievements.
6. Save robustness: kill the game while "Saving…" is shown → it loads; replace `slot0.json` with garbage → it loads the
   `.bak` and keeps it.
