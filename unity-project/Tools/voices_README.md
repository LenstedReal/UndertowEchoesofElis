# Spoken voice clips (Adrian, Mimic, Echo, ending narrator, Ruth): how they were made

All clips were made offline with free, open-source speech synthesis. Nothing was paid for, and no cloud
service was used. The generator is `Tools/voices_gen.py`. It writes
`Assets/_Project/Resources/Undertow/Audio/vo_<key without "voice.">_<lang>.ogg`, for example
`vo_react_thunder_1_pt-BR.ogg`, `vo_a1_echo_first_tr.ogg` or `vo_react_nessa_dark_1_ko.ogg`. Ending keys
`ending.<ending>.<n>` become `vo_ending_<ending>_<n>_<lang>.ogg` (dots become underscores), for example `vo_ending_surface_3_tr.ogg`.
Languages: en, tr, de, fr, es, pt-BR, ru, zh-Hans, ja, ko. Texts come from `Resources/Undertow/Loc/<lang>.txt`
(keys not yet in the Loc files come from the `--newkeys` JSON).

| Group (`--groups`) | Keys | Character voice |
|---|---|---|
| `react` | voice.react_thunder_1..3, react_dark_1..3, react_oil_1..2, react_presence_1..3, react_sanity_1..3 (140 clips) | Adrian |
| `adrian` | voice.a1_adrian_start, a1_adrian_nessa, a2_adrian_tent, a3_adrian_drain, a3_adrian_tree, a3_answer (60 clips) | Adrian |
| `mimic` | voice.a1_mimic_first, a1_boxes_mimic, a2_mimic_water, a2_mimic_gate, a2_end_mimic, a3_mimic_square, a3_silent_mimic, a4_mimic_window, a4_mimic_choice, a4_choice_mimic_end, react_mimic_sanity_1..3, react_mimic_dark_1..3 (160 clips) | Mimic (false Vanessa) |
| `echo` | voice.a1_echo_first, a1_boxes_echo, a2_echo_lanterns, a2_echo_dark, a2_echo_cove, a2_end_echo, a3_echo_feet, a3_echo_mirror, a3_mirror_call, a3_end_echo, a4_echo_bright, a4_tape_auto, a4_echo_choice, a4_choice_echo_end, react_nessa_dark_1..3, react_nessa_calm_1..3 (200 clips) | Echo (Nessa) |
| `narrator` | ending.answer.1..5, ending.surface.1, .2, .5, ending.undertow.1..3 (110 clips) | ending narrator (`VoiceKind.Whisper` in EndingsDirector.cs) |
| `ruth` | ending.surface.3, ending.surface.4 (20 clips) | Ruth (Mum) on an answering machine |
| `water` | ending.undertow.4, ending.undertow.5 (20 clips) | Adrian as the new voice in the water |

`voice.a4_choir` is not voiced, because the choir is music.

## Engines, voices and licences (all allow commercial use)

