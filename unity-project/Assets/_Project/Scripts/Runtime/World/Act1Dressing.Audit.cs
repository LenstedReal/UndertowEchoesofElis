using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// 2.0 galleon audit additions (nothing here moves an item, a door or a room of Act1Content):
    ///  - the Creature's likeness carved by the crew: a small black figurine (yaratik_figuru, 0.25 m, origin at its
    ///    base) on Captain Merrow's desk beside his last log, and one on a little shelf the sailors nailed up over
    ///    their bunks - the thing that comes out of the water had been seen on board long before Elis.
    ///  - the store room (darkest room of the gun deck with a puzzle in it) gets one low, guttering lamp.
    /// </summary>
    public sealed partial class Act1Dressing
    {
        const string Figurine = "yaratik_figuru";

        void Audit(World w)
        {
            Figurines(w);
            StoreLamp(w);
        }

        void Figurines(World w)
        {
            if (w == null || w.Root == null || ModelLib.Load(Figurine) == null) return;
            // Merrow's desk (the a1_thorne_final logbook table: 1.1 x 0.7 m, top 0.85, centred on 10.6/105.4, yaw 0):
            // at its west end, clear of the log (centre) and the candles (11.0/105.55), facing his chair
            var desk = ModelLib.Place(Figurine, w.Root, new Vector3(10.2f, 0.85f, 105.56f), Yaw(160f), new Vector3(0f, 0.25f, 0f), false);
            if (desk != null) desk.name = "Set_yaratik_figuru_desk";

            // crew quarters: a short plank shelf on the forward bulkhead (z = 38), away from the bunks (x 0.7-1.5),
            // the sea chest (x 2.0) and the hammock (z <= 35.5); at a child's eye height so Elis sees it face on
            const float sx = 3.6f, sz = 37.88f, sy = G + 1.05f;
            var shelf = new PropMesh();
            shelf["wood_dark"].Box(new Vector3(0f, 0f, 0f), new Vector3(0.7f, 0.035f, 0.2f), Quaternion.identity);
            shelf["wood_dark"].Box(new Vector3(-0.28f, -0.09f, 0.06f), new Vector3(0.03f, 0.15f, 0.06f), Quaternion.identity);
            shelf["wood_dark"].Box(new Vector3(0.28f, -0.09f, 0.06f), new Vector3(0.03f, 0.15f, 0.06f), Quaternion.identity);
            shelf["iron"].Box(new Vector3(-0.28f, -0.02f, 0.098f), new Vector3(0.012f, 0.012f, 0.004f), Quaternion.identity);
            shelf["iron"].Box(new Vector3(0.28f, -0.02f, 0.098f), new Vector3(0.012f, 0.012f, 0.004f), Quaternion.identity);
            shelf.BakeInto(w.Kit, "a1_crew", new Vector3(sx, sy, sz), Quaternion.identity);
            w.Kit.Collider(new Vector3(sx, sy - 0.06f, sz), new Vector3(0.72f, 0.16f, 0.22f));
            float top = sy + 0.0175f;
            var crew = ModelLib.Place(Figurine, w.Root, new Vector3(sx + 0.08f, top, sz - 0.02f), Yaw(180f), new Vector3(0f, 0.25f, 0f), false);
            if (crew != null) crew.name = "Set_yaratik_figuru_crew";
            // a stub of tallow and a few shells left in front of it, like an offering
            Props.Candles(_rng, 1).BakeInto(w.Kit, "a1_crew", new Vector3(sx - 0.2f, top, sz - 0.03f), Yaw(0f));
            for (int i = 0; i < 3; i++)
                w.Kit.Box("a1_crew", "bone", new Vector3(sx + 0.22f + i * 0.035f, top + 0.006f, sz - 0.05f + (i % 2) * 0.03f), new Vector3(0.025f, 0.012f, 0.02f), Yaw(i * 40f));
        }

        void StoreLamp(World w)
        {
            // a ship's lantern turned right down, over the gangway between the shelves and the barrels
            DressUtil.Lantern(w, "store_lamp", new Vector3(12.8f, -1.72f, 31.0f), true, 150f, 5.5f, false, false, 1.6f);
        }
    }
}
