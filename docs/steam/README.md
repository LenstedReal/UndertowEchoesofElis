# UNDERTOW: Echoes of Elis — Steam

Everything Steam needs for 2.0.0: store/library images, Steamworks.NET (achievements, overlay, language), Steam Cloud,
and the achievement list to type into Steamworks. Store text (English + Turkish) and content warnings: `store_text.md`.

## 1. Store and library images

Made from the studio's key art. Sizes checked against Steamworks "Graphical Assets" (all files measured, 2.0.0):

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

All titled images read "UNDERTOW — ECHOES OF ELIS" (2.0 name). Still needed before the store page goes live:
- at least 5 screenshots, 1920 × 1080 (16:9), from 2.0 builds (photo mode with the HUD hidden works well);
- a trailer (optional but strongly recommended);
- one 256 × 256 JPG icon per achievement, unlocked and locked (grey) versions — 37 × 2 = 74 files;
- the client icon (.ico) and shortcut icons for the depot (App Admin → Installation → Client icon).

Note: the source art is 1672 px wide; the Library Hero was upscaled. Re-export from a larger source if you have one.

## 2. Steamworks.NET (achievements, overlay, language)

### How it is built
| File | What |
|---|---|
| `Scripts/Runtime/Core/SteamService.cs` | `ISteamBackend` + `SteamService` (init, callbacks, shutdown, achievement queue, two-way sync, overlay, language, app id). No Steamworks types: always compiles. |
| `Scripts/Runtime/Core/SteamRunner.cs` | Small DontDestroyOnLoad object: `SteamAPI.RunCallbacks` every frame, `SteamAPI.Shutdown` on quit. |
| `docs/steam/steamworks_bridge/SteamworksBackend.cs` | The only file that touches `Steamworks.*`, inside `#if STEAMWORKS_NET && !DISABLESTEAMWORKS`. Kept outside `Assets/` until Steamworks.NET is installed (see Install). |
| `docs/steam/steamworks_bridge/Undertow.Steam.asmdef` | Its own assembly for the file above: `defineConstraints: STEAMWORKS_NET`, `versionDefines: com.rlabrecque.steamworks.net → STEAMWORKS_NET`. Kept outside `Assets/`: with the package missing, this assembly made Unity Build Automation's player build fail (InvalidCastException in the script compilation pipeline, "scripts had compiler errors" with no `error CS` line), so the game ships with Steam off until the package is added. |
| `Scripts/Runtime/Core/Game.cs` | `SteamService.Init()` at boot (before the language is chosen), `Achievements.Platform = new SteamAchievements()`, overlay → pause, `SteamService.Shutdown()` on quit. |

Steamworks.NET calls used (all of them): `Packsize.Test`, `DllCheck.Test`, `SteamAPI.RestartAppIfNecessary`, `SteamAPI.Init`,
`SteamAPI.RunCallbacks`, `SteamAPI.Shutdown`, `SteamUserStats.GetAchievement / SetAchievement / ClearAchievement / StoreStats`,
`SteamApps.GetCurrentGameLanguage`, `SteamUtils.IsOverlayEnabled`, `SteamUtils.GetAppID`,
`Callback<GameOverlayActivated_t>` (`m_bActive`), `Callback<UserStatsReceived_t>` (`m_eResult`).
`RequestCurrentStats` is deliberately not called (it was removed in recent Steamworks SDKs, where the client fetches stats itself); the game waits for `UserStatsReceived_t` or probes `GetAchievement` once a second (up to 20 s).

### Install (once, on the development PC)
1. Unity → Window → Package Manager → **+** → *Add package from git URL…* →
   `https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net`
   (pin a version by adding `#<version>` from the GitHub Releases page, e.g. `…steamworks.net#2024.8.0`).