| Voice | Languages | Engine + model | Licence of the voice data |
|---|---|---|---|
| Adrian | en | Piper + `en-us-libritts-high`, speaker index **646** (male, median F0 about 105 Hz), pitch x0.95 (formants kept) | LibriTTS corpus (openslr.org/60), **CC BY 4.0**. The model was trained from scratch on train-clean-360 (model card). **Attribution required:** see Credits. |
| Adrian | es | Piper + `es-carlfm-x-low` (male), pitch x0.95 (formants kept) | carlfm01/my-speech-datasets, **public domain**. The model was trained from scratch (model card). |
| Adrian | tr, de, fr, pt-BR, ru, zh-Hans (`cmn`), ja, ko | espeak-ng 1.52.0, language voice + custom variant `adrian` | espeak-ng and its data are GPL-3.0-or-later. Audio that espeak-ng generates is not covered by the GPL, so it can be used in a sold game. |
| Mimic | en | Piper + `en-us-libritts-high`, speaker index **513** (female, median F0 about 219 Hz) | LibriTTS, **CC BY 4.0** (attribution, see Credits) |
| Mimic | fr | Piper + `fr-siwis-medium` (female, about 224 Hz) | SIWIS French Speech Synthesis Database, **CC BY 4.0**. The model was trained from scratch (model card). Attribution, see Credits. |
| Mimic | tr, de, es, pt-BR, ru, zh-Hans, ja, ko | espeak-ng 1.52.0 + custom variant `mimic` (adult woman, breathy, about 213 Hz) | GPL-3.0-or-later program; the generated audio is free to use |
| Echo | en | Piper + `en-us-libritts-high`, speaker index **285** (female, about 249 Hz), raised x1.2 with formants shifted, to sound like a child | LibriTTS, **CC BY 4.0** (attribution, see Credits) |
| Echo | fr | Piper + `fr-siwis-medium`, raised x1.2 with formants shifted (a child) | SIWIS, **CC BY 4.0** (attribution, see Credits) |
| Echo | tr, de, es, pt-BR, ru, zh-Hans, ja, ko | espeak-ng 1.52.0 + custom variant `echo` (girl of about 8, about 300 Hz, formants raised 12-28 %) | GPL-3.0-or-later program; the generated audio is free to use |
| Ending narrator | en | Piper + `en-us-libritts-high`, speaker index **133** (woman, about 187 Hz, very steady), pitch x0.94 (formants kept), speed x0.82 | LibriTTS, **CC BY 4.0** (attribution, see Credits) |
| Ending narrator | fr | Piper + `fr-siwis-medium`, pitch x0.92 (formants kept), speed x0.82 | SIWIS, **CC BY 4.0** (attribution, see Credits) |
| Ending narrator | tr, de, es, pt-BR, ru, zh-Hans, ja, ko | espeak-ng + custom variant `narrator` (alto woman, 150-195 Hz, breathy, soft consonants) | GPL-3.0-or-later program; the generated audio is free to use |
| Ruth | en | Piper + `en-us-libritts-high`, speaker index **703** (woman, about 182 Hz), pitch x0.95 (formants kept), speed x0.88 | LibriTTS, **CC BY 4.0** (attribution, see Credits) |
| Ruth | fr | Piper + `fr-siwis-medium`, pitch x0.88 (formants kept), speed x0.88 | SIWIS, **CC BY 4.0** (attribution, see Credits) |
| Ruth | tr, de, es, pt-BR, ru, zh-Hans, ja, ko | espeak-ng + custom variant `ruth` (woman in her fifties, 160-215 Hz, more flutter) | GPL-3.0-or-later program; the generated audio is free to use |
| Adrian in the water | all 10 | Same engines and voices as Adrian, speed x0.85, then the "water" effects | as for Adrian |

The narrator is a calm, low woman's voice, recorded close and dry. That makes it clearly different from Adrian, who is male
and sits in a room, and from Mimic and Echo, which have chorus and echo, and from Ruth, who is heard through a telephone band with hiss.

Programs:
- espeak-ng **1.52.0**, git tag `1.52.0`, commit `4870adfa25b1a32b4361592f1be8a40337c58d6c`, https://github.com/espeak-ng/espeak-ng (GPL-3.0-or-later). Built from source.
- Piper **1.2.0**: GitHub release `2023.11.14-2`, asset `piper_linux_x86_64.tar.gz` from https://github.com/rhasspy/piper (MIT),
  sha256 `a50cb45f355b7af1f6d758c1b360717877ba0a398cc8cbe6d2a7a3a26e225992`. It bundles onnxruntime 1.14.1 (MIT) and espeak-ng (used only for phonemes).
- Piper voices from the GitHub release `v0.0.2` of rhasspy/piper:
  - `voice-en-us-libritts-high.tar.gz`, sha256 `328e3e9cb573a43a6c5e1aeca386e971232bdb1418a74d4674cf726c973a0ea8`
  - `voice-es-carlfm-x-low.tar.gz`, sha256 `0156a186de321639e6295521f667758ad086bc8433f0a6797a9f044ed5cf5bf3`
  - `voice-fr-siwis-medium.tar.gz`, sha256 `0c9ecdf9ecac6de4a46be85a162bffe0db7145bd3a4175831cea6cab4b41eefd`
