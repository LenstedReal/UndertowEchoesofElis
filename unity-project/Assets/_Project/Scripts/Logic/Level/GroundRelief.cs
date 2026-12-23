using System;

namespace Undertow.Logic
{
    public static class GroundRelief
    {
        public static float Height(string material)
        {
            switch(material)
            {
                case "mud": return .023f;
                case "sand": return .031f;
                case "cobble": return .013f;
                case "stone": return .008f;
                case "wood": return .003f;
                case "temple_floor": return .005f;
                case "deck": case "deck_dry": return .004f;
                default: return 0f;
            }
        }

        // Pin the perimeter to the collision plane, including T joints and stair landings.
        public static float Sample(FloorPiece f,string material,float x,float z)
        {
            var r=f.Rect;
            double w=Math.Min(Math.Min(x,r.W-x),Math.Min(z,r.D-z));
            double edge=Math.Max(0,Math.Min(1,w*2.5));
            double u=x+r.X, v=z+r.Z;
            double ripple;
            switch (material)
            {
                case "deck": case "deck_dry": case "wood":
                    // A warped plank rises across the grain but hardly changes along its length.
                    ripple=.62*Math.Sin(7*u+.21*Math.Sin(v)) * Math.Cos(.84*v)
                           +.38*Math.Sin(13*u+.17*v); break;
                case "sand":
                    double crest=v*3+.62*Math.Sin(u*1.7+.23*v)+.28*Math.Cos(1.2*v-u);
                    ripple=.47*Math.Sin(crest)+.17*Math.Cos(crest*2.6)+.36*Math.Cos(.95*v-.85*u); break;
                case "mud":
                    ripple=.52*Math.Cos(1.8*v+u)+.29*Math.Sin(5*u-v)+.19*Math.Cos(9*v+3*u); break;
                case "cobble":
                    // Camber down to both kerbs, with shallow ruts and worn offset courses.
                    double row = Math.Floor(v*2.5);
                    ripple=.63*Math.Cos((u+.25*row)*4*Math.PI)*Math.Cos(v*5*Math.PI)
                           -.37*Math.Cos(3.4*u+.15*Math.Sin(v)); break;
                default:
                    // Rounded, slightly uneven square slabs separated by recessed joints.
                    double crown=Math.Min(Math.Abs(Math.Sin(u*Math.PI)),Math.Abs(Math.Sin(v*Math.PI)));
                    ripple=.72*(Math.Min(1,crown*2.8)-.65)+.28*Math.Sin(2.91*u-v); break;
            }
            return (float)(Height(material)*edge*edge*(3-2*edge)*ripple);
        }
    }
}
