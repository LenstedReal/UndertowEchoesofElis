namespace Undertow.Logic
{
    /// <summary>
    /// Act IV (2.0) — The Sunken Temple, under the fog. The guardian statue has let its trident fall: the prongs
    /// went through the temple doors and opened them. Inside, the sea hangs overhead like a ceiling.
    ///  1. Forecourt: the fallen trident, big diver's boot prints going in ahead of Elis.
    ///  2. Narthex (safe light, prism, the pedestal) → Burnt Hall (Dad got this far in 2004) → the Crossing:
    ///     a shaft of light caught by four mirrors (turned 1-2-3-1 times, as their scratches show; a chain
    ///     swings them all back to the start) → the Whale Gallery and its green lens.
    ///  3. Taking the lens, the masked diver catches Elis. His helmet camera shows moss on her face. He lifts
    ///     the mask: Callum, grown up. From here he follows her.
    ///  4. The Descent, Hester Merrow's alcove (the Keeper was a girl who stayed so her father could go),
    ///     the Altar of Voices: the prism in the altar bowl, the beam lands, the children sing, the Keeper wakes.
    ///  5. The chase up the Tide Stair and the flooded cistern to the sea door; Callum's lamp dies on the way.
    ///  6. The Threshold: the fog gate and the light beyond it. The Keeper holds Callum. Elis gives Hester the
    ///     music box (Homecoming or Sister, by the rest of the story) or runs into the light alone (Keeper).
    /// Act4Dressing builds the place, Act4Director plays the story moments.
    /// </summary>
    public static class Act4Content
    {
        public static readonly int[] MirrorAnswers = { 1, 2, 3, 1 };
        public static readonly V2 BeamSource = new V2(10f, 26f);
        public static readonly V2[] MirrorPos = { new V2(-3f, 32f), new V2(23f, 40f), new V2(-3f, 48f), new V2(23f, 53.5f) };
        public static readonly V2 LensPos = new V2(10f, 66f);
        public static readonly V2 AltarPos = new V2(10f, 100.4f);

        // the story places (Act4Dressing and Act4Director share them)
        public static readonly V2 StatuePos = new V2(19.5f, -8f);
        public const float StatuePlinth = 1.2f;
        public static readonly V2 SpearPoint = new V2(16.2f, -3.9f);
        public static readonly V2 ShrinePos = new V2(16.2f, 83f);
        public static readonly V2 SeaDoorPos = new V2(42f, 127.7f);
        public static readonly V2 GatePos = new V2(42f, 147f);
        public static readonly V2 HesterHold = new V2(36.6f, 139.2f);
        public const float TideFloor = 1.4f;     // the cistern
        public const float GateFloor = 4.6f;     // the sea door and the Threshold

        public static ActDef Build()
        {
            var a = new ActDef
            {
                Id = 4,
                SceneName = "ActIV_SunkenTemple",
                Spawn = new V2(9.0f, -31.0f),
                SpawnYaw = 0f,
                FogDistance = 26f,
                FogColor = new[] { 0.09f, 0.26f, 0.28f },
                Moon = 0f,
                Ambience = "amb_temple",
                EndFlag = "a4_end",
            };

            // ---------------------------------------------------------------- rooms (ids of 1.0 kept where they still mean the same place)
            a.AddRoom("a4_court", -4, -34, 28, 34, 0, RoomKind.Temple, r => { r.Ceil = false; r.Surface = Surface.Stone; r.Ambient = 0.32f; r.Landmark = "statue"; });
            a.AddRoom("a4_nave", 0, 0, 18, 14, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 6f; r.Surface = Surface.Stone; r.Ambient = 0.34f; r.Safe = true; r.Landmark = "columns"; });
            a.AddRoom("a4_hall", 6, 14, 6, 10, 0, RoomKind.Hall, r => { r.Ceil = true; r.CeilH = 4.6f; r.Surface = Surface.Stone; r.Ambient = 0.24f; r.Landmark = "burned"; });
            a.AddRoom("a4_cross", 0, 24, 20, 34, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 9f; r.Surface = Surface.Stone; r.Ambient = 0.28f; r.Landmark = "columns"; });
            a.AddRoom("a4_m1r", -6, 27, 6, 10, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 5f; r.Surface = Surface.Stone; r.Ambient = 0.24f; });
            a.AddRoom("a4_m2r", 20, 35, 6, 10, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 5f; r.Surface = Surface.Stone; r.Ambient = 0.24f; });
            a.AddRoom("a4_m3r", -6, 43, 6, 10, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 5f; r.Surface = Surface.Stone; r.Ambient = 0.24f; });
            a.AddRoom("a4_m4r", 20, 48, 6, 10, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 5f; r.Surface = Surface.Stone; r.Ambient = 0.24f; });
            a.AddRoom("a4_gal", -2, 58, 24, 18, 0, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 10f; r.Surface = Surface.Stone; r.Ambient = 0.3f; r.SeaView = true; r.Landmark = "whale"; });
            a.AddRoom("a4_ramp", 7, 76, 6, 14, 0, RoomKind.Hall, r => { r.FloorTo = -1.6f; r.Ceil = true; r.CeilH = 4.8f; r.Surface = Surface.Stone; r.Ambient = 0.26f; });
            a.AddRoom("a4_shrine", 13, 80, 4, 6, -0.8f, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 3.2f; r.Surface = Surface.Stone; r.Ambient = 0.3f; r.Landmark = "shrine"; });
            a.AddRoom("a4_altar", 0, 90, 20, 18, -1.6f, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 10f; r.Surface = Surface.Stone; r.Ambient = 0.32f; r.Landmark = "altar"; });
            // the way up: sealed until the altar wakes, then the chase
            a.AddRoom("a4_tide1", 20, 98.5f, 18, 3, -1.6f, RoomKind.Hall, r => { r.FloorTo = TideFloor; r.RampAlongX = true; r.Ceil = true; r.CeilH = 3.6f; r.Surface = Surface.Stone; r.Ambient = 0.22f; });
            a.AddRoom("a4_tide2", 38, 94, 8, 12, TideFloor, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 5f; r.Surface = Surface.Shallow; r.Ambient = 0.24f; r.Water = TideFloor + 0.1f; r.Landmark = "cistern"; });
            a.AddRoom("a4_tide3", 40, 106, 4, 18, TideFloor, RoomKind.Hall, r => { r.FloorTo = GateFloor; r.Ceil = true; r.CeilH = 3.6f; r.Surface = Surface.Stone; r.Ambient = 0.22f; });
            a.AddRoom("a4_seadoor", 39, 124, 6, 4, GateFloor, RoomKind.Hall, r => { r.Ceil = true; r.CeilH = 3.4f; r.Surface = Surface.Stone; r.Ambient = 0.26f; });
            a.AddRoom("a4_gate", 30, 128, 24, 22, GateFloor, RoomKind.Temple, r => { r.Ceil = false; r.Surface = Surface.Stone; r.Ambient = 0.4f; r.Landmark = "gate"; });

            a.AddDoor("a4_court", "a4_nave", 9, 0, 4f, "arch");
            a.AddDoor("a4_nave", "a4_hall", 9, 14, 2.6f, "arch");
            a.AddDoor("a4_hall", "a4_cross", 9, 24, 3.2f, "arch");
            a.AddDoor("a4_m1r", "a4_cross", 0, 32, 8f, "arch");
            a.AddDoor("a4_m2r", "a4_cross", 20, 40, 8f, "arch");
            a.AddDoor("a4_m3r", "a4_cross", 0, 48, 8f, "arch");
            a.AddDoor("a4_m4r", "a4_cross", 20, 53, 9f, "arch");
            a.AddDoor("a4_gal", "a4_cross", 10, 58, 18f, "arch");
            a.AddDoor("a4_ramp", "a4_shrine", 13, 83.5f, 2f, "arch");
            a.AddDoor("a4_altar", "a4_tide1", 20, 100, 3f, "arch");
            a.AddDoor("a4_seadoor", "a4_gate", 42, 128, 2.4f, "arch");

            // the stone that seals the Tide Stair sinks when the altar wakes; the round sea door is pushed open by hand
            a.AddBlocker("a4_tideseal", 19.6f, 98.5f, 0.8f, 3f, "a4_altar", "stone");
            a.AddBlocker("a4_seadoor_b", 40.8f, 127.6f, 2.4f, 0.8f, "a4_door", "stone");

            // ---------------------------------------------------------------- forecourt and narthex
            a.AddItem("a4_spear", "a4_court", SpearPoint.X, SpearPoint.Z, ItemKind.Examine, i => { i.Flag = "a4_spear"; i.Height = 1.55f; i.Prop = "spearfall"; i.NoteStyle = "child"; i.Speaker = "adrian"; });
            a.AddItem("a4_chest", "a4_nave", 4.0f, 6.0f, ItemKind.Pickup, i => { i.Flag = "a4_prism"; i.Height = 0.8f; i.Prop = "chest"; i.Once = true; });
            a.AddItem("a4_raynote", "a4_nave", 14.0f, 8.0f, ItemKind.Note, i => { i.Flag = "a4_raynote"; i.Height = 1.05f; i.Prop = "pedestal"; i.NoteStyle = "carving"; });
            a.AddItem("a4_daniel", "a4_hall", 11.7f, 19.0f, ItemKind.Note, i => { i.Flag = "a4_daniel"; i.Height = 1.25f; i.Prop = "dadwall"; i.NoteStyle = "carving"; i.Yaw = -90f; i.Optional = true; });

            // ---------------------------------------------------------------- the crossing: the light puzzle
            string[] mid = { "a4_m1", "a4_m2", "a4_m3", "a4_m4" };
            string[] mroom = { "a4_m1r", "a4_m2r", "a4_m3r", "a4_m4r" };
            for (int m = 0; m < 4; m++)
            {
                int k = m;
                a.AddItem(mid[m], mroom[m], MirrorPos[m].X, MirrorPos[m].Z, ItemKind.Mirror, i =>
                {
                    i.Puzzle = "a4"; i.Index = k; i.Answer = MirrorAnswers[k]; i.Height = 1.4f; i.Prop = "mirror";
                });
            }
            // stuck? the old chain swings every mirror back to where it started (Act4Director does the turning)
            a.AddItem("a4_mreset", "a4_cross", 14.2f, 27.0f, ItemKind.Examine, i => { i.Flag = "a4_mreset"; i.Height = 1.3f; i.Prop = "mirrorchain"; i.NoteStyle = "child"; i.Speaker = "adrian"; i.Optional = true; });
            a.AddItem("a4_brazier1", "a4_cross", 10.0f, 44.0f, ItemKind.Brazier, i => { i.Flag = "a4_lit1"; i.Oil = Balance.BrazierCost; i.Height = 0.9f; i.Prop = "brazier"; i.Optional = true; });

            // ---------------------------------------------------------------- the whale gallery
            a.AddItem("a4_oil", "a4_gal", 1.0f, 61.0f, ItemKind.Oil, i => { i.Oil = 40f; i.Flag = "a4_oil"; i.Once = true; i.Height = 0.8f; i.Prop = "oilflask"; });
            a.AddItem("a4_lens", "a4_gal", LensPos.X, LensPos.Z, ItemKind.Pickup, i => { i.Flag = "a4_lens"; i.Need = new[] { "a4_m4" }; i.Height = 1.25f; i.Prop = "lens"; i.Once = true; });
            a.AddItem("a4_plaque", "a4_gal", 21.98f, 70.0f, ItemKind.Note, i => { i.Flag = "a4_plaque"; i.Height = 1.3f; i.Prop = "windowplaque"; i.NoteStyle = "carving"; i.Yaw = -90f; i.Optional = true; });
            a.AddItem("a4_voices", "a4_gal", 16.0f, 74.6f, ItemKind.Listen, i => { i.Puzzle = "a4v"; i.Flag = "a4_voices"; i.Height = 1.2f; i.Prop = "shellwall"; i.Optional = true; });
            a.AddItem("a4_brazier2", "a4_gal", 4.0f, 70.0f, ItemKind.Brazier, i => { i.Flag = "a4_lit2"; i.Oil = Balance.BrazierCost; i.Height = 0.9f; i.Prop = "brazier"; i.Optional = true; });
            a.AddItem("a4_boot", "a4_gal", 5.2f, 74.6f, ItemKind.Pickup, i => { i.Flag = "a4_boot"; i.Height = 0.2f; i.Prop = "welly"; i.Once = true; i.Optional = true; i.NoteStyle = "child"; i.Speaker = "adrian"; i.Achievement = "boot"; });

            // ---------------------------------------------------------------- the descent, Hester's alcove, the altar
            a.AddItem("a4_hester", "a4_shrine", ShrinePos.X, ShrinePos.Z, ItemKind.Examine, i => { i.Flag = "a4_hester"; i.Height = 0.9f; i.Prop = "hestershrine"; i.NoteStyle = "carving"; i.Speaker = "thorne"; i.Yaw = -90f; });
            a.AddItem("a4_drawing6", "a4_altar", 19.98f, 92.4f, ItemKind.Drawing, i => { i.Drawing = 6; i.Flag = "a4_drawing6"; i.Once = true; i.Height = 1.0f; i.Prop = "drawing"; i.Yaw = -90f; });
            a.AddItem("a4_tape", "a4_altar", 14.0f, 91.6f, ItemKind.Tape, i => { i.Flag = "a4_tape"; i.Height = 0.85f; i.Prop = "taperecorder"; i.Achievement = "cassette"; i.Speaker = "adrian"; i.NoteStyle = "tape"; });
            a.AddItem("a4_clip2022", "a4_altar", 2.2f, 92.2f, ItemKind.Note, i => { i.Flag = "clip_2022"; i.Height = 0.25f; i.Prop = "clipbottle"; i.NoteStyle = "document"; i.Optional = true; });
            a.AddItem("a4_brazier3", "a4_altar", 3.0f, 96.0f, ItemKind.Brazier, i => { i.Flag = "a4_lit3"; i.Oil = Balance.BrazierCost; i.Height = 0.9f; i.Prop = "brazier"; i.Optional = true; });
            a.AddItem("a4_altarstone", "a4_altar", AltarPos.X, AltarPos.Z, ItemKind.Altar, i =>
            {
                i.Flag = "a4_altar"; i.Height = 1.0f; i.Prop = "altar";
                i.Need = new[] { "a4_prism", "a4_lens", "a4_m1", "a4_m2", "a4_m3", "a4_m4" };
            });

            // ---------------------------------------------------------------- the way out and the last choice
            a.AddItem("a4_doorpush", "a4_seadoor", SeaDoorPos.X, SeaDoorPos.Z, ItemKind.Hatch, i => { i.Flag = "a4_door"; i.Need = new[] { "a4_altar" }; i.Height = 1.2f; i.Prop = "seadoor"; });
            a.AddItem("a4_choice_echo", "a4_gate", HesterHold.X + 0.2f, HesterHold.Z - 0.9f, ItemKind.Choice, i => { i.Puzzle = "altar"; i.Index = 1; i.Flag = "a4_end"; i.Need = new[] { "a4_door", "a1_musicbox" }; i.Height = 1.15f; i.Prop = "givebox"; });
            a.AddItem("a4_choice_mimic", "a4_gate", GatePos.X, GatePos.Z - 0.6f, ItemKind.Choice, i => { i.Puzzle = "altar"; i.Index = 2; i.Flag = "a4_end"; i.Need = new[] { "a4_door" }; i.Height = 1.4f; i.Prop = "foggate"; });

            // ---------------------------------------------------------------- voices that come by themselves
            a.AddVoice("a4_elis_doors", VoiceKind.Adrian, 9.0f, -26.0f, v => { v.TriggerRoom = "a4_court"; v.Delay = 5f; });
            a.AddVoice("a4_elis_prints", VoiceKind.Adrian, 9.0f, -6.0f, v => { v.TriggerAt = new V2(9.0f, -6.0f); v.TriggerRadius = 4f; v.Delay = 0.4f; });
            a.AddVoice("a4_tamsin_sorry", VoiceKind.Echo, 15.0f, 11.5f, v => { v.TriggerRoom = "a4_nave"; v.Delay = 7f; v.Height = 1.1f; });
            a.AddVoice("a4_keeper_light", VoiceKind.Mimic, 10.0f, 56.0f, v => { v.TriggerRoom = "a4_cross"; v.Delay = 14f; v.Height = 3.5f; v.UnlessFlag = "a4_m4"; });
            a.AddVoice("a4_mimic_window", VoiceKind.Mimic, 23.5f, 68.0f, v => { v.TriggerRoom = "a4_gal"; v.Delay = 5f; v.Height = 2.5f; v.UnlessFlag = "a4_lens"; });
            a.AddVoice("a4_callum_hester", VoiceKind.Callum, 13.4f, 83.5f, v => { v.TriggerRoom = "a4_shrine"; v.WhenFlag = "a4_caught"; v.Delay = 2.5f; });
            a.AddVoice("a4_keeper_shrine", VoiceKind.Mimic, 16.4f, 85.2f, v => { v.TriggerRoom = "a4_shrine"; v.WhenFlag = "a4_hester"; v.Delay = 1.5f; v.Height = 1.0f; });
            a.AddVoice("a4_tape_auto", VoiceKind.Adrian, 14.0f, 91.6f, v => { v.TriggerRoom = "a4_altar"; v.Delay = 1.0f; v.SetsFlag = "a4_tape_heard"; });
            a.AddVoice("a4_callum_tape", VoiceKind.Callum, 12.0f, 92.0f, v => { v.TriggerRoom = "a4_altar"; v.WhenFlag = "a4_tape"; v.UnlessFlag = "a4_altar"; v.Delay = 3f; });
            a.AddVoice("a4_callum_mum", VoiceKind.Callum, 10.0f, 96.0f, v => { v.TriggerRoom = "a4_altar"; v.WhenFlag = "a4_caught"; v.UnlessFlag = "a4_altar"; v.Delay = 24f; });

            // ---------------------------------------------------------------- the order of things
            a.AddGoal("a4_spear", SpearPoint.X, SpearPoint.Z);
            a.AddGoal("a4_prism", 4.0f, 6.0f);
            a.AddGoal("a4_raynote", 14.0f, 8.0f);
            a.AddGoal("a4_m1", MirrorPos[0].X, MirrorPos[0].Z);
            a.AddGoal("a4_m2", MirrorPos[1].X, MirrorPos[1].Z);
            a.AddGoal("a4_m3", MirrorPos[2].X, MirrorPos[2].Z);
            a.AddGoal("a4_m4", MirrorPos[3].X, MirrorPos[3].Z);
            a.AddGoal("a4_lens", LensPos.X, LensPos.Z);
            a.AddGoal("a4_hester", ShrinePos.X, ShrinePos.Z);
            a.AddGoal("a4_altar", AltarPos.X, AltarPos.Z);
            a.AddGoal("a4_door", SeaDoorPos.X, SeaDoorPos.Z);
            a.AddGoal("a4_end", HesterHold.X, HesterHold.Z);

            a.CheckpointFlags.AddRange(new[] { "a4_prism", "a4_m2", "a4_m4", "a4_lens", "a4_caught", "a4_altar", "a4_door" });
            return a;
        }
    }
}