- ffmpeg 6.1.1 (libvorbis, rubberband, ebur128, alimiter), Python 3.13 + numpy, cmake 3.28, gcc 13.3.

### Options checked and rejected because of their licences
- **MBROLA voices** (github.com/numediart/MBROLA-voices, commit `fe05a0cc`). The repository LICENSE.md and every
  `data/<voice>/license.txt` checked say: *"this database may not be sold or incorporated into any product which is sold
  without prior permission"* from the owner of the voice. Voices checked: us1, us2, us3, de2, de4, de6, de8, fr4, es1, es2, br1, br3, tr1, tr2.
  The game may be sold, so no MBROLA voice was used, and the MBROLA engine was not needed.
- **Piper `en-us-ryan-*`**: the Ryan dataset is CC BY-NC-SA 4.0 (non-commercial).
- **Piper voices fine-tuned from the Ryan model** (their model cards say "Finetuned from U.S. English Ryan voice"):
  `de-thorsten-low`, `de-karlsson-low`, `fr-gilles-low`, `fr-mls_1840-low`, `pt-br-edresson-low`, `es-mls_9972-low`,
  `es-mls_10246-low`, `en-gb-alan-low`, `en-us-danny-low`, `en-us-lessac-low`. Their own datasets are often CC0 or CC BY,
  but the weights come from a non-commercial model, so they were not used, to be safe.
- Further voices from the same `v0.0.2` release, checked against the MODEL_CARD inside each archive:
  - `fr-siwis-low`: fine-tuned from Ryan, so not used. **`fr-siwis-medium` is trained from scratch and is CC BY 4.0, so it is used.**
  - `de-eva_k-x-low` (female German): trained from scratch on the M-AILABS dataset, but the model card only says "License: See URL"
    (caito.de, which cannot be reached from here). The licence is unclear, so it was not used. If someone confirms the M-AILABS licence
    allows commercial use, it would be a good German Mimic/Echo/narrator voice.
  - `zh-cn-huayan-x-low`: the model card says "License: Unknown", so not used.
  - `ru-irinia-medium`: fine-tuned from the lessac voice (Blizzard licence) on RHVoice data (GPLv2), so not used.
  - `it-riccardo_fasol-x-low`: Italian, which the game does not need; its licence is "See URL" (M-AILABS) anyway.
  - There are no tr, ja or ko voices in that release, and the only pt-BR voice (`edresson`) is fine-tuned from Ryan.
- Newer Piper voices are hosted only on Hugging Face, which this environment cannot reach.

## Rebuilding

