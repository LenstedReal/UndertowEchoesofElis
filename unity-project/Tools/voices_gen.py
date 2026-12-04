#!/usr/bin/env python3
"""Generate the spoken voice clips for Undertow: vo_<key without "voice.">_<lang>.ogg
(Adrian reactions + story lines, Mimic, Echo/Nessa).

Free/open-source tools only (see voices_README.md for how to fetch/build them):
  Adrian  en -> Piper (MIT) + en-us-libritts-high (LibriTTS, CC BY 4.0) speaker 646 (male)
          es -> Piper (MIT) + es-carlfm-x-low (carlfm01 dataset, public domain)
  Mimic   en -> Piper + en-us-libritts-high speaker 513 (female)
  Echo    en -> Piper + en-us-libritts-high speaker 285 (female), pitched up x1.2 with formants shifted (child)
  all other language/voice pairs -> espeak-ng 1.52.0 (GPL-3.0+) with the custom variants adrian/mimic/echo
  (written into the espeak-ng data folder by this script)
Post-processing: ffmpeg (trim, EQ, compression, room/echo per character, Mimic chorus, -18 LUFS,
peak limiter), mono 44.1 kHz Ogg Vorbis.

Usage: python3 -I voices_gen.py --tts /home/claude/tts --project <repo>/unity-project [--newkeys newkeys.json]
       [--groups react,adrian,mimic,echo] [--langs en,de] [--check-only]
"""
import argparse, json, os, re, subprocess, sys, wave
from concurrent.futures import ThreadPoolExecutor

import numpy as np

REACT = ["react_%s_%d" % (ev, i) for ev, n in [("thunder", 3), ("dark", 3), ("oil", 2), ("presence", 3), ("sanity", 3)]
         for i in range(1, n + 1)]
ADRIAN_STORY = ["a1_adrian_start", "a1_adrian_nessa", "a2_adrian_tent", "a3_adrian_drain", "a3_adrian_tree", "a3_answer"]
MIMIC = ["a1_mimic_first", "a1_boxes_mimic", "a2_mimic_water", "a2_mimic_gate", "a2_end_mimic", "a3_mimic_square",
         "a3_silent_mimic", "a4_mimic_window", "a4_mimic_choice", "a4_choice_mimic_end",
         "react_mimic_sanity_1", "react_mimic_sanity_2", "react_mimic_sanity_3",
         "react_mimic_dark_1", "react_mimic_dark_2", "react_mimic_dark_3"]
ECHO = ["a1_echo_first", "a1_boxes_echo", "a2_echo_lanterns", "a2_echo_dark", "a2_echo_cove", "a2_end_echo",
        "a3_echo_feet", "a3_echo_mirror", "a3_mirror_call", "a3_end_echo", "a4_echo_bright", "a4_tape_auto",
        "a4_echo_choice", "a4_choice_echo_end", "react_nessa_dark_1", "react_nessa_dark_2", "react_nessa_dark_3",
        "react_nessa_calm_1", "react_nessa_calm_2", "react_nessa_calm_3"]
# group -> (keys, voice); clip id = "vo_" + key + "_" + lang
# Endings (keys ending.<ending>.<n>, clip id ending_<ending>_<n>); speakers as in Gameplay/EndingsDirector.cs
ENDING_NARRATOR = ["ending_answer_%d" % i for i in range(1, 6)] + ["ending_surface_1", "ending_surface_2", "ending_surface_5"] + \
                  ["ending_undertow_1", "ending_undertow_2", "ending_undertow_3"]
ENDING_RUTH = ["ending_surface_3", "ending_surface_4"]          # Mum on the answering machine
ENDING_WATER = ["ending_undertow_4", "ending_undertow_5"]       # Adrian, the new voice in the water
GROUPS = {"react": (REACT, "adrian"), "adrian": (ADRIAN_STORY, "adrian"), "mimic": (MIMIC, "mimic"), "echo": (ECHO, "echo"),
          "narrator": (ENDING_NARRATOR, "narrator"), "ruth": (ENDING_RUTH, "ruth"), "water": (ENDING_WATER, "water")}
