namespace Undertow.Logic
{
    /// <summary>
    /// Act III — Saltmere, the fishing town the fog keeps in 1724. Sea to the south (z &lt; 0), x grows east.
    ///
    /// First half (the town, knee-deep in black water, rain and fog, the Keeper in the streets):
    ///   the Quay → Water Street → the Customs House (03:17), the Drowned Bell tavern (the clocks that lie,
    ///   11:40), the net-mender's cottage where Dad lodged (his watch, 06:05), the warehouse on Fish Lane
    ///   (THE TOWN · THE CALL · THE MORNING), the Merrow house and Hester's room (optional) → the clock tower.
    ///   Three dials: 11:40, 03:17, 06:05. The water drains away and Lord Ashcombe's gate opens.
    /// Second half (the mansion, the chapel):
    ///   Ashcombe's hall (his sequined Union painting, his ghost on the stairs), the study (the covenant),
    ///   the gallery (the family tree of the Given Children: Hester 1724, Tamsin Pell 1893, Elis 1997), his
    ///   bedchamber (the sealed chest: Tamsin's own letter — she has been leading Elis to the temple to stay
    ///   in her place) → the garden → Dad's lanterns along the cliff → Saint Piran's chapel: Daniel, forty
    ///   years old in the fog, his last camp and his journal (the Breakdown moment), the Keeper takes him →
    ///   Saint Piran's well: Callum calls from the water (answer or stay silent) → the sea stairs.
    /// </summary>
    public static class Act3Content
    {
        public const float WaterLevel = 0.42f;
        /// <summary>Floor of the town's houses: one doorstep up from the street, the flood still over it.</summary>
        public const float HouseFloor = 0.34f;
        /// <summary>Lord Ashcombe's house stands a step above the square.</summary>
        public const float MansionFloor = 0.3f;
        /// <summary>The chapel on the headland.</summary>
        public const float ChapelFloor = 1.6f;
        public static readonly string[] DialOptions = { "12:00", "11:40", "03:17", "06:05" };
        /// <summary>The town's four places that keep its hours (the dials stay locked until all are read).</summary>
        public static readonly string[] ClueFlags = { "a3_customs", "a3_tavern", "a3_house", "a3_ware" };