```sh
# 1) espeak-ng 1.52.0 (built outside the repo)
mkdir -p /home/claude/tts/src && cd /home/claude/tts/src
git -c http.version=HTTP/1.1 clone --depth 1 --branch 1.52.0 https://github.com/espeak-ng/espeak-ng espeak-ng
cmake -S espeak-ng -B /home/claude/tts/build-espeak -DCMAKE_BUILD_TYPE=Release -DUSE_MBROLA=ON \
      -DUSE_LIBSONIC=OFF -DUSE_LIBPCAUDIO=OFF -DUSE_ASYNC=OFF -DESPEAK_BUILD_MANPAGES=OFF \
      -DEXTRA_cmn=ON -DEXTRA_ru=ON -DEXTRA_yue=OFF
cmake --build /home/claude/tts/build-espeak -j2
#    binary: /home/claude/tts/build-espeak/src/espeak-ng, data: ESPEAK_DATA_PATH=/home/claude/tts/build-espeak
#    (EXTRA_cmn / EXTRA_ru compile the large Mandarin/Russian dictionaries: better tones and stress)

# 2) Piper and the three voice models (GitHub release assets); each archive goes in its own folder
mkdir -p /home/claude/tts/dl && cd /home/claude/tts/dl
curl -LO https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_linux_x86_64.tar.gz
curl -LO https://github.com/rhasspy/piper/releases/download/v0.0.2/voice-en-us-libritts-high.tar.gz
curl -LO https://github.com/rhasspy/piper/releases/download/v0.0.2/voice-es-carlfm-x-low.tar.gz
curl -LO https://github.com/rhasspy/piper/releases/download/v0.0.2/voice-fr-siwis-medium.tar.gz
sha256sum *.tar.gz          # compare with the values above
for f in *.tar.gz; do d=/home/claude/tts/ext/${f%.tar.gz}; mkdir -p "$d" && tar -xzf "$f" -C "$d"; done

# 3) generate + check (writes the espeak-ng variants adrian/mimic/echo/narrator/ruth into build-espeak/espeak-ng-data/voices/!v/)
cd /home/claude/tts/work
python3 -I <repo>/unity-project/Tools/voices_gen.py --tts /home/claude/tts --project <repo>/unity-project \
        [--newkeys <json with keys that are not yet in Loc/*.txt>] --groups react,adrian,mimic,echo,narrator,ruth,water
#    --langs en,de   only these languages;   --key-prefix react_   only keys starting with this
#    --check-only    only re-run the checks; --reencode   only redo loudness/tail-trim/encode from work/clips
```
The delivered set was made in this order: all groups synthesized, then one `--reencode` pass over all 560 clips
(this added the tail trim, see below), then the checks: `checked 560 clips, 0 bad`.

## What the script does
1. **Text.** It reads `voice.<key> = text` and `ending.<ending>.<n> = text` from `Loc/<lang>.txt` (and the new keys JSON), turns `…`/`……` into `...`, and replaces `\n` with a space.
   `TEXT_OVERRIDE` spells out the time in `ending.undertow.3` for zh-Hans (三点十七分) and ko (세 시 십칠 분), because espeak-ng
   reads "03:17" there as a plain number. The subtitle stays as written.
   espeak-ng 1.52 cannot read Japanese kanji (it spells them out as "Chinese letter"), so for **ja** the script uses a
   kana reading of exactly the same subtitle text (`JA_KANA` in the script; particles are written as spoken: は→わ, を→お, へ→え).
2. **Synthesis.** Speed starts at x0.9 of the default for Adrian, x0.85 for Mimic and x0.95 for Echo. espeak-ng runs with `-s 175*rate`, `-g 2`, `-p 44` (Adrian) or `-p 50`;
   Piper runs with `--length_scale 1/rate`. If a clip would be longer than allowed (5 s for `react_*`, 12 s for story lines),
   the script tries again at x1.0, x1.1 and then x1.2.
3. **espeak-ng variants** (the full text is in the script):
   - `adrian`: male, pitch 82-112 Hz (lower and narrower than the default 82-118), flutter 3 (= 96, a slight tremble),
     formants 1-5 at 95-96 %, light breath noise, voicing 85. Median F0 is about 90 Hz (the default German male is about 100 Hz).
   - `mimic`: female, pitch 170-240, formants at 108-118 %, voicing 70, stronger breath noise (soft and airy).
   - `echo`: girl, pitch 245-330, formants at 112-128 % (a shorter vocal tract), light breath noise.
   - `narrator`: alto woman, pitch 150-195, formants at 104-112 %, voicing 75, breath noise, soft consonants, `-p 42`, speed x0.82.
   - `ruth`: woman in her fifties, pitch 160-215, flutter 4 (a tired, slightly unsteady voice), light breath, `-p 46`, speed x0.88.
   - Adrian in the water uses the `adrian` variant at speed x0.85.