LANGS = ["en", "tr", "de", "fr", "es", "pt-BR", "ru", "zh-Hans", "ja", "ko"]
ESPEAK_VOICE = {"en": "en-us", "es": "es", "tr": "tr", "de": "de", "fr": "fr-fr", "pt-BR": "pt-br", "ru": "ru",
                "zh-Hans": "cmn", "ja": "ja", "ko": "ko"}
# Piper voices per character voice and language: (model folder/name, speaker index or None, rubberband pre-filter)
PIPER_VOICE = {
    "adrian": {"en": ("en-us-libritts-high", 646, "rubberband=pitch=0.95:formant=preserved,"),
               "es": ("es-carlfm-x-low", None, "rubberband=pitch=0.95:formant=preserved,")},
    "mimic": {"en": ("en-us-libritts-high", 513, ""), "fr": ("fr-siwis-medium", None, "")},
    "echo": {"en": ("en-us-libritts-high", 285, "rubberband=pitch=1.2:formant=shifted,"),
             "fr": ("fr-siwis-medium", None, "rubberband=pitch=1.2:formant=shifted,")},
    "narrator": {"en": ("en-us-libritts-high", 133, "rubberband=pitch=0.94:formant=preserved,"),
                 "fr": ("fr-siwis-medium", None, "rubberband=pitch=0.92:formant=preserved,")},
    "ruth": {"en": ("en-us-libritts-high", 703, "rubberband=pitch=0.95:formant=preserved,"),
             "fr": ("fr-siwis-medium", None, "rubberband=pitch=0.88:formant=preserved,")},
}
PIPER_VOICE["water"] = PIPER_VOICE["adrian"]                     # same Adrian voice, wet FX
ESPEAK_VARIANT = {"water": "adrian"}                             # espeak-ng variant if not the voice name
ESPEAK_PITCH = {"adrian": "44", "mimic": "50", "echo": "50", "narrator": "42", "ruth": "46", "water": "44"}
BASE_RATE = {"adrian": 0.9, "mimic": 0.85, "echo": 0.95, "narrator": 0.82, "ruth": 0.88, "water": 0.85}   # x default speed; raised only if a clip is too long
TARGET_LUFS = -18.0