        public static ActDef Build()
        {
            var a = new ActDef
            {
                Id = 3,
                SceneName = "ActIII_ForsakenPort",
                Spawn = new V2(6.0f, 4.5f),
                SpawnYaw = 22f,
                FogDistance = 22f,
                FogColor = new[] { 0.30f, 0.35f, 0.38f },
                Moon = 0.7f,
                Ambience = "amb_port",
                EndFlag = "a3_left",
            };
            float w = WaterLevel;

            // ---- the drowned town (streets are open to each other; houses have doors)
            a.AddRoom("a3_dock", 0, 0, 24, 14, 0, RoomKind.Street, r => { r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.55f; r.SeaView = true; r.Landmark = "pier"; });
            a.AddRoom("a3_street", 9, 14, 6, 32, 0, RoomKind.Street, r => { r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.5f; });
            a.AddRoom("a3_lane", -12, 24, 21, 5, 0, RoomKind.Street, r => { r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.45f; });
            a.AddRoom("a3_square", 2, 46, 26, 16, 0, RoomKind.Street, r => { r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.5f; r.Landmark = "statue"; });
            a.AddRoom("a3_customs", 1, 14, 8, 10, 0, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 3.2f; r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.42f; });
            a.AddRoom("a3_tavern", 15, 14, 10, 12, 0, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 3.0f; r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.45f; });
            a.AddRoom("a3_ware", -12, 29, 10, 12, 0, RoomKind.Hold, r => { r.Ceil = true; r.CeilH = 4.5f; r.Surface = Surface.Shallow; r.Water = w; r.Ambient = 0.36f; });
            a.AddRoom("a3_merrow", 1, 29, 8, 8, HouseFloor, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 2.8f; r.Surface = Surface.WetWood; r.Water = w; r.Ambient = 0.42f; });
            a.AddRoom("a3_marisol", 1, 37, 6, 5, HouseFloor, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 2.6f; r.Surface = Surface.WetWood; r.Water = w; r.Ambient = 0.42f; });
            a.AddRoom("a3_house", 15, 30, 8, 9, HouseFloor, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 2.6f; r.Surface = Surface.WetWood; r.Water = w; r.Ambient = 0.45f; r.Safe = true; });
            a.AddRoom("a3_tower", 10, 62, 10, 8, MansionFloor, RoomKind.Hall, r => { r.Ceil = true; r.CeilH = 6.0f; r.Surface = Surface.Stone; r.Ambient = 0.4f; r.Landmark = "clockwork"; });

            // ---- Lord Ashcombe's house (the gate opens when the water drains)
            a.AddRoom("a3_porch", 28, 52, 2, 3, 0, RoomKind.Street, r => { r.Surface = Surface.Stone; r.Ambient = 0.45f; });
            a.AddRoom("a3_mhall", 30, 48, 12, 16, MansionFloor, RoomKind.Hall, r => { r.Ceil = true; r.CeilH = 6.0f; r.Surface = Surface.Stone; r.Ambient = 0.4f; r.Landmark = "chandelier"; });
            a.AddRoom("a3_study", 42, 48, 8, 8, MansionFloor, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 3.4f; r.Surface = Surface.Rug; r.Ambient = 0.4f; });
            a.AddRoom("a3_lordroom", 42, 56, 8, 8, MansionFloor, RoomKind.Cabin, r => { r.Ceil = true; r.CeilH = 3.4f; r.Surface = Surface.Rug; r.Ambient = 0.4f; });
            a.AddRoom("a3_gallery", 30, 64, 12, 7, MansionFloor, RoomKind.Hall, r => { r.Ceil = true; r.CeilH = 4.5f; r.Surface = Surface.Wood; r.Ambient = 0.4f; r.Landmark = "familytree"; });
            a.AddRoom("a3_garden", 42, 64, 14, 12, MansionFloor, RoomKind.Street, r => { r.Surface = Surface.Stone; r.Ambient = 0.5f; r.SeaView = true; });

            // the garden, after the letter: Tamsin waits by the swing; Elis may forgive her (optional: flag a3_forgave, achievement forgave_tamsin)
            a.AddItem("a3_forgive", "a3_garden", 50.5f, 71.2f, ItemKind.Examine, i => { i.Flag = "a3_forgave"; i.Need = new[] { "a3_letter" }; i.Height = 1.0f; i.Once = true; i.Optional = true; i.Speaker = "echo"; i.Yaw = -150f; });
            // ---- the headland: Dad's lanterns, Saint Piran's chapel, the well, the sea stairs
            a.AddRoom("a3_cliff", 56, 66, 18, 5, MansionFloor, RoomKind.Street, r => { r.FloorTo = ChapelFloor; r.RampAlongX = true; r.Surface = Surface.Stone; r.Ambient = 0.5f; r.SeaView = true; r.Landmark = "lanterns"; });
            a.AddRoom("a3_chapel", 74, 62, 14, 14, ChapelFloor, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 7.0f; r.Surface = Surface.Stone; r.Ambient = 0.5f; r.Safe = true; r.Landmark = "altarcandles"; });
            a.AddRoom("a3_well", 78, 58, 5, 4, ChapelFloor, RoomKind.Temple, r => { r.Ceil = true; r.CeilH = 4.2f; r.Surface = Surface.Stone; r.Ambient = 0.45f; r.Landmark = "well"; });
            a.AddRoom("a3_sea", 84, 46, 4, 16, -2.4f, RoomKind.Street, r => { r.FloorTo = ChapelFloor; r.Surface = Surface.Stone; r.Ambient = 0.45f; r.SeaView = true; r.OpenFlag = "a3_sea_open"; r.Landmark = "seastairs"; });

            a.AddDoor("a3_customs", "a3_street", 9, 19, 1.4f);
            a.AddDoor("a3_tavern", "a3_street", 15, 19, 1.4f);
            a.AddDoor("a3_ware", "a3_lane", -7, 29, 2.4f, "arch");
            a.AddDoor("a3_merrow", "a3_street", 9, 33, 1.2f);
            a.AddDoor("a3_marisol", "a3_merrow", 4, 37, 1.1f);
            a.AddDoor("a3_house", "a3_street", 15, 34.5f, 1.2f);
            a.AddDoor("a3_tower", "a3_square", 15, 62, 1.8f, "arch");
            a.AddDoor("a3_mhall", "a3_porch", 30, 53.5f, 2.0f, "arch");
            a.AddDoor("a3_study", "a3_mhall", 42, 52, 1.2f);
            a.AddDoor("a3_lordroom", "a3_mhall", 42, 60, 1.2f);
            a.AddDoor("a3_gallery", "a3_mhall", 36, 64, 2.0f, "arch");
            a.AddDoor("a3_garden", "a3_lordroom", 46, 64, 1.2f);
            a.AddDoor("a3_chapel", "a3_cliff", 74, 68.5f, 2.0f, "arch");
            a.AddDoor("a3_well", "a3_chapel", 80.5f, 62, 4.2f, "arch");
            a.AddDoor("a3_sea", "a3_chapel", 86, 62, 2.4f, "arch");

            a.AddBlocker("b_mansion", 28.2f, 52.3f, 1.0f, 2.4f, "a3_clocks", "gate");
            a.AddBlocker("b_garden", 45.2f, 63.6f, 1.6f, 0.8f, "a3_letter", "door");
            a.AddBlocker("b_seadoor", 84.4f, 60.6f, 3.2f, 0.8f, "a3_sea_open", "grate");

            // ---- the quay
            a.AddItem("a3_board", "a3_dock", 11.5f, 9.5f, ItemKind.Note, i => { i.Flag = "a3_board"; i.Height = 1.4f; i.Prop = "board"; i.NoteStyle = "board"; i.Yaw = 180f; });
            a.AddItem("a3_oil_dock", "a3_dock", 2.5f, 11.5f, ItemKind.Oil, i => { i.Oil = 36f; i.Flag = "a3_oil1"; i.Once = true; i.Height = 0.9f; i.Prop = "oilflask"; });
            a.AddItem("a3_clip2013", "a3_dock", 20.6f, 3.2f, ItemKind.Note, i => { i.Flag = "clip_2013"; i.Height = 0.62f; i.Prop = "counternote"; i.NoteStyle = "document"; i.Optional = true; });
            // ---- the town's hours
            a.AddItem("a3_customs_log", "a3_customs", 4.2f, 20.5f, ItemKind.Note, i => { i.Flag = "a3_customs"; i.Height = 1.0f; i.Prop = "ledger"; i.NoteStyle = "document"; i.Yaw = 90f; });
            a.AddItem("a3_tavern_note", "a3_tavern", 21.0f, 23.2f, ItemKind.Note, i => { i.Flag = "a3_tavern"; i.Height = 1.1f; i.Prop = "counternote"; i.NoteStyle = "letter"; });
            a.AddItem("a3_house_watch", "a3_house", 20.6f, 37.4f, ItemKind.Note, i => { i.Flag = "a3_house"; i.Height = 0.8f; i.Prop = "wristwatch"; i.NoteStyle = "letter"; });
            a.AddItem("a3_drawing4", "a3_house", 22.98f, 33.2f, ItemKind.Drawing, i => { i.Drawing = 4; i.Flag = "a3_drawing4"; i.Once = true; i.Height = 1.3f; i.Prop = "drawing"; i.Yaw = -90f; i.Optional = true; });
            a.AddItem("a3_oil_ware", "a3_ware", -10.6f, 31.2f, ItemKind.Oil, i => { i.Oil = 38f; i.Flag = "a3_oil2"; i.Once = true; i.Height = 0.9f; i.Prop = "oilflask"; });
            a.AddItem("a3_chest", "a3_ware", -5.5f, 38.6f, ItemKind.Examine, i => { i.Flag = "a3_ware"; i.Height = 0.75f; i.Prop = "sealedchest"; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Yaw = 180f; });
            a.AddItem("a3_merrow_letter", "a3_merrow", 3.0f, 31.6f, ItemKind.Note, i => { i.Flag = "a3_merrow"; i.Height = 0.77f; i.Prop = "bunknote"; i.NoteStyle = "letter"; i.Speaker = "thorne"; i.Optional = true; });
            a.AddItem("a3_marisol_room", "a3_marisol", 5.7f, 40.9f, ItemKind.Examine, i => { i.Flag = "a3_marisol"; i.Height = 0.7f; i.Prop = "doll"; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Optional = true; });
            a.AddItem("a3_statue", "a3_square", 15.0f, 54.0f, ItemKind.Examine, i => { i.Flag = "a3_statue"; i.Height = 1.5f; i.Prop = "statue"; i.Sanity = -2f; i.Once = true; i.Optional = true; i.Yaw = 180f; });
            // ---- the clock tower: the town (11:40), the call (03:17), the morning (06:05)
            string[] dialNames = { "a3_c1", "a3_c2", "a3_c3" };
            float[] dx = { 12.6f, 15.0f, 17.4f };
            float[] dz = { 69.5f, 69.7f, 69.5f };
            int[] ans = { 1, 2, 3 };
            for (int d = 0; d < 3; d++)
            {
                int k = d;
                a.AddItem(dialNames[d], "a3_tower", dx[d], dz[d], ItemKind.Clock, i =>
                {
                    i.Puzzle = "a3"; i.Index = k; i.Options = DialOptions; i.Answer = ans[k]; i.Need = ClueFlags;
                    i.Height = 1.5f; i.Prop = "dial"; i.Yaw = 180f;
                });
            }
            // ---- Lord Ashcombe's house
            a.AddItem("a3_portrait", "a3_mhall", 30.02f, 61.0f, ItemKind.Examine, i => { i.Flag = "a3_portrait"; i.Height = 1.7f; i.Prop = "portrait"; i.Once = true; i.Optional = true; i.Yaw = 90f; });
            a.AddItem("a3_pact", "a3_study", 46.4f, 51.4f, ItemKind.Note, i => { i.Flag = "a3_pact"; i.Height = 0.95f; i.Prop = "pact"; i.NoteStyle = "document"; i.Speaker = "crane"; });
            a.AddItem("a3_tree", "a3_gallery", 36.0f, 70.98f, ItemKind.Note, i => { i.Flag = "a3_tree"; i.Height = 1.6f; i.Prop = "familytree"; i.NoteStyle = "document"; i.Achievement = "family_tree"; i.Yaw = 180f; });
            a.AddItem("a3_seal", "a3_lordroom", 47.3f, 60.0f, ItemKind.Examine, i => { i.Flag = "a3_letter"; i.Height = 0.75f; i.Prop = "sealedchest"; i.Sanity = -Balance.ExamineCost; i.Once = true; i.Yaw = -90f; });
            // ---- the headland
            a.AddItem("a3_oil_chapel", "a3_chapel", 75.6f, 74.6f, ItemKind.Oil, i => { i.Oil = 40f; i.Flag = "a3_oil3"; i.Once = true; i.Height = 0.9f; i.Prop = "oilflask"; });
            a.AddItem("a3_chapel_note", "a3_chapel", 83.4f, 67.0f, ItemKind.Note, i => { i.Flag = "a3_chapel"; i.Height = 0.8f; i.Prop = "logbook"; i.NoteStyle = "letter"; i.Achievement = "daniel"; i.Yaw = -90f; });
            a.AddItem("a3_drawing5", "a3_chapel", 74.02f, 72.4f, ItemKind.Drawing, i => { i.Drawing = 5; i.Flag = "a3_drawing5"; i.Once = true; i.Height = 1.3f; i.Prop = "drawing"; i.Yaw = 90f; i.Optional = true; });
            a.AddItem("a3_mirror_main", "a3_well", 80.5f, 58.5f, ItemKind.Choice, i => { i.Puzzle = "a3_mirror"; i.Flag = "a3_choice"; i.Need = new[] { "a3_chapel" }; i.Height = 0.3f; i.Prop = "seastairs"; i.Yaw = 180f; });
            a.AddItem("a3_exit", "a3_sea", 86.0f, 49.5f, ItemKind.Exit, i => { i.Flag = "a3_left"; i.Need = new[] { "a3_sea_open" }; i.Height = 0.6f; i.Prop = "seastairs"; i.Achievement = "act3"; i.Yaw = 180f; });

            // ---- voices (Adrian = Elis, Echo = Tamsin, Mimic = the Keeper, Whisper = the old man, Callum, Choir = the children)
            a.AddVoice("a3_elis_arrive", VoiceKind.Adrian, 6.0f, 4.5f, v => { v.TriggerRoom = "a3_dock"; v.Delay = 2.5f; });
            a.AddVoice("a3_echo_feet", VoiceKind.Echo, 12.0f, 31.0f, v => { v.TriggerRoom = "a3_dock"; v.Delay = 9f; v.Leads = true; });
            a.AddVoice("a3_elis_house", VoiceKind.Adrian, 19.0f, 34.5f, v => { v.TriggerRoom = "a3_house"; v.Delay = 1.2f; });
            a.AddVoice("a3_mimic_square", VoiceKind.Mimic, 3.5f, 60.0f, v => { v.TriggerRoom = "a3_square"; v.Height = 0.2f; v.Delay = 4f; v.UnlessFlag = "a3_clocks"; });
            a.AddVoice("a3_children", VoiceKind.Choir, 25.0f, 58.5f, v => { v.TriggerRoom = "a3_square"; v.Delay = 14f; v.UnlessFlag = "a3_clocks"; });
            a.AddVoice("a3_elis_tower", VoiceKind.Adrian, 15.0f, 64.0f, v => { v.TriggerRoom = "a3_tower"; v.Delay = 1.5f; v.UnlessFlag = "a3_clocks"; });
            a.AddVoice("a3_elis_drain", VoiceKind.Adrian, 15.0f, 66.0f, v => { v.WhenFlag = "a3_clocks"; v.TriggerRoom = "a3_tower"; v.Delay = 6.5f; });
            a.AddVoice("a3_echo_mansion", VoiceKind.Echo, 29.0f, 53.5f, v => { v.WhenFlag = "a3_clocks"; v.TriggerRoom = "a3_square"; v.Delay = 2f; v.Leads = true; v.UnlessFlag = "a3_pact"; });
            a.AddVoice("a3_adrian_tree", VoiceKind.Adrian, 36.0f, 68.0f, v => { v.WhenFlag = "a3_tree"; v.TriggerRoom = "a3_gallery"; v.Delay = 1.2f; });
            a.AddVoice("a3_echo_letter", VoiceKind.Echo, 46.0f, 66.5f, v => { v.WhenFlag = "a3_letter"; v.TriggerRoom = "a3_lordroom"; v.Delay = 2.5f; });
            a.AddVoice("a3_elis_letter", VoiceKind.Adrian, 46.0f, 60.0f, v => { v.WhenFlag = "a3_letter"; v.TriggerRoom = "a3_lordroom"; v.Delay = 8.5f; });
            a.AddVoice("a3_elis_lanterns", VoiceKind.Adrian, 60.0f, 68.5f, v => { v.TriggerRoom = "a3_cliff"; v.Delay = 1.5f; });
            a.AddVoice("a3_dad_grew", VoiceKind.Whisper, 85.2f, 69.0f, v => { v.TriggerRoom = "a3_chapel"; v.UnlessFlag = "a3_chapel"; v.Delay = 1.8f; v.Height = 1.0f; });
            a.AddVoice("a3_elis_who", VoiceKind.Adrian, 80.0f, 68.5f, v => { v.TriggerRoom = "a3_chapel"; v.UnlessFlag = "a3_chapel"; v.Delay = 7.5f; });
            a.AddVoice("a3_dad_last", VoiceKind.Whisper, 80.5f, 56.0f, v => { v.WhenFlag = "a3_chapel"; v.TriggerRoom = "a3_chapel"; v.Delay = 9f; v.Height = -0.4f; });
            a.AddVoice("a3_echo_well", VoiceKind.Echo, 80.5f, 60.5f, v => { v.WhenFlag = "a3_chapel"; v.TriggerRoom = "a3_well"; v.Delay = 1.0f; });

            a.AddGoal("a3_board", 11.5f, 9.5f);
            a.AddGoal("a3_customs", 4.2f, 20.5f);
            a.AddGoal("a3_tavern", 21.0f, 23.2f);
            a.AddGoal("a3_house", 20.6f, 37.4f);
            a.AddGoal("a3_ware", -5.5f, 38.6f);
            a.AddGoal("a3_clocks", 15.0f, 69.0f);
            a.AddGoal("a3_pact", 46.4f, 51.4f);
            a.AddGoal("a3_tree", 36.0f, 70.5f);
            a.AddGoal("a3_letter", 47.3f, 60.0f);
            a.AddGoal("a3_chapel", 83.4f, 67.0f);
            a.AddGoal("a3_choice", 80.5f, 59.0f);
            a.AddGoal("a3_left", 86.0f, 49.5f);

            // a3_choice is not a checkpoint: a save taken in the middle of the well moment would come back with the
            // choice spent and no answer given. The moment saves its own checkpoint (a3_sea_open) once it is answered.
            a.CheckpointFlags.AddRange(new[] { "a3_board", "a3_house", "a3_ware", "a3_clocks", "a3_pact", "a3_tree", "a3_letter", "a3_chapel" });
            return a;
        }
    }
}