4. **Post-processing** (ffmpeg, see `FX` in the script). The silence before and after the speech is trimmed (with numpy) first.
   - Adrian (a frightened man close to the mic, in a dark wooden space): Piper gets `rubberband pitch 0.95` (formants kept). Then
     44.1 kHz, high-pass 85 Hz, low-pass 6.8 kHz, +2 dB at 200 Hz, -1.5 dB at 3 kHz, a light compressor, 40 ms lead-in,
     `aecho` with 13-113 ms early reflections (a small wooden room), and a fade-out.
   - Mimic: high-pass 120 Hz, low-pass 7.5 kHz, +2 dB at 4.5 kHz (airy), plus a **second copy detuned by +31 cents
     (rubberband 1.018) and delayed 23 ms at -7 dB (chorus)**, then a longer, wetter echo (43-383 ms).
   - Echo: Piper gets `rubberband pitch 1.2, formants shifted` (a child). Then a thin band (220 Hz to 5.2 kHz) so she sounds far away,
     a low direct level, and a long soft echo tail (110-690 ms).
   - Ending narrator: dry and intimate, as if close to the mic: high-pass 70 Hz, low-pass 8 kHz, +2.5 dB at 180 Hz, -2 dB at 5 kHz,
     a gentle compressor, and only a faint small room (19-97 ms at low level).
   - Ruth (answering machine): a **telephone band** (high-pass 300 Hz and low-pass 3.4 kHz, each applied twice), +3 dB at 1 kHz,
     4:1 compression, soft saturation (`asoftclip`), and **tape hiss**: pink noise band-limited to 1.5-8 kHz, about 26-30 dB below the voice, under the whole clip.
   - Adrian in the water: Adrian's voice, darker (low-pass 5.5 kHz), with the Mimic chorus (a copy +31 cents and 23 ms late) and the wet 43-383 ms echo.
   - Loudness: `ebur128` measures the integrated loudness, gain brings it to **-18 LUFS**, and `alimiter` limits peaks to 0.85 (about -1.4 dBFS).
     `atrim` cuts the clip where the fade-out ends, which drops the silent samples that `aecho` adds at the end.
   - Output: **mono, 44.1 kHz, Ogg Vorbis** (`-c:a libvorbis -q:a 5`).
5. **Objective checks** (no listening was possible). The script decodes every OGG and requires: vorbis, 44100 Hz, 1 channel,
   0.8-5.0 s (`react_*`), 0.8-12 s (story lines) or 0.8-16 s (`ending_*`), 0 clipped samples, peak below -0.5 dBFS, RMS above -45 dB (not silent), and
   integrated loudness within 1.5 LU of -18 LUFS. The final run printed `0 bad` for all 560 clips.
   Durations: Adrian 1.6-4.9 s, Mimic 2.9-9.0 s, Echo 2.9-7.2 s; every `react_*` clip is at most 4.93 s.
   Because of their long echo tails, 36 of the 120 Mimic/Echo `react_*` clips needed speed x1.0-x1.2 to fit in 5 s.

Speaker choice for the LibriTTS model (904 speakers): 48 speakers (indices 0, 19, 38, ...) each synthesized the same
sentence, and the median F0 of each was measured with an autocorrelation pitch tracker. The lowest stable male (646, about 97 Hz)
was chosen for Adrian, and the two highest female speakers (513, about 219 Hz, steady; 285, about 249 Hz) for Mimic and Echo.

Not changed: `Resources/Undertow/audio_index.txt` (the preload list that the build writes). Without an entry, clips load on first use
through `Resources.Load`, so the new clips play without it.

## Credits (needed for the English and French clips: CC BY 4.0)
"English voice lines were synthesized with Piper (rhasspy, MIT licence) using a voice model trained on the LibriTTS corpus
(H. Zen et al., 2019, http://www.openslr.org/60/, CC BY 4.0)."
"French voice lines of Mimic, Echo, the narrator and Ruth were synthesized with Piper using a voice model trained on the SIWIS
French Speech Synthesis Database (P.-E. Honnet, A. Lazaridis, P. N. Garner, J. Yamagishi; University of Edinburgh DataShare,
https://datashare.is.ed.ac.uk/handle/10283/2353, CC BY 4.0)."
Optional for the others: "Speech synthesis: eSpeak NG (GPL-3.0-or-later); Spanish voice: Piper with the carlfm public-domain dataset."