# espeak-ng 1.52 reads Japanese kana only (kanji are spelled out as "Chinese letter"), so the
# Japanese lines are fed as a kana reading of the exact subtitle text (particles written as spoken).
JA_KANA = {
    "react_thunder_1": "ちかい。ちかすぎる。",
    "react_thunder_2": "すすめ。あれが のこす かげお みるな。",
    "react_thunder_3": "いっしゅん、すべてが みえた。みなければ よかった。",
    "react_dark_1": "くらすぎる。あかりが いる。",
    "react_dark_2": "あかりが きえると、なにかが いきお する。",
    "react_dark_3": "ひかりの なかに いろ、エイドリアン。",
    "react_oil_1": "ランタンの あぶらが きれかけている。",
    "react_oil_2": "あぶらだ。ほのおが きえる まえに、あぶらお みつけないと。",
    "react_presence_1": "ちかくに いる。みられているのが わかる。",
    "react_presence_2": "はしるな。はしるな。はしる おとお ききつける。",
    "react_presence_3": "ひかりの ほうえ もどれ。いますぐ。",
    "react_sanity_1": "さっきまで、あれわ なかった。",
    "react_sanity_2": "ネッサ？ ちがう。あのこの こえじゃない。",
    "react_sanity_3": "ての ふるえが とまらない。",
    "a1_adrian_start": "あの うたわ、ここから...",
    "a1_adrian_nessa": "きこえなかった。きこえ...",
    "a2_adrian_tent": "ねてたんだ。ほんとうに。",
    "a3_adrian_drain": "あの じこくなら、しってる。",
    "a3_adrian_tree": "かあさんわ... クレインだった。",
    "a3_answer": "ネッサ！ ここだ！ いま いく！",
    "a1_mimic_first": "ねむれ、ちいさな しお、つきが みちびく... おりておいで、エイドリアン。みずわ あたたかいよ。",
    "a1_boxes_mimic": "ねむれ、ちいさな しお、つきが みちびく...",
    "a2_mimic_water": "もう あるかなくて いいよ、エイドリアン。みずの なかに よこに なって。",
    "a2_mimic_gate": "きりお ぬけて、エイドリアン。いえわ きりの むこうだよ。",
    "a2_end_mimic": "もう ひきかえせないよ。したえ いくだけ。",
    "a3_mimic_square": "ここでわ みんな ねむっているよ、エイドリアン。あなたも ねむって いいんだよ。",
    "a3_silent_mimic": "しーっ。この まえと おんなじ。",
    "a4_mimic_window": "みて、エイドリアン。きれいでしょう？ もっと みていて。",
    "a4_mimic_choice": "ただしく うたって、エイドリアン。そうしたら、ここに いられるよ。",
    "a4_choice_mimic_end": "ほら。これで もう、にどと きかなくて いい。",
    "react_mimic_sanity_1": "エイドリアン... すごく つかれた かおお してる。わたしと やすもう。",
    "react_mimic_sanity_2": "どうして あるきつづけるの？ わたしわ ここに いるのに。",
    "react_mimic_sanity_3": "ねむれ、ちいさな しお... つづきわ おぼえているでしょう。",
    "react_mimic_dark_1": "あかりなんて おいていって、エイドリアン。めが いたくなるだけだよ。",
    "react_mimic_dark_2": "わたしと くらやみに いて。ここわ しずかだよ。",
    "react_mimic_dark_3": "しーっ。もう だれにも みえないよ。",
    "a1_echo_first": "ねむれ、ちいさな そば... こっちだよ、エイドリアン！",
    "a1_boxes_echo": "ねむれ、ちいさな そば、つきが みちびく...",
    "a2_echo_lanterns": "ランタンお かぞえて、エイドリアン！ ひとつ、ふたつ、みっつ...",
    "a2_echo_dark": "ここわ くらいよ。あかりお あげて、ついてきて。",
    "a2_echo_cove": "きりわ だめ！ こっちだよ、エイドリアン、ボートの ほう！",
    "a2_end_echo": "もう すこしで みつけて くれたのに。こいで、エイドリアン。こぎつづけて。",
    "a3_echo_feet": "わたしの あしあと、あかりで ひかってるでしょ！ たどってきて、エイドリアン。",
    "a3_echo_mirror": "おおきな かがみお みて、エイドリアン。おねがい。",
    "a3_mirror_call": "エイドリアン！ エイドリアーン！",
    "a3_end_echo": "かいだんお おりて、エイドリアン。いちばん したに いるよ。",
    "a4_echo_bright": "ここ、すごく あかるい！ はまべみたい。",
    "a4_tape_auto": "ネッサです。うたお ろくおん します...",
    "a4_echo_choice": "わたしの うたいかたで、エイドリアン。そうしたら、おうちに かえれる。",
    "a4_choice_echo_end": "こたえて くれた。きこえたよ、エイドリアン。ちゃんと、きこえた。",
    "react_nessa_dark_1": "こわがらないで、エイドリアン。わたしの こえに ついてきて。",
    "react_nessa_dark_2": "まだ ここに いるよ。くらやみにわ、つれていかせない。",
    "react_nessa_dark_3": "もう いちど、あかりお みつけて。まってるから。",
    "react_nessa_calm_1": "そう、その まま。いきお して、エイドリアン。",
    "react_nessa_calm_2": "また、しずかに なったね。すすんで。",
    "react_nessa_calm_3": "よかった。さあ、わたしお みつけに きて。",
    "ending_answer_1": "こたえられた よびごえわ、とどめて おけない。",
    "ending_answer_2": "こえわ ひとつ、また ひとつと みずお はなれて いった。さいしょわ マリソル。いちばん ながく まって いたから。",
    "ending_answer_3": "マーシフル レクイエムごうの ふなのりたち。だいだい ささげられた こどもたち。",
    "ending_answer_4": "バネッサわ さいごの さいごまで まって いた。かれが くると たしかめる ために。",
    "ending_answer_5": "きりの ない はまべお、ふたりの こどもが てお つないで いええ かえって いく。",
    "ending_surface_1": "よあけと ともに、エイドリアンわ じぶんの ボートで めお さました。きりわ きえて いた。",
    "ending_surface_2": "オルゴールわ ひざの うえに あった。それが なる ことわ、にどと なかった。",
    "ending_surface_3": "エイドリアン、かあさんよ。やねうらで おばあちゃんの はこお みつけたの。あの うたの ことで、あなたに はなして いない ことが あるの。",
    "ending_surface_4": "あなたお せめた ことなんて いちども ないのよ。いちども。おりかえし でんわ して。おねがい、でんわ して。",
    "ending_surface_5": "かれわ その メッセージお けさなかった。いまでも、よるに ききかえす ことが ある。",
    "ending_undertow_1": "がっしょうが みちる ことわ ない。ただ ふえて いく だけだ。",
    "ending_undertow_2": "どこか べつの かいがんで、べつの なつに、ひとりの しょうねんが テントで ねむって いる。",
    "ending_undertow_3": "きりわ さんじ じゅうななふんに おりる。",
    "ending_undertow_4": "やあ。おれだよ。こわがらなくて いい。",
    "ending_undertow_5": "みずの ところまで おいで。したわ あたたかいよ。",
}
# Other spoken-text fixes (the subtitle stays as written): espeak-ng reads "03:17" in Chinese as 37 and in Korean
# with Sino-Korean hours, so the time is spelled out.
TEXT_OVERRIDE = {
    ("zh-Hans", "ending_undertow_3"): "雾在三点十七分降下。",
    ("ko", "ending_undertow_3"): "안개는 세 시 십칠 분에 내려앉는다.",
}

