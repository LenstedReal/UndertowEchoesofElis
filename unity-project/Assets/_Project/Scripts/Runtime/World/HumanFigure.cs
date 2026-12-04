using System.Collections.Generic;
using UnityEngine;

namespace Undertow
{
    public enum FigurePose { Stand, HeadBowed, Reach, Kneel, CoverEars, HandsTogether, RaiseHand, HoldHand }

    public enum FigureClothes { Coat, Shirt, Dress, Nightgown }

    /// <summary>Parameters of a procedural human figure (see <see cref="HumanFigure"/>).</summary>
    public sealed class FigureSpec
    {
        public float Height = 1.78f;            // metres, soles to crown, standing
        public float Build = 1f;                // girth: 0.85 slight .. 1.25 heavy
        public bool Child;                      // 5.5 heads tall instead of 7.5, child body
        public bool Female;                     // narrower shoulders, wider hips, long hair
        public bool LongHair;                   // long hair also for a male figure
        public FigureClothes Clothes = FigureClothes.Coat;
        public FigurePose Pose = FigurePose.Stand;
        public float HeadPitch, HeadYaw, HeadRoll;  // extra head turn in degrees (+pitch bows)
        public bool HasHandTarget;              // HandsTogether / HoldHand: where the hands meet (figure space)
        public Vector3 HandTarget;
        public float HoldSide = 1f;             // HoldHand: +1 the right hand (+X) holds, -1 the left
        public string Skin = "silhouette", Hair = "silhouette", Top = "silhouette", Bottom = "silhouette", Shoes = "silhouette";

        /// <summary>One material for every part (a silhouette, a stone statue, a carved figure).</summary>
        public FigureSpec All(string mat)
        {
            Skin = Hair = Top = Bottom = Shoes = mat;
            return this;
        }
    }

    /// <summary>
    /// Procedural, properly proportioned human figure (adult 7.5 heads, child 5.5) built from smooth tapered segments:
    /// head with chin, nose, brow and ears, neck, torso with shoulders and chest/waist taper, arms, hands with a thumb,
    /// pelvis, legs and feet; clothes (coat with collar and hem, shirt, dress, nightgown, trousers, boots) and hair.
    /// Local space: soles on y = 0, facing +Z, the figure's right hand on +X. Smooth normals; about 2-3k triangles.
    /// Build-time only (no per-frame cost).
    /// </summary>
    public static class HumanFigure
    {
        struct Frame
        {
            public Vector3 O, X, Y, Z;
            public Vector3 P(float x, float y, float z) => O + X * x + Y * y + Z * z;
            public Vector3 D(float x, float y, float z) => X * x + Y * y + Z * z;
        }

        struct Ring
        {
            public float Y, Rx, Rz, Zc, Push, Sharp;
            public Ring(float y, float rx, float rz, float zc = 0f, float push = 0f, float sharp = 1f)
            {
                Y = y; Rx = rx; Rz = rz; Zc = zc; Push = push; Sharp = sharp;
            }
            public bool Pole => Rx <= 0f && Rz <= 0f;
        }

        static readonly List<Vector3> Pts = new List<Vector3>(512);

        public static PropMesh Build(FigureSpec s)
        {
            var p = new PropMesh();
            AddTo(p, s, Vector3.zero);
            return p;
        }

