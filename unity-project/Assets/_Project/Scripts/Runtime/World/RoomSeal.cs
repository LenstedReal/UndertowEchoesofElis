using System.Collections.Generic;
using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// A room that stays shut until a flag (RoomDef.OpenFlag: the hatch's stair in Act I, the sea stairs in Act III)
    /// is filled with invisible colliders, so it cannot be entered from any side before it opens: not from below, and
    /// not by stepping off the edge of the deck above into the part of the stair the hatch lid does not cover (2.0.0
    /// play-test: the Act I cargo hold was reached without lifting the hatch). Where another room's floor lies over
    /// the sealed one (the deck over the stair hole) the seal stops just under that floor, so it is still walked on.
    /// The colliders go the moment the flag is set, also when it was already set by a loaded save.
    /// </summary>
    public sealed class RoomSeal : MonoBehaviour
    {
        string _flag;
        readonly List<Collider> _cols = new List<Collider>();

        public static void SealAll(World w)
        {
            foreach (var r in w.Act.Rooms)
                if (!string.IsNullOrEmpty(r.OpenFlag)) Seal(w, r);
        }

        static void Seal(World w, RoomDef r)
        {
            var go = new GameObject("Seal_" + r.Id);
            go.transform.SetParent(w.Root, false);
            var seal = go.AddComponent<RoomSeal>();
            seal._flag = r.OpenFlag;
            bool alongZ = r.Rect.D >= r.Rect.W;
            float len = alongZ ? r.Rect.D : r.Rect.W;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.5f));
            float step = len / n;
            for (int i = 0; i < n; i++)
            {
                // one strip across the room
                float x0 = alongZ ? r.Rect.X : r.Rect.X + i * step, x1 = alongZ ? r.Rect.X + r.Rect.W : x0 + step;
                float z0 = alongZ ? r.Rect.Z + i * step : r.Rect.Z, z1 = alongZ ? z0 + step : r.Rect.Z + r.Rect.D;
                float fa = r.FloorAt(x0, z0), fb = r.FloorAt(x1, z1);
                float lo = Mathf.Min(fa, fb), hi = Mathf.Max(fa, fb);
                float bottom = lo - 0.3f, top = hi + 3.2f;
                foreach (var o in w.Act.Rooms)
                {
                    if (o == r || !string.IsNullOrEmpty(o.OpenFlag)) continue;
                    if (o.Rect.X >= x1 - 0.01f || o.Rect.X + o.Rect.W <= x0 + 0.01f || o.Rect.Z >= z1 - 0.01f || o.Rect.Z + o.Rect.D <= z0 + 0.01f) continue;
                    float of = o.MinFloor;
                    if (of >= hi - 0.05f) top = Mathf.Min(top, of - 0.25f);   // a floor over the sealed one stays walkable
                }
                if (top - bottom < 0.3f) continue;
                var c = go.AddComponent<BoxCollider>();
                c.center = new Vector3((x0 + x1) * 0.5f, (bottom + top) * 0.5f, (z0 + z1) * 0.5f);
                c.size = new Vector3(x1 - x0, top - bottom, z1 - z0);
                seal._cols.Add(c);
            }
            seal.Refresh();
        }

        void Update() => Refresh();

        void Refresh()
        {
            var act = Game.Act;
            bool open = act != null && act.Session != null && act.State.Has(_flag);
            if (!open) return;
            foreach (var c in _cols) if (c != null) c.enabled = false;
            enabled = false;   // nothing more to watch
        }
    }
}