VARIANTS = {
"adrian": """// Undertow: Adrian, adult man, frightened, quiet, close-mic (custom variant for espeak-ng 1.52.0)
// lower/narrower pitch range than the default male (82 118), slight breath noise, slightly more flutter (value*32; default 64 = 2)
language variant
name adrian
gender male
pitch 82 112
flutter 3
formant 0 100  90 100
formant 1  96  96 100
formant 2  96  92 100
formant 3  96  85 100
formant 4  95  75 100
formant 5  95  65 100
formant 6 100  45 100
formant 7 100  35 100
formant 8 100  30 100
voicing 85
breath   16  13  10   7   4   2
breathw 150 150 200 200 400 400
consonants 90 80
""",
"mimic": """// Undertow: Mimic, adult woman imitating a girl, soft and breathy (custom variant for espeak-ng 1.52.0)
language variant
name mimic
gender female
pitch 170 240
flutter 2
formant 0 115  80 150
formant 1 118  80 170
formant 2 108  70 150
formant 3 115  65 150
formant 4 112  60 150
formant 5 112  50 150
formant 6 105  40 150
formant 7 110  30 150
formant 8 110  25 150
voicing 70
breath   30  26  20  14   8   4
breathw 150 150 200 200 400 400
consonants 75 65
""",
"echo": """// Undertow: Echo (Nessa), girl of about 8: high pitch, shorter vocal tract (formants raised), light breath
language variant
name echo
gender female
pitch 245 330
flutter 1
formant 0 125  80 150
formant 1 128  85 170
formant 2 124  75 150
formant 3 122  70 150
formant 4 120  60 150
formant 5 120  50 150
formant 6 112  40 150
formant 7 112  30 150
formant 8 112  25 150
voicing 80
breath   20  16  12   8   5   3
breathw 150 150 200 200 400 400
consonants 80 70
""",
"narrator": """// Undertow: ending narrator, calm, low and intimate woman's voice (alto), breathy, soft consonants
language variant
name narrator
gender female
pitch 150 195
flutter 1
formant 0 110  85 150
formant 1 112  85 170
formant 2 104  75 150
formant 3 108  65 150
formant 4 108  55 150
formant 5 108  45 150
formant 6 100  35 150
formant 7 105  30 150
formant 8 105  25 150
voicing 75
breath   24  20  16  11   7   4
breathw 150 150 200 200 400 400
consonants 75 65
""",
"ruth": """// Undertow: Ruth (Mum), woman in her fifties, warm and tired: lower female pitch, more flutter
language variant
name ruth
gender female
pitch 160 215
flutter 4
formant 0 110  80 150
formant 1 115  85 170
formant 2 103  75 150
formant 3 110  70 150
formant 4 108  65 150
formant 5 108  55 150
formant 6 100  45 150
formant 7 105  35 150
formant 8 105  30 150
voicing 85
breath   12  10   8   6   4   2
breathw 150 150 200 200 400 400
consonants 85 75
""",
}