        /// <summary>Adds the figure to an existing prop (e.g. a statue on its plinth), soles at 'offset'.</summary>
        public static void AddTo(PropMesh p, FigureSpec s, Vector3 offset)
        {
            if (p == null || s == null) return;
            float H = Mathf.Max(0.3f, s.Height), g = Mathf.Clamp(s.Build, 0.6f, 1.6f);
            float c = s.Child ? 1f : 0f, fem = s.Female ? 1f : 0f;
            float hu = H / Mathf.Lerp(7.5f, 5.5f, c);                  // head height
            float chinY = H - hu;
            float shY = chinY - 0.052f * H;                              // shoulder joints
            float hipY = Mathf.Lerp(0.53f, 0.5f, c) * H;                 // hip joints
            float kneeY = Mathf.Lerp(0.285f, 0.27f, c) * H;
            float ankY = Mathf.Lerp(0.04f, 0.045f, c) * H;
            float crotch = hipY - Mathf.Lerp(0.045f, 0.04f, c) * H;
            float shW = (Mathf.Lerp(0.105f, 0.098f, c) - 0.011f * fem * (1f - c)) * H;
            float hipW = (0.05f + 0.006f * fem * (1f - c)) * H;
            float upArm = 0.16f * H, foreArm = 0.138f * H, handL = 0.1f * H;
            float thigh = hipY - kneeY, shin = kneeY - ankY, footL = 0.152f * H;
            bool kneel = s.Pose == FigurePose.Kneel || s.Pose == FigurePose.CoverEars;
            bool skirt = s.Clothes == FigureClothes.Dress || s.Clothes == FigureClothes.Nightgown;
            bool coat = s.Clothes == FigureClothes.Coat;
            float cloth = coat ? 1.06f : 1.02f;

            // torso widths (fractions of H) for man / woman / child
            float hipR = Mathf.Lerp(s.Female ? 0.106f : 0.098f, 0.09f, c) * g, hipD = Mathf.Lerp(s.Female ? 0.07f : 0.066f, 0.064f, c) * g;
            float waistR = Mathf.Lerp(s.Female ? 0.074f : 0.084f, 0.086f, c) * g, waistD = Mathf.Lerp(s.Female ? 0.055f : 0.06f, 0.064f, c) * g;
            float chestR = Mathf.Lerp(s.Female ? 0.092f : 0.1f, 0.09f, c) * g, chestD = Mathf.Lerp(s.Female ? 0.074f : 0.068f, 0.064f, c) * g;
            float shD = Mathf.Lerp(s.Female ? 0.052f : 0.058f, 0.056f, c) * g;
            float neckR = Mathf.Lerp(s.Female ? 0.027f : 0.031f, 0.03f, c) * H * Mathf.Sqrt(g);
            float limb = (s.Female ? 0.88f : 1f) * Mathf.Lerp(1f, 0.95f, c) * g;
            float leg = (s.Female ? 1.04f : 1f) * g;

            // ---- pose angles (degrees): spine slump forward, head bow
            float slump, bow;
            switch (s.Pose)
            {
                case FigurePose.HeadBowed: slump = 8f; bow = 32f; break;
                case FigurePose.Reach: slump = 6f; bow = 0f; break;
                case FigurePose.Kneel: slump = 28f; bow = 30f; break;
                case FigurePose.CoverEars: slump = 48f; bow = 40f; break;
                case FigurePose.HandsTogether: slump = 0f; bow = 12f; break;
                case FigurePose.RaiseHand: slump = -2f; bow = -6f; break;
                case FigurePose.HoldHand: slump = 3f; bow = 6f; break;
                default: slump = 2f; bow = 4f; break;
            }

            // ---- legs and pelvis
            var up = Vector3.up;
            var hip = new Vector3[2];
            var knee = new Vector3[2];
            var ank = new Vector3[2];
            float pelvisY = hipY, pelvisZ = 0f;
            if (kneel)
            {
                // sitting back on the heels, shins flat on the floor
                float kY = 0.034f * H, aY = 0.026f * H, kZ = 0.2f * H;
                float aZ = kZ - Mathf.Sqrt(Mathf.Max(0f, shin * shin - (kY - aY) * (kY - aY)));
                pelvisZ = aZ + 0.055f * H;
                pelvisY = kY + Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - (kZ - pelvisZ) * (kZ - pelvisZ)));
                for (int i = 0; i < 2; i++)
                {
                    float sd = i == 0 ? -1f : 1f;
                    hip[i] = new Vector3(sd * hipW, pelvisY, pelvisZ);
                    knee[i] = new Vector3(sd * (hipW + 0.012f * H), kY, kZ);
                    ank[i] = new Vector3(sd * (hipW - 0.004f * H), aY, aZ);
                }
            }
            else
            {
                for (int i = 0; i < 2; i++)
                {
                    float sd = i == 0 ? -1f : 1f;
                    hip[i] = new Vector3(sd * hipW, hipY, 0f);
                    knee[i] = new Vector3(sd * (hipW - 0.002f * H), kneeY, 0.004f * H);
                    ank[i] = new Vector3(sd * (hipW - 0.004f * H), ankY, -0.006f * H);
                }
            }
            var fp = new Frame { O = new Vector3(0f, pelvisY, pelvisZ), X = Vector3.right, Y = up, Z = Vector3.forward };
            var fs = Turn(fp, Vector3.zero, slump, 0f, 0f);                       // spine
            float pivotY = shY - hipY + 0.03f * H;
            var fh = Turn(fs, new Vector3(0f, pivotY, -0.012f * H), bow + s.HeadPitch, s.HeadYaw, s.HeadRoll);
            var fhead = Turn(fh, new Vector3(0f, chinY - shY - 0.03f * H, 0f), 0f, 0f, 0f);   // y = 0 at the chin

