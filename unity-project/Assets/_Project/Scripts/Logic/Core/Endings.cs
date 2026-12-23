namespace Undertow.Logic
{
    /// <summary>
    /// Story Bible §6. The ending follows the player's behaviour, never a menu choice.
    ///  Answer   : forgave Tamsin, found four drawings and returned the music box.
    ///  Surface  : returned the box without completing the reconciliation.
    ///  Undertow : ran into the fog alone.
    /// </summary>
    public static class Endings
    {
        public const int DrawingsForAnswer = 4;

        public static EndingId Resolve(bool forgaveTamsin, int drawingsFound, AltarChoice altar)
        {
            if (altar == AltarChoice.Mimic) return EndingId.Undertow;
            if (forgaveTamsin && altar == AltarChoice.Echo && drawingsFound >= DrawingsForAnswer) return EndingId.Answer;
            return EndingId.Surface;
        }

        public static EndingId Resolve(GameState s) => Resolve(s.Has("a3_forgave"), s.DrawingCount, s.Altar);

        public static string Key(EndingId e)
        {
            switch (e)
            {
                case EndingId.Answer: return "answer";
                case EndingId.Surface: return "surface";
                case EndingId.Undertow: return "undertow";
                default: return "none";
            }
        }
    }
}