# Post-processing per character voice ({pre} = optional Piper pitch filter, {fade_st} = fade-out start).
FX = {
    # Close-mic, dark wooden space: gentle high/low-pass, warm low-mids, slightly darker presence, light
    # compression (tension), short early reflections (small wooden room), short fades.
    "adrian": ("[0:a]{pre}aresample=44100,highpass=f=85,lowpass=f=6800,"
               "equalizer=f=200:t=q:w=0.9:g=2,equalizer=f=3000:t=q:w=1.2:g=-1.5,"
               "acompressor=threshold=0.1:ratio=2.5:attack=5:release=120,"
               "adelay=40:all=1,apad=pad_dur={pad},"
               "aecho=0.9:0.6:13|23|37|53|79|113:0.22|0.17|0.12|0.08|0.05|0.03,"
               "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[out]"),
    # Uncanny false Vanessa: soft/airy EQ, a quieter copy detuned by +31 cents and delayed 23 ms (chorus),
    # then a longer, wetter reverb-like echo so it sounds wrong.
    "mimic": ("[0:a]{pre}aresample=44100,highpass=f=120,lowpass=f=7500,equalizer=f=4500:t=q:w=1:g=2,"
              "asplit=2[m][c];[c]rubberband=pitch=1.018:formant=preserved,adelay=23:all=1,volume=0.45[c2];"
              "[m][c2]amix=inputs=2:normalize=0,adelay=40:all=1,apad=pad_dur={pad},"
              "aecho=0.85:0.7:43|79|127|191|277|383:0.3|0.24|0.18|0.12|0.08|0.05,"
              "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[out]"),
    # Nessa heard from afar: thinner band (distance), lower direct level, long soft echo tail.
    "echo": ("[0:a]{pre}aresample=44100,highpass=f=220,lowpass=f=5200,equalizer=f=1500:t=q:w=1:g=1.5,"
             "adelay=40:all=1,apad=pad_dur={pad},"
             "aecho=0.7:0.8:110|230|360|510|690:0.42|0.3|0.2|0.13|0.08,"
             "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[out]"),
    # Ending narrator: dry and intimate (close mic), warm low end, softened highs, gentle compression, a faint small room.
    "narrator": ("[0:a]{pre}aresample=44100,highpass=f=70,lowpass=f=8000,"
                 "equalizer=f=180:t=q:w=1:g=2.5,equalizer=f=5000:t=q:w=1:g=-2,"
                 "acompressor=threshold=0.1:ratio=2:attack=10:release=200,"
                 "adelay=40:all=1,apad=pad_dur={pad},aecho=0.9:0.5:19|37|61|97:0.12|0.08|0.05|0.03,"
                 "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[out]"),
    # Ruth on an answering machine: telephone band (300-3400 Hz, steep), mid boost, hard compression, soft
    # saturation, plus a little tape hiss (pink noise, 1.5-8 kHz) under the whole clip.
    "ruth": ("[0:a]{pre}aresample=44100,highpass=f=300,highpass=f=300,lowpass=f=3400,lowpass=f=3400,"
             "equalizer=f=1000:t=q:w=1:g=3,acompressor=threshold=0.15:ratio=4:attack=3:release=60,"
             "asoftclip=type=tanh,adelay=40:all=1,apad=pad_dur={pad},"
             "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[v];"
             "anoisesrc=color=pink:amplitude=0.03:sample_rate=44100:duration={noise_d:.2f}:seed=317,"
             "highpass=f=1500,lowpass=f=8000,volume=0.25[n];[v][n]amix=inputs=2:normalize=0:duration=first[out]"),
    # Adrian as the new voice in the water: Adrian's voice, darker (low-pass 5.5 kHz), Mimic-like chorus and wet echo.
    "water": ("[0:a]{pre}aresample=44100,highpass=f=80,lowpass=f=5500,"
              "asplit=2[m][c];[c]rubberband=pitch=1.018:formant=preserved,adelay=23:all=1,volume=0.45[c2];"
              "[m][c2]amix=inputs=2:normalize=0,adelay=40:all=1,apad=pad_dur={pad},"
              "aecho=0.85:0.7:43|79|127|191|277|383:0.3|0.24|0.18|0.12|0.08|0.05,"
              "afade=t=in:d=0.02,afade=t=out:st={fade_st:.3f}:d={fade_d}[out]"),
}
PAD = {"adrian": 0.45, "mimic": 1.0, "echo": 1.4, "narrator": 0.5, "ruth": 0.4, "water": 1.0}
# fade-out: (starts this long before d + 0.04 + PAD, lasts)
FADE = {"adrian": (0.15, 0.15), "mimic": (0.35, 0.3), "echo": (0.35, 0.4), "narrator": (0.2, 0.2), "ruth": (0.2, 0.2),
        "water": (0.35, 0.3)}


