namespace Undertow.Logic
{
    // Picked up objects remain audible even when the world instance has been consumed.
    // Only listening in the world grants a sanity benefit.
    public static class MemoryAlbum
    {
        public static bool Knows(GameState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return false;
            if (state.Has("listened:" + id) || state.Has("used:" + id) ||
                state.Has(id) || state.NotesRead.Contains(id)) return true;
            int at = id.IndexOf("_drawing", System.StringComparison.Ordinal);
            return at > 0 && int.TryParse(id.Substring(at + 8), out int n) && state.Drawings.Contains(n);
        }

        public static bool BareRightFoot(GameState state)
        {
            return state != null && !state.Has("a4_boot") && !state.Has("used:a4_boot")
                && (state.Act >= 2 || state.Has("a1_boot"));
        }

        public static string LastSound(GameState state)
        {
            // The last chapter heard in the world returns during the final fade.
            if (state == null) return null;
            switch (state.GetInt("memory:last"))
            {
                case 1: return "sfx_oars";
                case 2: return "sfx_sonar_ping";
                case 3: return "sfx_clock_chime";
                case 4: return "sfx_release";
                default: return null;
            }
        }

        public static bool Discover(GameState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id) || !state.Set("listened:" + id)) return false;
            state.SetInt("memory:last",state.Act);
            return true;
        }
    }
}
