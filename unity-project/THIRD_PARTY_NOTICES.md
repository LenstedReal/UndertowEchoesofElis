# Third-party notices

## Fonts

All five typefaces ship in `Assets/_Project/Resources/Undertow/Fonts/` under the **SIL Open Font License, Version 1.1**. The full licence text for each is in `Assets/_Project/Resources/Undertow/Fonts/Licenses/`.

| File | Typeface | Copyright |
|---|---|---|
| `FiraSans-Regular.ttf` | Fira Sans | Copyright (c) 2012-2015, The Mozilla Foundation and Telefonica S.A. |
| `CormorantGaramond-SemiBold.ttf` | Cormorant Garamond | Copyright 2015 the Cormorant Project Authors (github.com/CatharsisFonts/Cormorant) |
| `EBGaramond.ttf` | EB Garamond | Copyright 2017 The EB Garamond Project Authors (https://github.com/octaviopardo/EBGaramond12) |
| `Caveat.ttf` | Caveat | Copyright 2014 The Caveat Project Authors (https://github.com/googlefonts/caveat) |
| `IMFellEnglish.ttf` | IM FELL English | Copyright (c) 2010, Igino Marini (mail@iginomarini.com) |

The fonts are bundled unmodified. They may be redistributed with the game; they may not be sold on their own.

Chinese, Japanese and Korean text is drawn with fonts already installed on Windows (Microsoft YaHei, Yu Gothic, Malgun Gothic). Those fonts are not distributed with the game.

The Chinese, Japanese and Korean versions of the in-world lettering images (`Assets/_Project/Resources/Undertow/Writing/`) were drawn with Noto Sans CJK and Noto Serif CJK (Google and Adobe, SIL Open Font License 1.1). The font files themselves are not distributed with the game; only images drawn with them are.

## Unity packages

Unity Engine and the packages listed in `Packages/manifest.json` (High Definition Render Pipeline, Input System, uGUI, Test Framework and their dependencies) are installed by the Unity Package Manager under their own Unity licences. The GLB models are read by the game's own code (`Scripts/Runtime/World/GlbLoader.cs`); no glTF package is used. None of these are stored in this repository. **Steamworks.NET** (MIT) is optional and not included; see `docs/steam/README.md`.

The studio card shown in the opening (`Assets/_Project/Resources/Undertow/UI/boot_studio.png`) carries a "Made with Unity" line. Unity and the Unity logo are trademarks of Unity Technologies. Unity's own splash screen is switched off by the project setup script.

## 3D models

The 112 models in `Assets/_Project/Resources/Undertow/Models/` were made for this game.

- Human characters are built on **MakeHuman** base meshes, rig and targets (MakeHuman 1.x assets, **CC0**); clothing, hair, skin and textures were generated for this game.
- The drowned girl, the diver, the Creature and some props are deep reliefs cut from concept images made for this project.
- No marketplace packs or third-party copyrighted models are included.

## Flags

National flags are public symbols, not licensed artwork. The language-menu icons are rendered from **flag-icons** (Lipis, MIT licence). The Turkish ensign on the galleon (`UI/ensign_tr.png`) is drawn to the proportions of Turkish Flag Law No. 2893 and is shown with respect; the other flags appear only as part of the story world.

## Audio, textures, text

The music, the lullaby "Hush, Little Tide", the sound effects, the textures, the drawings and all written text were made for this game (synthesis, physical modelling and procedural generation). No third-party audio or images are included in `Resources/Undertow`, apart from the synthetic voices below.

The typewriter key strikes and the low rumble of the opening (`sfx_type_1`, `sfx_type_2`, `sfx_type_3`, `sfx_boot_rumble`) were synthesised for this game with numpy/scipy; no third-party recordings are used.

## Synthetic voices

The spoken lines (`Resources/Undertow/Audio/vo_*_en.ogg`) were generated offline with **Piper** (rhasspy, MIT licence) using the `en-us-libritts-high` voice model, trained on the **LibriTTS** corpus (H. Zen et al., 2019, http://www.openslr.org/60/, **CC BY 4.0**). Every language plays these English recordings with its own subtitles. This attribution is also shown in the game's credits.