def run(cmd, **kw):
    return subprocess.run(cmd, check=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE, **kw)


def read_lines(project, lang, newkeys):
    path = os.path.join(project, "Assets/_Project/Resources/Undertow/Loc", lang + ".txt")
    def clip_id(k):
        return k[len("voice."):] if k.startswith("voice.") else k.replace(".", "_")
    out = {}
    for k, v in newkeys.items():
        if lang in v:
            out[clip_id(k)] = v[lang]
    with open(path, encoding="utf-8-sig") as f:
        for line in f:
            m = re.match(r"\s*([A-Za-z0-9_.]+)\s*=\s*(.*?)\s*$", line)
            if m and (m.group(1).startswith("voice.") or m.group(1).startswith("ending.")):
                out[clip_id(m.group(1))] = m.group(2)
    return out


def clean(text):
    return text.replace("\\n", " ").replace("……", "...").replace("…", "...").strip()


def read_wav(path):
    with wave.open(path, "rb") as w:
        sr, ch, n = w.getframerate(), w.getnchannels(), w.getnframes()
        x = np.frombuffer(w.readframes(n), dtype=np.int16).astype(np.float64) / 32768.0
    if ch > 1:
        x = x.reshape(-1, ch).mean(1)
    return x, sr


def trim_wav(src, dst):
    x, sr = read_wav(src)
    peak = float(np.max(np.abs(x))) if len(x) else 0.0
    if peak < 1e-3:
        raise RuntimeError("synth produced silence: " + src)
    idx = np.nonzero(np.abs(x) > max(peak * 0.03, 1e-3))[0]
    a = max(0, idx[0] - int(0.03 * sr)); b = min(len(x), idx[-1] + int(0.08 * sr))
    y = (np.clip(x[a:b], -1, 1) * 32767).astype(np.int16)
    with wave.open(dst, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(y.tobytes())
    return (b - a) / sr


def synth(tts, voice, lang, text, rate, out_wav):
    pv = PIPER_VOICE[voice].get(lang)
    if pv:
        name, spk, _ = pv
        cmd = [os.path.join(tts, "ext/piper_linux_x86_64/piper/piper"),
               "--model", os.path.join(tts, "ext/voice-" + name, name + ".onnx"),
               "--length_scale", "%.3f" % (1.0 / rate), "--output_file", out_wav]
        if spk is not None:
            cmd += ["--speaker", str(spk)]
        run(cmd, input=text.encode("utf-8"))
    else:
        env = dict(os.environ, ESPEAK_DATA_PATH=os.path.join(tts, "build-espeak"))
        run([os.path.join(tts, "build-espeak/src/espeak-ng"), "-v", ESPEAK_VOICE[lang] + "+" + ESPEAK_VARIANT.get(voice, voice),
             "-s", str(int(round(175 * rate))), "-p", ESPEAK_PITCH[voice], "-g", "2", "-w", out_wav, "--", text], env=env)


def loudness(path):
    p = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=peak=true",
                        "-f", "null", "-"], stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
    m = re.findall(r"I:\s+(-?[\d.]+) LUFS", p.stderr)
    return float(m[-1]) if m else None


