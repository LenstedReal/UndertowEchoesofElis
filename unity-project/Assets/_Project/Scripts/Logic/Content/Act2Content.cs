namespace Undertow.Logic
{
    /// <summary>
    /// Act II — The Ship Graveyard (2.0). Years pass outside while Elis walks: the wrecks of every era lie in the fog,
    /// from the galleon's jolly boat on the landing to the family's own yacht, the Vera, which Dad found here in 1999.
    /// Route along +z: landing → plank walk (Tamsin's first glimpse) → the Good Hope, one lantern →
    /// rope bridge up to Dad's camp on a hulk (the Vera, his tent, his logbook) → gangplank down to the Fallen Mast
    /// (two crates into the starboard ring, reset lever) → the Keeper's water (wading, her belt, the tall lady) →
    /// the Constance, three lanterns, beside Tamsin's own 1893 lugger → the dark passage → the Meridian's hold,
    /// two lanterns → the bell hulk under the dead lighthouse (La Do Mi wakes the lamp) → the Keeper's room →
    /// the fork: the fog gate (the Keeper) or Tamsin's cove (a post with every child's name, the last one Elis).
    /// Walkways are at y = 0, the sea at -0.7, Dad's hulk deck at +1.5, the Keeper's water at -0.95 (wading).
        /// Footsteps change with the ground: sand and mud on the beaches, wet boards, the shallows, a trawler's steel deck.
    /// </summary>
    public static class Act2Content
    {
        public static ActDef Build()
        {
            var a = new ActDef
            {
                Id = 2,
                SceneName = "ActII_ShipGraveyard",
                Spawn = new V2(6.0f, 4.5f),
                SpawnYaw = 0f,
                FogDistance = 22f,
                FogColor = new[] { 0.26f, 0.32f, 0.36f },
                Moon = 0.8f,
                Ambience = "amb_graveyard",
                EndFlag = "a2_left",
            };

            // ---- the landing and the first walk
            a.AddRoom("a2_boat", 0, 0, 12, 16, 0, RoomKind.Shore, r => { r.Surface = Surface.Sand; r.Ambient = 0.5f; r.SeaView = true; });
            a.AddRoom("a2_g1", 4, 16, 4, 20, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.42f; });
            a.AddRoom("a2_b", -2, 36, 16, 16, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.42f; r.Landmark = "lanterns1"; });

            // ---- rope bridge up to Dad's camp on the hulk (deck at +1.5), gangplank back down
            a.AddRoom("a2_g2", 5, 52, 2.5f, 14, 0, RoomKind.Grave, r => { r.FloorTo = 1.5f; r.Surface = Surface.WetWood; r.Ambient = 0.4f; r.Landmark = "ropebridge"; });
            a.AddRoom("a2_camp", 0, 66, 11, 13, 1.5f, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.46f; r.SeaView = true; r.Landmark = "vera"; });
            a.AddRoom("a2_tent", 11, 69, 5, 7, 1.5f, RoomKind.Hold, r => { r.Ceil = true; r.CeilH = 2.3f; r.Surface = Surface.Wood; r.Ambient = 0.45f; r.Landmark = "tent"; });
            a.AddRoom("a2_plank", 4, 79, 3, 11, 1.5f, RoomKind.Grave, r => { r.FloorTo = 0f; r.Surface = Surface.WetWood; r.Ambient = 0.4f; });

            // ---- the fallen mast: the crate puzzle
            a.AddRoom("a2_c", -2, 90, 18, 16, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.4f; r.Landmark = "fallenmast"; });

            // ---- the Keeper's water: the walk sinks below the sea and comes up again
            a.AddRoom("a2_g3", 4, 106, 4, 8, 0, RoomKind.Grave, r => { r.FloorTo = -0.95f; r.Surface = Surface.WetWood; r.Ambient = 0.36f; });
            a.AddRoom("a2_sunk", 4, 114, 4, 12, -0.95f, RoomKind.Grave, r => { r.Surface = Surface.Shallow; r.Ambient = 0.34f; r.Water = -0.7f; r.SeaView = true; r.Landmark = "keeperwater"; });
            a.AddRoom("a2_g3b", 4, 126, 4, 8, -0.95f, RoomKind.Grave, r => { r.FloorTo = 0f; r.Surface = Surface.WetWood; r.Ambient = 0.36f; });

            // ---- the Constance and Tamsin's lugger
            a.AddRoom("a2_d", -2, 134, 16, 16, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.42f; r.Landmark = "lanterns3"; });
            a.AddRoom("a2_pell", -8, 138, 6, 8, 0, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 2.3f; r.Surface = Surface.Wood; r.Ambient = 0.55f; r.Safe = true; r.Landmark = "margaret"; });

            // ---- the dark passage and the Meridian's hold
            a.AddRoom("a2_g4", 4, 150, 4, 26, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.3f; r.Landmark = "arches"; });
            a.AddRoom("a2_e", -4, 176, 20, 16, 0, RoomKind.Hold, r => { r.Ceil = true; r.CeilH = 4.2f; r.Surface = Surface.Wood; r.Ambient = 0.32f; r.Landmark = "lanterns2"; });
            a.AddRoom("a2_g5", 4, 192, 4, 22, 0, RoomKind.Grave, r => { r.Surface = Surface.Metal; r.Ambient = 0.4f; r.Landmark = "trawler"; });   // the rusted deck of a steel trawler

            // ---- the bell hulk under the lighthouse, the Keeper's room, the fork
            a.AddRoom("a2_hulk", -2, 214, 18, 18, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.42f; r.Landmark = "lighthouse"; });
            a.AddRoom("a2_keeper", -9, 219, 7, 8, 0, RoomKind.Hold, r => { r.Ceil = true; r.CeilH = 2.6f; r.Surface = Surface.Stone; r.Ambient = 0.36f; r.Landmark = "keeperroom"; });
            a.AddRoom("a2_gate", 2, 232, 10, 14, 0, RoomKind.Grave, r => { r.Surface = Surface.WetWood; r.Ambient = 0.46f; r.SeaView = true; r.Landmark = "foggate"; });
            a.AddRoom("a2_cove", 12, 236, 12, 12, 0, RoomKind.Cove, r => { r.Surface = Surface.Sand; r.Ambient = 0.5f; r.SeaView = true; r.Safe = true; r.Landmark = "cove"; });

            a.AddDoor("a2_tent", "a2_camp", 11, 72.5f, 1.3f, "gap");
            a.AddDoor("a2_pell", "a2_d", -2, 142, 1.2f, "door");
            a.AddDoor("a2_e", "a2_g4", 6, 176, 3.0f, "arch");
            a.AddDoor("a2_e", "a2_g5", 6, 192, 3.0f, "arch");
            a.AddDoor("a2_keeper", "a2_hulk", -2, 223, 1.2f, "door");
            a.AddDoor("a2_gate", "a2_cove", 12, 241.5f, 1.6f, "gap");

            a.AddBlocker("b_g3", 3.6f, 105.2f, 4.8f, 1.6f, "a2_clear", "debris");
            a.AddBlocker("b_gate", 2.0f, 231.6f, 10f, 1.6f, "a2_nail", "fog");

            // ---- items: the landing
            a.AddItem("a2_map", "a2_boat", 3.0f, 7.0f, ItemKind.Note, i => { i.Flag = "a2_map"; i.Height = 0.75f; i.Prop = "map"; i.NoteStyle = "document"; });
            a.AddItem("a2_oil_boat", "a2_boat", 9.0f, 8.5f, ItemKind.Oil, i => { i.Oil = 38f; i.Flag = "a2_oil1"; i.Once = true; i.Height = 0.6f; i.Prop = "oilflask"; });
            a.AddItem("a2_carving", "a2_g1", 4.02f, 27.0f, ItemKind.Examine, i => { i.Flag = "a2_carving"; i.Height = 1.35f; i.Prop = "carving"; i.Achievement = "carving"; i.Optional = true; i.Yaw = 90f; });

            // ---- the Good Hope (one lantern)
            a.AddItem("a2_t0", "a2_b", 6.0f, 44.0f, ItemKind.Bell, i => { i.Puzzle = "a2c"; i.Index = 0; i.Flag = "a2_heard0"; i.Height = 1.8f; i.Prop = "bell"; });
            a.AddItem("a2_log_b", "a2_b", 2.0f, 47.0f, ItemKind.Note, i => { i.Flag = "a2_read0"; i.Height = 1.3f; i.Prop = "nameboard"; i.NoteStyle = "carving"; });
            a.AddItem("a2_clip98", "a2_b", 11.6f, 40.2f, ItemKind.Examine, i => { i.Flag = "a2_clip98"; i.Height = 0.95f; i.Optional = true; i.Prop = "counternote"; i.NoteStyle = "document"; });

            // ---- Dad's camp (1999)
            a.AddItem("a2_oil_camp", "a2_camp", 2.4f, 70.0f, ItemKind.Oil, i => { i.Oil = 36f; i.Flag = "a2_oil_camp"; i.Once = true; i.Height = 0.95f; i.Prop = "oilflask"; });
            a.AddItem("a2_dadlog", "a2_tent", 14.6f, 72.6f, ItemKind.Note, i => { i.Flag = "a2_dadlog"; i.Height = 0.8f; i.Prop = "logbook"; i.Speaker = "dad"; i.NoteStyle = "log"; i.Yaw = -90f; });
            a.AddItem("a2_headphones", "a2_tent", 12.3f, 74.9f, ItemKind.Examine, i => { i.Flag = "a2_headphones"; i.Height = 0.45f; i.Prop = "headphones"; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Optional = true; });

            // ---- the Fallen Mast: both crates into the chalk ring on the starboard side
            a.AddItem("a2_crate", "a2_c", 6.0f, 103.2f, ItemKind.Crate, i =>
            {
                i.Puzzle = "a2x"; i.Height = 0.6f; i.Prop = "debriscrate"; i.Goal = 2;
                i.Slots = new[] { new V2(6.0f, 103.2f), new V2(9.0f, 100.6f), new V2(12.4f, 99.4f) };
            });
            a.AddItem("a2_crate2", "a2_c", 2.6f, 99.0f, ItemKind.Crate, i =>
            {
                i.Puzzle = "a2x"; i.Height = 0.6f; i.Prop = "debriscrate"; i.Goal = 1;
                i.Slots = new[] { new V2(2.6f, 99.0f), new V2(12.6f, 96.9f), new V2(14.6f, 94.0f) };
            });
            a.AddItem("a2_reset", "a2_c", 15.0f, 104.4f, ItemKind.Lever, i => { i.Puzzle = "a2x"; i.Height = 1.1f; i.Prop = "lever"; i.Yaw = -90f; });
            a.AddItem("a2_log_c", "a2_c", 10.0f, 92.5f, ItemKind.Note, i => { i.Flag = "a2_readc"; i.Height = 1.2f; i.Prop = "nameboard"; i.NoteStyle = "carving"; });

            // ---- the Keeper's water
            a.AddItem("a2_belt", "a2_sunk", 6.9f, 119.6f, ItemKind.Examine, i => { i.Flag = "a2_belt"; i.Height = 0.45f; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Optional = true; });

            // ---- the Constance (three lanterns) and the Margaret, Tamsin's lugger
            a.AddItem("a2_t2", "a2_d", 6.0f, 142.0f, ItemKind.Bell, i => { i.Puzzle = "a2c"; i.Index = 2; i.Flag = "a2_heard2"; i.Height = 1.8f; i.Prop = "bell"; });
            a.AddItem("a2_log_d", "a2_d", 2.0f, 144.0f, ItemKind.Note, i => { i.Flag = "a2_read2"; i.Height = 1.3f; i.Prop = "nameboard"; i.NoteStyle = "carving"; });
            a.AddItem("a2_clip04", "a2_d", 12.2f, 147.6f, ItemKind.Examine, i => { i.Flag = "a2_clip04"; i.Height = 0.95f; i.Optional = true; i.Prop = "counternote"; i.NoteStyle = "document"; });
            a.AddItem("a2_slate", "a2_pell", -6.9f, 140.6f, ItemKind.Note, i => { i.Flag = "a2_slate"; i.Height = 0.62f; i.NoteStyle = "child"; });

            // ---- the Meridian's hold (two lanterns)
            a.AddItem("a2_oil_e", "a2_e", -1.0f, 182.0f, ItemKind.Oil, i => { i.Oil = 40f; i.Flag = "a2_oil2"; i.Once = true; i.Height = 0.8f; i.Prop = "oilflask"; });
            a.AddItem("a2_t1", "a2_e", 8.0f, 184.0f, ItemKind.Bell, i => { i.Puzzle = "a2c"; i.Index = 1; i.Flag = "a2_heard1"; i.Height = 1.8f; i.Prop = "bell"; });
            a.AddItem("a2_log_e", "a2_e", 12.0f, 186.0f, ItemKind.Note, i => { i.Flag = "a2_read1"; i.Height = 1.3f; i.Prop = "nameboard"; i.NoteStyle = "carving"; });
            a.AddItem("a2_ruth_letter", "a2_e", -2.5f, 189.5f, ItemKind.Note, i => { i.Flag = "a2_ruth"; i.Height = 0.8f; i.Prop = "sealedletter"; i.Speaker = "ruth"; i.NoteStyle = "letter"; });
            a.AddItem("a2_drawing3", "a2_e", 15.98f, 190.4f, ItemKind.Drawing, i => { i.Drawing = 3; i.Flag = "a2_drawing3"; i.Once = true; i.Height = 1.2f; i.Prop = "drawing"; i.Yaw = -90f; });

            // ---- the bell hulk under the lighthouse
            a.AddItem("a2_listen", "a2_hulk", 4.0f, 218.0f, ItemKind.Listen, i => { i.Puzzle = "a2"; i.Need = new[] { "a2_heard0", "a2_heard1", "a2_heard2" }; i.Height = 1.2f; i.Prop = "shellhorn"; });
            a.AddItem("a2_h0", "a2_hulk", 2.0f, 222.0f, ItemKind.Bell, i => { i.Puzzle = "a2"; i.Index = 0; i.Height = 1.6f; i.Prop = "bell"; });
            a.AddItem("a2_h1", "a2_hulk", 7.0f, 222.0f, ItemKind.Bell, i => { i.Puzzle = "a2"; i.Index = 1; i.Height = 1.75f; i.Prop = "bell"; });
            a.AddItem("a2_h2", "a2_hulk", 12.0f, 222.0f, ItemKind.Bell, i => { i.Puzzle = "a2"; i.Index = 2; i.Height = 1.9f; i.Prop = "bell"; });
            a.AddItem("a2_nail", "a2_hulk", 7.0f, 231.4f, ItemKind.Pickup, i => { i.Flag = "a2_nail"; i.Need = new[] { "a2_bells" }; i.Height = 1.4f; i.Prop = "nail"; i.Once = true; i.Yaw = 180f; });
            a.AddItem("a2_tally", "a2_keeper", -8.9f, 223.0f, ItemKind.Examine, i => { i.Flag = "a2_tally"; i.Height = 1.2f; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Optional = true; i.Yaw = 90f; });

            // ---- the fork
            a.AddItem("a2_exit_gate", "a2_gate", 7.0f, 245.0f, ItemKind.Exit, i => { i.Flag = "a2_left"; i.Height = 1.2f; i.Prop = "foggate"; i.Achievement = "follow_mimic"; });
            a.AddItem("a2_names", "a2_cove", 14.6f, 244.6f, ItemKind.Examine, i => { i.Flag = "a2_names"; i.Height = 1.1f; i.Optional = true; });
            a.AddItem("a2_exit_cove", "a2_cove", 20.0f, 245.0f, ItemKind.Boat, i => { i.Flag = "a2_left"; i.Height = 0.7f; i.Prop = "rowboat"; i.Achievement = "follow_echo"; });

            // ---- voices (Echo = Tamsin, Mimic = the Keeper, Adrian = Elis)
            a.AddVoice("a2_tamsin_name", VoiceKind.Echo, 6.0f, 33.5f, v => { v.TriggerRoom = "a2_g1"; v.Delay = 1.5f; });
            a.AddVoice("a2_echo_lanterns", VoiceKind.Echo, 6.0f, 42.5f, v => { v.TriggerRoom = "a2_g1"; v.Delay = 7f; v.Leads = true; });
            a.AddVoice("a2_adrian_vera", VoiceKind.Adrian, 5.5f, 72.0f, v => { v.TriggerRoom = "a2_camp"; v.Delay = 1.0f; });
            a.AddVoice("a2_adrian_tent", VoiceKind.Adrian, 13.5f, 72.5f, v => { v.TriggerRoom = "a2_tent"; v.Delay = 0.6f; });
            a.AddVoice("a2_tamsin_dad", VoiceKind.Echo, 5.5f, 84.0f, v => { v.WhenFlag = "a2_dadlog"; v.TriggerRoom = "a2_tent"; v.Delay = 2.5f; v.Leads = true; });
            a.AddVoice("a2_mimic_water", VoiceKind.Mimic, 0.5f, 121.0f, v => { v.TriggerRoom = "a2_sunk"; v.Height = -0.6f; v.Delay = 2.5f; });
            a.AddVoice("a2_adrian_belt", VoiceKind.Adrian, 6.9f, 119.6f, v => { v.WhenFlag = "a2_belt"; v.TriggerRoom = "a2_sunk"; v.Delay = 0.4f; });
            a.AddVoice("a2_tamsin_home", VoiceKind.Echo, -5.0f, 143.5f, v => { v.TriggerRoom = "a2_pell"; v.Delay = 1.2f; });
            a.AddVoice("a2_echo_dark", VoiceKind.Echo, 6.0f, 174.0f, v => { v.TriggerRoom = "a2_g4"; v.Delay = 3f; v.Leads = true; });
            a.AddVoice("a2_mimic_lair", VoiceKind.Mimic, -7.6f, 225.6f, v => { v.TriggerRoom = "a2_keeper"; v.Delay = 1.6f; });
            a.AddVoice("a2_echo_cove", VoiceKind.Echo, 19.0f, 244.0f, v => { v.WhenFlag = "a2_nail"; v.TriggerRoom = "a2_gate"; v.Delay = 1.5f; v.Leads = true; v.SetsFlag = "a2_echo_heard"; });
            a.AddVoice("a2_mimic_gate", VoiceKind.Mimic, 7.0f, 247.5f, v => { v.WhenFlag = "a2_nail"; v.TriggerRoom = "a2_gate"; v.Delay = 4.5f; v.Leads = true; v.SetsFlag = "a2_mimic_heard"; });
            a.AddVoice("a2_adrian_names", VoiceKind.Adrian, 14.6f, 244.6f, v => { v.WhenFlag = "a2_names"; v.TriggerRoom = "a2_cove"; v.Delay = 0.5f; });

            // ---- goals, in the order the place is walked
            a.AddGoal("a2_map", 3.0f, 7.0f);
            a.AddGoal("a2_heard0", 6.0f, 44.0f);
            a.AddGoal("a2_dadlog", 14.6f, 72.6f);
            a.AddGoal("a2_clear", 12.5f, 98.2f);
            a.AddGoal("a2_heard2", 6.0f, 142.0f);
            a.AddGoal("a2_heard1", 8.0f, 184.0f);
            a.AddGoal("a2_bells", 7.0f, 222.0f);
            a.AddGoal("a2_nail", 7.0f, 231.4f);
            a.AddGoal("a2_left", 11.0f, 241.5f);

            a.CheckpointFlags.AddRange(new[] { "a2_map", "a2_heard0", "a2_dadlog", "a2_clear", "a2_heard2", "a2_heard1", "a2_bells", "a2_nail" });
            return a;
        }
    }
}