            var top = p[Mat(s.Top)];
            var bottom = p[Mat(s.Bottom)];
            var shoes = p[Mat(s.Shoes)];
            var skin = p[Mat(s.Skin)];
            var hairB = p[Mat(s.Hair)];

            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1f : 1f;
                if (!skirt)
                {
                    float tr = s.Clothes == FigureClothes.Shirt || coat ? 1.06f : 1f;
                    Limb(bottom, offset, hip[i], knee[i], Vector3.forward, 0.056f * H * leg * tr, 0.047f * H * leg * tr, 0.034f * H * leg * tr, 1f, 10);
                    Limb(bottom, offset, knee[i], ank[i], Vector3.forward, 0.035f * H * leg * tr, 0.037f * H * leg * tr, 0.022f * H * leg * tr, 1f, 10);
                    // boot shaft
                    var shinDir = (knee[i] - ank[i]).normalized;
                    Limb(shoes, offset, ank[i] - shinDir * 0.01f * H, ank[i] + shinDir * shin * 0.34f, Vector3.forward, 0.028f * H * leg, 0.034f * H * leg, 0.039f * H * leg, 1f, 10);
                }
                // foot
                Frame ff;
                if (kneel)
                {
                    var dir = new Vector3(0f, -0.15f, -1f).normalized;
                    ff = Along(new Vector3(ank[i].x, 0.052f * H, ank[i].z), new Vector3(ank[i].x, 0.052f * H, ank[i].z) + dir, Vector3.down, out _);
                }
                else
                {
                    var dir = new Vector3(sd * 0.14f, 0f, 1f).normalized;
                    ff = Along(new Vector3(ank[i].x, 0f, ank[i].z), new Vector3(ank[i].x, 0f, ank[i].z) + dir, up, out _);
                }
                float fw = (skirt ? 1f : 1.12f) * leg, L = footL;
                Sweep(shoes, offset, ff, new[]
                {
                    new Ring(-0.25f * L, 0f, 0f, 0.028f * H),
                    new Ring(-0.22f * L, 0.02f * H * fw, 0.022f * H * fw, 0.026f * H),
                    new Ring(-0.05f * L, 0.024f * H * fw, 0.03f * H * fw, 0.032f * H),
                    new Ring(0.25f * L, 0.029f * H * fw, 0.024f * H * fw, 0.025f * H),
                    new Ring(0.55f * L, 0.033f * H * fw, 0.016f * H * fw, 0.017f * H),
                    new Ring(0.7f * L, 0.03f * H * fw, 0.013f * H * fw, 0.013f * H),
                    new Ring(0.75f * L, 0f, 0f, 0.012f * H),
                }, 8);
            }

            // ---- torso (rings at standing heights, relative to the hip joints)
            float waist = Mathf.Lerp(hipY, shY, 0.33f), chest = Mathf.Lerp(hipY, shY, 0.68f), pit = Mathf.Lerp(hipY, shY, 0.84f);
            float tc = cloth, bust = 0.008f * fem * (1f - c) * H;
            Sweep(top, offset, fs, new[]
            {
                new Ring(crotch - 0.012f * H - hipY, 0f, 0f),
                new Ring(crotch - hipY, 0.05f * H * g, 0.045f * H * g),
                new Ring(-0.012f * H, hipR * H * tc, hipD * H * tc),
                new Ring(0.035f * H, hipR * 0.97f * H * tc, hipD * 0.95f * H * tc),
                new Ring(waist - hipY, waistR * H * tc, waistD * H * tc),
                new Ring(chest - hipY, chestR * H * tc, chestD * H * tc, bust),
                new Ring(pit - hipY, chestR * 1.03f * H * tc, chestD * 0.95f * H * tc),
                new Ring(shY - hipY - 0.006f * H, (shW / H + 0.008f) * H * tc, shD * H * tc, -0.004f * H),
                new Ring(shY - hipY + 0.016f * H, shW * 0.82f * tc, shD * 0.85f * H * tc, -0.008f * H),
                new Ring(shY - hipY + 0.03f * H, 0.05f * H * g, 0.042f * H * g, -0.01f * H),
                new Ring(shY - hipY + 0.036f * H, 0f, 0f, -0.01f * H),
            }, 16);

            if (coat)
            {
                // stand-up collar
                Sweep(top, offset, fs, new[]
                {
                    new Ring(shY - hipY + 0.004f * H, 0.064f * H * g, 0.052f * H * g, -0.006f * H),
                    new Ring(shY - hipY + 0.03f * H, 0.05f * H * g, 0.045f * H * g, -0.01f * H),
                    new Ring(shY - hipY + 0.054f * H, 0.053f * H * g, 0.048f * H * g, -0.016f * H),
                }, 16, true);
                if (!kneel)
                {
                    // the skirts of the coat, down to just above the knee
                    Sweep(top, offset, fp, new[]
                    {
                        new Ring(waist - hipY, waistR * 1.1f * H, waistD * 1.12f * H),
                        new Ring(0f, hipR * 1.12f * H, hipD * 1.15f * H),
                        new Ring(crotch - 0.02f * H - hipY, (hipR * 1.18f + 0.006f) * H, hipD * 1.25f * H),
                        new Ring(kneeY + 0.06f * H - hipY, (hipR * 1.26f + 0.01f) * H, hipD * 1.32f * H),
                        new Ring(kneeY + 0.035f * H - hipY, (hipR * 1.3f + 0.012f) * H, hipD * 1.36f * H),
                    }, 16, true);
                }
            }
            else if (skirt)
            {
                bool gown = s.Clothes == FigureClothes.Nightgown;
                float hemR = (gown ? 0.16f : 0.2f) * H * g, hemD = hemR * 0.8f, hemY = (gown ? 0.06f : 0.035f) * H;
                if (kneel)
                {
                    float kz = 0.2f * H - pelvisZ;
                    Sweep(top, offset, fp, new[]
                    {
                        new Ring(waist - hipY, waistR * 1.04f * H, waistD * 1.06f * H),
                        new Ring(0f, hipR * 1.15f * H, hipD * 1.2f * H, kz * 0.2f),
                        new Ring(0.01f * H - pelvisY, hipR * 1.5f * H, kz * 0.6f + 0.08f * H, kz * 0.45f),
                    }, 16, true);
                }
                else
                {
                    Sweep(top, offset, fp, new[]
                    {
                        new Ring(waist - hipY, waistR * 1.04f * H, waistD * 1.06f * H),
                        new Ring(0f, hipR * 1.1f * H, hipD * 1.12f * H),
                        new Ring(crotch - 0.03f * H - hipY, hipR * 1.2f * H, hipD * 1.25f * H),
                        new Ring(kneeY - hipY, Mathf.Max(hemR * 0.75f, hipR * 1.25f * H), Mathf.Max(hemD * 0.75f, hipD * 1.3f * H)),
                        new Ring(hemY - hipY, hemR, hemD),
                    }, 16, true);
                }
            }

            // ---- neck and head
            Limb(skin, offset, fs.P(0f, shY - hipY - 0.01f * H, -0.01f * H), fhead.P(0f, 0.28f * hu, -0.12f * hu), fs.Z, neckR * 1.25f, neckR, neckR * 0.95f, 1f, 10);
            float hs = Mathf.Lerp(1f, 1.05f, c), nose = Mathf.Lerp(1f, 0.6f, c);
            Sweep(skin, offset, fhead, new[]
            {
                new Ring(0f, 0f, 0f, 0.2f * hu),
                new Ring(0.035f * hu, 0.12f * hu * hs, 0.1f * hu * hs, 0.19f * hu, 0.02f * hu, 2f),
                new Ring(0.15f * hu, 0.25f * hu * hs, 0.25f * hu * hs, 0.1f * hu),
                new Ring(0.3f * hu, 0.3f * hu * hs, 0.34f * hu * hs, 0.04f * hu),
                new Ring(0.4f * hu, 0.32f * hu * hs, 0.38f * hu * hs, 0.02f * hu, 0.11f * hu * nose, 24f),
                new Ring(0.52f * hu, 0.335f * hu * hs, 0.4f * hu * hs, 0f, 0.05f * hu * nose, 24f),
                new Ring(0.64f * hu, 0.34f * hu * hs, 0.41f * hu * hs, -0.01f * hu, 0.03f * hu, 3f),
                new Ring(0.78f * hu, 0.33f * hu * hs, 0.41f * hu * hs, -0.02f * hu),
                new Ring(0.9f * hu, 0.27f * hu * hs, 0.35f * hu * hs, -0.03f * hu),
                new Ring(0.97f * hu, 0.16f * hu * hs, 0.22f * hu * hs, -0.03f * hu),
                new Ring(1f * hu, 0f, 0f, -0.03f * hu),
            }, 16);
            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1f : 1f;
                var fe = Turn(fhead, new Vector3(sd * 0.33f * hu * hs, 0.36f * hu, -0.05f * hu), 0f, 0f, 0f);
                Sweep(skin, offset, fe, new[]
                {
                    new Ring(0f, 0f, 0f),
                    new Ring(0.03f * hu, 0.028f * hu, 0.06f * hu),
                    new Ring(0.12f * hu, 0.04f * hu, 0.1f * hu, -0.005f * hu),
                    new Ring(0.22f * hu, 0.035f * hu, 0.085f * hu, -0.01f * hu),
                    new Ring(0.27f * hu, 0.02f * hu, 0.05f * hu, -0.01f * hu),
                    new Ring(0.29f * hu, 0f, 0f, -0.01f * hu),
                }, 6);
            }
            // hair: a cap over the skull, and for long hair a mass down the back
            Sweep(hairB, offset, fhead, new[]
            {
                new Ring(0.5f * hu, 0.345f * hu * hs, 0.4f * hu * hs, -0.09f * hu),
                new Ring(0.66f * hu, 0.355f * hu * hs, 0.43f * hu * hs, -0.06f * hu),
                new Ring(0.8f * hu, 0.35f * hu * hs, 0.44f * hu * hs, -0.03f * hu),
                new Ring(0.92f * hu, 0.29f * hu * hs, 0.38f * hu * hs, -0.03f * hu),
                new Ring(0.99f * hu, 0.17f * hu * hs, 0.24f * hu * hs, -0.03f * hu),
                new Ring(1.03f * hu, 0f, 0f, -0.03f * hu),
            }, 16, true);
            if (s.Female || s.LongHair)
            {
                Sweep(hairB, offset, fhead, new[]
                {
                    new Ring(-0.45f * hu, 0f, 0f, -0.28f * hu),
                    new Ring(-0.4f * hu, 0.3f * hu * hs, 0.1f * hu, -0.28f * hu),
                    new Ring(-0.1f * hu, 0.36f * hu * hs, 0.16f * hu, -0.25f * hu),
                    new Ring(0.3f * hu, 0.37f * hu * hs, 0.25f * hu * hs, -0.17f * hu),
                    new Ring(0.7f * hu, 0.36f * hu * hs, 0.36f * hu * hs, -0.1f * hu),
                    new Ring(0.9f * hu, 0.3f * hu * hs, 0.33f * hu * hs, -0.06f * hu),
                    new Ring(1f * hu, 0.18f * hu * hs, 0.22f * hu * hs, -0.04f * hu),
                    new Ring(1.04f * hu, 0f, 0f, -0.04f * hu),
                }, 12);
            }

            // ---- arms
            float sleeve = coat || skirt ? 1.12f : 1.04f;
            float outward = coat ? 0.05f * H * g : 0.035f * H * g;
            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1f : 1f;
                var sh = fs.P(sd * shW, shY - hipY, -0.006f * H);
                Vector3 target, pole, handDir, handHint = fs.Z;
                bool useHandDir = true;
                var down = fs.D(sd * outward, -0.29f * H, 0.02f * H);
                var downPole = fs.D(sd * 0.3f, 0f, -1f);
                switch (s.Pose)
                {
                    case FigurePose.Reach when sd > 0f:
                        target = sh + fs.D(0.02f * H, 0.03f * H, (upArm + foreArm) * 0.97f);
                        pole = fs.D(0.4f, -1f, 0f);
                        handDir = Vector3.zero; useHandDir = false;
                        break;
                    case FigurePose.RaiseHand when sd > 0f:
                        target = sh + fs.D(0.15f, 0.8f, 0.58f).normalized * (upArm + foreArm) * 0.97f;
                        pole = fs.D(0.6f, -0.3f, -0.6f);
                        handDir = fs.D(0f, 0.25f, 1f).normalized;
                        handHint = fs.X;
                        break;
                    case FigurePose.Kneel:
                    {
                        var onThigh = Vector3.Lerp(hip[i], knee[i], 0.62f) + up * (0.05f * H * leg + 0.012f * H);
                        target = onThigh;
                        pole = fs.D(sd * 1f, 0f, -0.4f);
                        handDir = (knee[i] - hip[i]).normalized;
                        break;
                    }
                    case FigurePose.CoverEars:
                    {
                        var ear = fhead.P(sd * (0.33f * hu * hs + 0.014f * H), 0.5f * hu, -0.04f * hu);
                        target = ear - fhead.Y * (handL * 0.45f);
                        pole = fs.D(sd * 0.7f, -0.5f, 0.6f);
                        handDir = fhead.Y;
                        handHint = fhead.Z;
                        break;
                    }
                    case FigurePose.HandsTogether:
                    {
                        var t = s.HasHandTarget ? s.HandTarget : fs.P(0f, shY - hipY - 0.03f * H, 0.19f * H);
                        target = t - fs.Y * (handL * 0.4f) + fs.X * (sd * 0.013f * H);
                        pole = fs.D(sd * 1f, -1f, -0.3f);
                        handDir = (fs.Y * 0.94f + fs.Z * 0.34f).normalized;
                        break;
                    }
                    case FigurePose.HoldHand when sd * s.HoldSide > 0f:
                        target = s.HasHandTarget ? s.HandTarget : sh + fs.D(sd * 0.12f * H, -0.26f * H, 0.03f * H);
                        pole = fs.D(sd * 0.2f, 0f, -1f);
                        handDir = fs.D(sd * 0.3f, -1f, 0.1f).normalized;
                        break;
                    default:
                        target = sh + down;
                        pole = downPole;
                        handDir = Vector3.zero; useHandDir = false;
                        break;
                }
                var elbow = Elbow(sh, target, upArm, foreArm, pole, out var wrist);
                var fore = (wrist - elbow).normalized;
                if (!useHandDir) handDir = (fore + fs.D(-sd * 0.1f, 0f, 0.06f)).normalized;
                Limb(top, offset, sh, elbow, fs.Z, 0.036f * H * limb * sleeve, 0.03f * H * limb * sleeve, 0.025f * H * limb * sleeve, 1f, 10);
                Limb(top, offset, elbow, wrist, fs.Z, 0.026f * H * limb * sleeve, 0.025f * H * limb * sleeve, 0.019f * H * limb * sleeve, 1f, 10);
                // hand: a flat mitten with a thumb on the leading edge
                var fhd = Along(wrist, wrist + handDir, handHint, out _);
                float th = 0.011f * H * limb, w = 0.024f * H * limb;
                Sweep(skin, offset, fhd, new[]
                {
                    new Ring(-0.012f * H, 0f, 0f),
                    new Ring(0f, th * 0.9f, w * 0.8f),
                    new Ring(0.35f * handL, th, w),
                    new Ring(0.55f * handL, th * 0.85f, w * 0.95f),
                    new Ring(0.85f * handL, th * 0.7f, w * 0.8f),
                    new Ring(0.97f * handL, th * 0.45f, w * 0.55f),
                    new Ring(handL, 0f, 0f),
                }, 8);
                var t0 = fhd.P(0f, 0.15f * handL, w * 0.55f);
                Limb(skin, offset, t0, t0 + (fhd.Y * 0.8f + fhd.Z * 0.6f).normalized * 0.042f * H * limb, fhd.X, 0.009f * H * limb, 0.008f * H * limb, 0.0065f * H * limb, 1f, 6);
            }
        }

        static string Mat(string m) => string.IsNullOrEmpty(m) ? "silhouette" : m;

        // ------------------------------------------------------------------ math

        /// <summary>Unity's Euler order (roll about Z, then pitch about X, then yaw about Y) applied to v.</summary>
        static Vector3 Rot(Vector3 v, float pitch, float yaw, float roll)
        {
            float r = roll * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, y = yaw * Mathf.Deg2Rad;
            float cz = Mathf.Cos(r), sz = Mathf.Sin(r);
            v = new Vector3(v.x * cz - v.y * sz, v.x * sz + v.y * cz, v.z);
            float cx = Mathf.Cos(p), sx = Mathf.Sin(p);
            v = new Vector3(v.x, v.y * cx - v.z * sx, v.y * sx + v.z * cx);
            float cy = Mathf.Cos(y), sy = Mathf.Sin(y);
            return new Vector3(v.x * cy + v.z * sy, v.y, -v.x * sy + v.z * cy);
        }

        /// <summary>A frame rotated about its own axes, with its origin moved to 'pivot' (in f's local space).</summary>
        static Frame Turn(Frame f, Vector3 pivot, float pitch, float yaw, float roll)
        {
            var x = Rot(Vector3.right, pitch, yaw, roll);
            var y = Rot(Vector3.up, pitch, yaw, roll);
            var z = Rot(Vector3.forward, pitch, yaw, roll);
            return new Frame { O = f.P(pivot.x, pivot.y, pivot.z), X = f.D(x.x, x.y, x.z), Y = f.D(y.x, y.y, y.z), Z = f.D(z.x, z.y, z.z) };
        }

        /// <summary>Frame at a with +Y towards b and +Z as close to 'hint' as possible.</summary>
        static Frame Along(Vector3 a, Vector3 b, Vector3 hint, out float len)
        {
            var d = b - a;
            len = d.magnitude;
            var y = len > 1e-5f ? d / len : Vector3.up;
            var z = hint - y * Vector3.Dot(hint, y);
            if (z.sqrMagnitude < 1e-4f)
            {
                var alt = Mathf.Abs(y.y) < 0.9f ? Vector3.up : Vector3.forward;
                z = alt - y * Vector3.Dot(alt, y);
            }
            z.Normalize();
            return new Frame { O = a, X = Vector3.Cross(y, z), Y = y, Z = z };
        }

        /// <summary>Two-bone reach: the elbow for shoulder s reaching for t (clamped to the arm's length), bending towards 'pole'.</summary>
        static Vector3 Elbow(Vector3 s, Vector3 t, float l1, float l2, Vector3 pole, out Vector3 wrist)
        {
            var d = t - s;
            float dist = d.magnitude;
            var dir = dist > 1e-5f ? d / dist : Vector3.down;
            dist = Mathf.Clamp(dist, Mathf.Abs(l1 - l2) + 1e-3f, (l1 + l2) * 0.999f);
            wrist = s + dir * dist;
            float a = (l1 * l1 - l2 * l2 + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));
            var pd = pole - dir * Vector3.Dot(pole, dir);
            if (pd.sqrMagnitude < 1e-6f)
            {
                pd = Vector3.Cross(dir, Vector3.forward);
                if (pd.sqrMagnitude < 1e-6f) pd = Vector3.Cross(dir, Vector3.up);
            }
            pd.Normalize();
            return s + dir * a + pd * h;
        }

        // ------------------------------------------------------------------ geometry

        /// <summary>A limb from joint a to joint e with rounded ends that fill the joints (radius r0 at a, rm midway, r1 at e).</summary>
        static void Limb(MeshBuilder b, Vector3 off, Vector3 a, Vector3 e, Vector3 hint, float r0, float rm, float r1, float flat, int seg)
        {
            var f = Along(a, e, hint, out float L);
            Sweep(b, off, f, new[]
            {
                new Ring(-r0 * 0.9f, 0f, 0f),
                new Ring(-r0 * 0.55f, r0 * 0.82f, r0 * 0.82f * flat),
                new Ring(0f, r0, r0 * flat),
                new Ring(L * 0.45f, rm, rm * flat),
                new Ring(L, r1, r1 * flat),
                new Ring(L + r1 * 0.55f, r1 * 0.82f, r1 * 0.82f * flat),
                new Ring(L + r1 * 0.9f, 0f, 0f),
            }, seg);
        }

        /// <summary>
        /// Rings along +Y of frame f: elliptical cross-sections (Rx along X, Rz along Z, centre shifted Zc along Z);
        /// a ring with both radii 0 closes the end. Push/Sharp bulge the front (+Z) of a ring (nose, brow, chin).
        /// Normals come from the surface itself (smooth). twoSided adds an inner, reversed skin (open hems, collars).
        /// </summary>
        static void Sweep(MeshBuilder b, Vector3 off, Frame f, Ring[] rings, int seg, bool twoSided = false)
        {
            if (b == null || rings == null || rings.Length < 2 || seg < 3) return;
            Fill(f, rings, seg, 1f);
            Emit(b, off, f, rings, seg, false);
            if (!twoSided) return;
            Fill(f, rings, seg, 0.97f);
            Emit(b, off, f, rings, seg, true);
        }

        static void Fill(Frame f, Ring[] rings, int seg, float scale)
        {
            Pts.Clear();
            for (int r = 0; r < rings.Length; r++)
            {
                var g = rings[r];
                for (int i = 0; i < seg; i++)
                {
                    float a = i / (float)seg * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    float bump = g.Push > 0f && sa > 0f ? g.Push * Mathf.Pow(sa, g.Sharp) : 0f;
                    Pts.Add(f.P(ca * g.Rx * scale, g.Y, g.Zc + (sa * g.Rz + bump) * scale));
                }
            }
        }

        static void Emit(MeshBuilder b, Vector3 off, Frame f, Ring[] rings, int seg, bool flip)
        {
            int nr = rings.Length, start = b.V.Count;
            float s = b.TexScale > 0f ? b.TexScale : 1f, v = 0f, around = 0f;
            for (int r = 0; r < nr; r++) around = Mathf.Max(around, Mathf.PI * (rings[r].Rx + rings[r].Rz));   // texture metres round the widest ring
            around = Mathf.Max(around, 0.001f) / s;
            for (int r = 0; r < nr; r++)
            {
                if (r > 0) v += Vector3.Distance(Pts[r * seg], Pts[(r - 1) * seg]);
                for (int i = 0; i <= seg; i++)
                {
                    int k = i % seg;
                    var du = Pts[r * seg + (k + 1) % seg] - Pts[r * seg + (k + seg - 1) % seg];
                    var dv = Pts[Mathf.Min(r + 1, nr - 1) * seg + k] - Pts[Mathf.Max(r - 1, 0) * seg + k];
                    var n = Vector3.Cross(dv, du);
                    if (n.sqrMagnitude < 1e-14f) n = r == 0 ? -f.Y : f.Y;   // a closed end
                    n.Normalize();
                    b.V.Add(Pts[r * seg + k] + off);
                    b.N.Add(flip ? -n : n);
                    b.UV.Add(new Vector2(i / (float)seg * around, v / s));
                    b.C.Add(b.Tint);
                }
            }
            int st = seg + 1;
            for (int r = 0; r < nr - 1; r++)
            {
                bool lowPole = rings[r].Pole, highPole = rings[r + 1].Pole;
                for (int i = 0; i < seg; i++)
                {
                    int a = start + r * st + i, bb = a + 1, cc = a + st, d = cc + 1;
                    if (!highPole) Tri(b, a, cc, d, flip);
                    if (!lowPole) Tri(b, a, d, bb, flip);
                }
            }
        }

        static void Tri(MeshBuilder b, int i0, int i1, int i2, bool flip)
        {
            b.T.Add(i0);
            if (flip) { b.T.Add(i2); b.T.Add(i1); }
            else { b.T.Add(i1); b.T.Add(i2); }
        }
    }
}