FADE_END = {v: f[1] - f[0] for v, f in FADE.items()}    # fade-out end relative to d + 0.04 + PAD


def encode(mid, d, voice, out_ogg):
    """-18 LUFS gain + limiter + Vorbis; cuts the silent samples that aecho flushes after the fade-out."""
    gain = TARGET_LUFS - loudness(mid)
    end = d + 0.04 + PAD[voice] + FADE_END[voice] + 0.01
    run(["ffmpeg", "-hide_banner", "-y", "-v", "error", "-i", mid, "-af",
         "atrim=end=%.3f,volume=%.2fdB,alimiter=limit=0.85:attack=3:release=40:level=0" % (end, gain),
         "-ac", "1", "-ar", "44100", "-c:a", "libvorbis", "-q:a", "5", out_ogg])


def reencode(tts, outdir, voice, lang, key):
    """Re-run only the loudness/trim/encode step from the kept intermediate files of the last synthesis."""
    work = os.path.join(tts, "work/clips")
    for tag in ("%s_%s" % (lang, key), "%s_%s" % (lang, key[len("react_"):])):
        trm = os.path.join(work, tag + "_trim.wav"); mid = os.path.join(work, tag + "_mid.wav")
        if os.path.exists(trm) and os.path.exists(mid):
            x, sr = read_wav(trm)
            encode(mid, len(x) / sr, voice, os.path.join(outdir, "vo_%s_%s.ogg" % (key, lang)))
            return True
    return False


def max_dur(key):
    return 5.0 if key.startswith("react_") else (16.0 if key.startswith("ending_") else 12.0)


def make_clip(tts, work, outdir, voice, lang, key, text):
    tts_text = JA_KANA[key] if lang == "ja" else TEXT_OVERRIDE.get((lang, key), clean(text))
    out_ogg = os.path.join(outdir, "vo_%s_%s.ogg" % (key, lang))
    tag = "%s_%s" % (lang, key)
    base = BASE_RATE[voice]
    for rate in [base, max(base, 1.0), 1.1, 1.2]:
        raw = os.path.join(work, tag + "_raw.wav"); trm = os.path.join(work, tag + "_trim.wav")
        mid = os.path.join(work, tag + "_mid.wav")
        synth(tts, voice, lang, tts_text, rate, raw)
        d = trim_wav(raw, trm)
        pv = PIPER_VOICE[voice].get(lang)
        fx = FX[voice].format(pre=pv[2] if pv else "", pad=PAD[voice], fade_d=FADE[voice][1], noise_d=d + 2.0,
                              fade_st=max(0.0, d + 0.04 + PAD[voice] - FADE[voice][0]))
        run(["ffmpeg", "-hide_banner", "-y", "-v", "error", "-i", trm, "-filter_complex", fx, "-map", "[out]",
             "-ac", "1", "-ar", "44100", "-c:a", "pcm_f32le", mid])
        encode(mid, d, voice, out_ogg)
        dur = float(run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0",
                         out_ogg]).stdout.decode().strip())
        if dur <= max_dur(key) - 0.05:
            break
    return out_ogg, rate, tts_text