2. Copy the folder `docs/steam/steamworks_bridge/` to `unity-project/Assets/_Project/Scripts/Runtime/Core/Steam/` (both files).
   Nothing else to switch on: `Undertow.Steam.asmdef` defines `STEAMWORKS_NET` for itself when the package is present
   (Steamworks.NET's editor script may also add it to *Player Settings → Scripting Define Symbols*; both are fine).
3. If the Console says the assembly reference `com.rlabrecque.steamworks.net` is missing, open the package folder,
   select its `.asmdef`, copy its exact name and put it in `Undertow.Steam.asmdef` → *Assembly Definition References*
   (the name was not verifiable offline when this was written).
4. To build without Steam for some platform, add `DISABLESTEAMWORKS` to that platform's Scripting Define Symbols.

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
tick *Hidden* where marked, upload the two 256 × 256 icons, then **Publish**. Do not publish an achievement whose unlock is
still marked TODO until that build is out.

| # | API name | Hidden | English name / description | Türkçe ad / açıklama | Unlocked by |
|---|---|---|---|---|---|
| 1 | `lullaby_bells` |  | **Hush, Little Tide** — Play the lullaby on the ship's bells. | **Uyu, Küçük Dalga** — Ninniyi geminin çanlarında çal. | Act I music-box/bells puzzle `a1` (ActSession puzzle table) |
| 2 | `starboard_ring` |  | **Starboard** — Get both crates onto the rings without pulling the lever. | **Sancak** — Levyeyi çekmeden iki kasayı da halkalara yerleştir. | Act I crates puzzle `a1c`, solved without the reset lever |
| 3 | `act1` |  | **Merciful Requiem** — Leave the cursed galleon. | **Merciful Requiem** — Lanetli kalyondan çık. | Act I exit item `a1_exit` (`i.Achievement`) |
| 4 | `carving` |  | **When You Hear Your Name** — Read the sailor's carving in the ship graveyard. | **Adını Duyduğunda** — Gemi mezarlığındaki denizci oymasını oku. | Act II item `a2_carving` |
| 5 | `follow_echo` |  | **Little Side** — Follow Tamsin's voice to the quiet cove. | **Küçük Yanım** — Tamsin'in sesini takip ederek sessiz koya git. | Act II exit by the cove boat `a2_exit_cove` |
| 6 | `follow_mimic` | yes | **Little Tide** — Follow the Keeper into the fog. | **Küçük Dalga** — Sisin Sahibi'nin peşinden sise gir. | Act II exit through the fog gate `a2_exit_gate` |
| 7 | `act2` |  | **Unanswered** — Find your way out of the ship graveyard. | **Cevapsız** — Gemi mezarlığından çıkış yolunu bul. | Act II end (ActSession) |
| 8 | `three_clocks` |  | **Three Hours** — Set the tower's dials without a single wrong turn. | **Üç Saat** — Kulenin kadranlarını hiç yanlış çevirmeden ayarla. | Act III clock-tower dials `a3`, no wrong turn |
| 9 | `family_tree` |  | **The Given Children** — Find your own name in the harbour register. | **Verilen Çocuklar** — Liman kütüğünde kendi adını bul. | Act III item `a3_tree` |
| 10 | `answered` |  | **This Time** — Answer Callum in the mirror hall. | **Bu Sefer** — Ayna salonunda Callum'a cevap ver. | Act III mirror hall: answered (ActSession.RecordAnswer) |
| 11 | `silent` | yes | **Good Girl** — Stay silent in the mirror hall. | **Uslu Kız** — Ayna salonunda sessiz kal. | Act III mirror hall: stayed silent |
| 12 | `act3` |  | **The Sea Stairs** — Leave Saltmere. | **Deniz Merdivenleri** — Saltmere'den ayrıl. | Act III exit `a3_exit` / silent choice |
| 13 | `beam` |  | **Four Mirrors** — Carry the light through all four mirrors. | **Dört Ayna** — Işığı dört aynanın hepsinden geçir. | Act IV mirrors puzzle `a4` |
| 14 | `braziers` |  | **Keeper of the Flame** — Light all three braziers in the sunken temple. | **Ateşin Bekçisi** — Batık tapınaktaki üç mangalın hepsini yak. | Act IV all braziers lit |
| 15 | `cassette` |  | **Don't Record Over** — Play Elis's cassette. | **Üstüne Kayıt Yapma** — Elis'in kasetini dinle. | Act IV item `a4_tape` |
| 16 | `act4` |  | **The Altar of Voices** — Make the last choice. | **Seslerin Sunağı** — Son seçimi yap. | Act IV last choice (ActSession.InteractChoice) |
| 17 | `ending_answer` | yes | **Homecoming** — Reach the Homecoming ending. | **Eve Dönüş** — Eve Dönüş sonuna ulaş. | EndingsDirector + ActSession (`"ending_" + Endings.Key(e)`) |
| 18 | `ending_surface` | yes | **Sister** — Reach the Sister ending. | **Abla** — Abla sonuna ulaş. | same |
| 19 | `ending_undertow` | yes | **The Keeper** — Reach the Keeper ending. | **Sisin Sahibi** — Sisin Sahibi sonuna ulaş. | same |
| 20 | `four_drawings` |  | **Little Gallery** — Find four of Elis's drawings. | **Küçük Galeri** — Elis'in çizimlerinden dördünü bul. | 4th drawing found (ActSession) |
| 21 | `all_drawings` |  | **By Elis, Age 8** — Find all six of Elis's drawings. | **Elis, 8 Yaşında** — Elis'in altı çiziminin hepsini bul. | 6th drawing found (ActSession) |
| 22 | `all_notes` |  | **Every Word** — Read every note, log and letter. | **Her Kelime** — Bütün notları, defterleri ve mektupları oku. | ActRuntime: every note of the game read |
| 23 | `listener` |  | **All Ears** — Stop and listen 25 times. | **Kulak Kesil** — 25 kez durup dinle. | ActRuntime.Systems: 25 listens |
| 24 | `steady` |  | **Steady Hands** — Finish an act without ever losing your nerve. | **Sağlam Eller** — Bir bölümü sinirlerin hiç bozulmadan bitir. | ActRuntime act end: never reached "Disturbed" |
| 25 | `never_dark` |  | **Never Dark** — Finish an act without your lantern running dry. | **Hiç Karanlık Olmadı** — Bir bölümü fenerinin yağı hiç bitmeden tamamla. | ActRuntime act end: lamp never ran dry |
| 26 | `brink` | yes | **The Brink** — Let the dark come very close. | **Uçurumun Kenarı** — Karanlığın çok yaklaşmasına izin ver. | ActRuntime.Systems: sanity near zero |
| 27 | `photographer` |  | **Postcard from the Fog** — Take a picture in photo mode. | **Sisten Bir Kartpostal** — Fotoğraf modunda bir fotoğraf çek. | Photo mode picture (Screens.Game) |
| 28 | `isabel` | yes | **Mum's Song** — Hear the lullaby the way Mum first sang it. | **Annemin Şarkısı** — Ninniyi annenin ilk söylediği gibi dinle. | Extras > music box after finishing once (Screens.Menu) |
| 29 | `prologue` |  | **Signal** — Dive after the little light in the fog. | **Sinyal** — Sisteki küçük ışığın peşinden dal. | **TODO agent A** (Prologue end): `Game.Achievements.Unlock("prologue");` |
| 30 | `radio_all` |  | **Still Listening** — Hear every one of Mum's radio calls. | **Hâlâ Dinliyorum** — Annenin telsizden gelen bütün çağrılarını duy. | Automatic: AchievementService.Tick reads RadioRig's `radio:` save flags (all 10 calls, over any playthroughs) |
| 31 | `hid_keeper` |  | **Hold Your Breath** — Stay hidden while the Keeper passes close by. | **Nefesini Tut** — Sisin Sahibi yakından geçerken saklı kal. | **TODO agent C** (KeeperAI): `Game.Achievements.NoteHidFromKeeper();` |
| 32 | `daniel` | yes | **You Never Grew** — Find your father in the chapel. | **Hiç Büyümemişsin** — Babanı şapelde bul. | **TODO agent E3** (chapel meeting): `i.Achievement = "daniel"` or `Game.Achievements.Unlock("daniel");` |
| 33 | `forgave_tamsin` | yes | **Forgiven** — Forgive Tamsin. | **Affettim** — Tamsin'i affet. | **TODO agent E3/E4** (forgiveness choice): `Game.Achievements.Unlock("forgave_tamsin");` |
| 34 | `boot` | yes | **The Other Boot** — Find the boot you lost on the Vera. | **Öbür Teki** — Vera teknesinde kaybettiğin çizmeyi bul. | **TODO agent E4** (the boot item in Act IV): `i.Achievement = "boot"` |
| 35 | `all_clippings` |  | **Still Missing** — Find every newspaper clipping in its bottle. | **Hâlâ Aranıyor** — Şişelerdeki bütün gazete küpürlerini bul. | Automatic for item flags `clip_<id>` (4 clippings); or `Game.Achievements.NoteClipping("1998");` |
| 36 | `never_caught` |  | **Never Caught** — Finish the story from the beginning without ever being caught. | **Hiç Yakalanmadan** — Hikâyeyi en baştan, bir kez bile yakalanmadan bitir. | Automatic at the end of a run begun in Act I, if `stat:caught` = 0; **TODO agent C**: `Game.Achievements.NoteCaught();` on every catch |
| 37 | `swift` |  | **Before the Tide Turns** — Finish the story from the beginning in under three hours. | **Gelgit Dönmeden** — Hikâyeyi en baştan başlayıp üç saatten kısa sürede bitir. | Automatic at the end of a run begun in Act I with play time < 3 h |

The list is `AchievementProfile.All` in `Scripts/Logic/Core/Achievements.cs` (37 entries; the unit test
`SaveSystemTests.TheStoryAchievementsOf2Point0Exist` checks the 2.0 story ones). Counters the automatic ones use:
`AchievementProfile.RadioCallCount = 10` (must match `RadioRig.Calls`), `ClippingCount = 4`, `SwiftSeconds = 3 h`.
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
1. Without the package: project compiles, game runs, log says `Steam: Steamworks.NET not installed` (no error).
2. With the package + `steam_appid.txt` = 480, Steam running: log `Steam: on, app 480`; Shift+Tab opens the overlay and
   pauses; achievements log `SetAchievement failed` (Spacewar has other names) — expected.
3. With the real App ID and the achievements published: unlock `photographer` (photo mode, take a picture) → Steam toast.
4. Delete `Saves/profile.json` with Steam on → restart → unlocked achievements come back from Steam.
5. Cloud: play on PC A, quit, start on PC B → same slots, chapters and achievements.
6. Save robustness: kill the game while "Saving…" is shown → it loads; replace `slot0.json` with garbage → it loads the
   `.bak` and keeps it.