def check(path):
    p = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "stream=sample_rate,channels,codec_name",
                        "-of", "json", path], stdout=subprocess.PIPE, text=True)
    st = json.loads(p.stdout)["streams"][0]
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-ac", "1", "-"],
                         stdout=subprocess.PIPE).stdout
    x = np.frombuffer(raw, dtype=np.float32)
    sr = int(st["sample_rate"])
    peak = float(np.max(np.abs(x))) if len(x) else 0.0
    rms = float(np.sqrt(np.mean(x.astype(np.float64) ** 2))) if len(x) else 0.0
    clip = int(np.sum(np.abs(x) >= 0.999))
    return {"file": os.path.basename(path), "codec": st["codec_name"], "sr": sr, "ch": int(st["channels"]),
            "dur": len(x) / sr, "peak_db": 20 * np.log10(max(peak, 1e-9)), "rms_db": 20 * np.log10(max(rms, 1e-9)),
            "clipped": clip, "lufs": loudness(path)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--tts", default="/home/claude/tts")
    ap.add_argument("--project", required=True)
    ap.add_argument("--newkeys", default="", help="optional JSON {key: {lang: text}} for keys not yet in Loc/*.txt")
    ap.add_argument("--langs", default=",".join(LANGS))
    ap.add_argument("--groups", default="react,adrian,mimic,echo")
    ap.add_argument("--key-prefix", default="", help="only keys starting with one of these comma-separated prefixes")
    ap.add_argument("--check-only", action="store_true")
    ap.add_argument("--reencode", action="store_true", help="only redo loudness/trim/encode from work/clips")
    a = ap.parse_args()
    langs = [l for l in a.langs.split(",") if l]
    outdir = os.path.join(a.project, "Assets/_Project/Resources/Undertow/Audio")
    work = os.path.join(a.tts, "work/clips"); os.makedirs(work, exist_ok=True)
    for name, text in VARIANTS.items():
        with open(os.path.join(a.tts, "build-espeak/espeak-ng-data/voices/!v", name), "w", encoding="utf-8") as f:
            f.write(text)
    newkeys = {}
    if a.newkeys:
        with open(a.newkeys, encoding="utf-8") as f:
            newkeys = json.load(f)
    jobs = []
    for lang in langs:
        lines = read_lines(a.project, lang, newkeys)
        for g in a.groups.split(","):
            keys, voice = GROUPS[g]
            for key in keys:
                if a.key_prefix and not any(key.startswith(x) for x in a.key_prefix.split(",")):
                    continue
                if key not in lines:
                    print("MISSING", lang, key); continue
                jobs.append((voice, lang, key, lines[key]))
    if a.reencode:
        with ThreadPoolExecutor(2) as ex:
            res = list(ex.map(lambda j: reencode(a.tts, outdir, j[0], j[1], j[2]), jobs))
        print("re-encoded %d of %d clips" % (sum(res), len(res)))
    elif not a.check_only:
        with ThreadPoolExecutor(2) as ex:
            futs = [ex.submit(make_clip, a.tts, work, outdir, v, l, k, t) for v, l, k, t in jobs]
            for f in futs:
                ogg, rate, tt = f.result()
                print("made %-40s rate=%.2f  %s" % (os.path.basename(ogg), rate, tt))
    bad = 0
    for v, l, k, t in jobs:
        r = check(os.path.join(outdir, "vo_%s_%s.ogg" % (k, l)))
        ok = (r["sr"] == 44100 and r["ch"] == 1 and 0.8 <= r["dur"] <= max_dur(k) and r["clipped"] == 0
              and r["peak_db"] < -0.5 and r["rms_db"] > -45 and r["lufs"] is not None and abs(r["lufs"] - TARGET_LUFS) < 1.5)
        bad += 0 if ok else 1
        print("%s %-40s %-6s %s %d Hz ch%d %.2f s peak %.1f dBFS rms %.1f dB %s LUFS clipped=%d" % (
            "OK " if ok else "BAD", r["file"], v, r["codec"], r["sr"], r["ch"], r["dur"], r["peak_db"], r["rms_db"],
            "%.1f" % r["lufs"] if r["lufs"] is not None else "?", r["clipped"]))
    print("checked %d clips, %d bad" % (len(jobs), bad))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
