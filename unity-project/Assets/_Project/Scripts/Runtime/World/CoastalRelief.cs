using UnityEngine;
using Undertow.Logic;

namespace Undertow
{
    // Independent random stream: changing the shore must never move a puzzle object.
    // Everything inside the walkable rectangles is either flush trim or above head level.
    static class CoastalRelief
    {
        public static void Build(World w)
        {
            var rng = new Rng(1724 + 317 * w.Act.Id);
            switch (w.Act.Id)
            {
                case 1: StormDeck(w, rng); break;
                case 2: Graveyard(w, rng); break;
                case 3: Saltmere(w, rng); break;
                case 4: Sanctuary(w, rng); break;
            }
        }

        // Jointed coastal rock, windward side sheared. The last ring slopes to a broken summit.
        static void Crag(MeshBuilder b, Rng rng, Vector3 foot, float radius, float height)
        {
            const int n = 9;
            float start = rng.Range(0f, 6.28f);
            float lean = rng.Range(-.28f, .28f);
            var ring = new Vector3[n];
            var next = new Vector3[n];
            for (int layer = 0; layer < 5; layer++)
            {
                float k = layer * .25f;
                for (int j = 0; j < n; j++)
                {
                    float a = start + j * (Mathf.PI * 2 / n);
                    float r = radius * (1f - .55f*k) * rng.Range(.72f, 1.1f);
                    next[j] = foot + new Vector3(Mathf.Cos(a)*r + lean*radius*k,
                        height*(k + rng.Range(-.07f,.07f)), Mathf.Sin(a)*r*.78f);
                }
                if (layer > 0)
                {
                    for (int j = 0; j < n; j++)
                    {
                        int m = (j+1)%n;
                        b.Quad(ring[j], ring[m], next[m], next[j]);
                    }
                }
                var swap = ring;
                ring = next;
                next = swap;
            }
            var peak = foot + new Vector3(lean*radius, height*1.03f, 0);
            for (int j = 0; j < n; j++) b.Tri(peak,ring[j],ring[(j+1)%n]);
        }

        static void StormDeck(World w, Rng rng)
        {
            var reef = w.Kit.B("Requiem reefs", "stone", 3.4f);
            for (int i=0; i<7; i++)
            {
                float x = i%2==0 ? -17f : 33f;
                float z = i*17f - 2f;
                for (int j=0; j<7; j++)
                    Crag(reef,rng,new Vector3(x+rng.Range(-4f,4f),-9f,z+rng.Range(-6f,6f)),
                        rng.Range(1.3f,4f),rng.Range(4f,j==0?17f:9f));
            }
            // Hand-forged straps across the weather deck, inset into the waterway at the rail.
            var iron = w.Kit.B("Scuppers", "darkmetal", .6f);
            var brass = w.Kit.B("Scuppers", "brass", .28f);
            foreach (var f in w.Level.Floors)
            {
                if (f.Sloped || f.Room.Kind != RoomKind.Deck || f.Room.Id=="a1_boat") continue;
                var r = f.Rect;
                foreach (float x in new[]{f.Room.Rect.X+.27f, f.Room.Rect.MaxX-.27f})
                {
                    if (x < r.X+.1f || x > r.MaxX-.1f) continue;
                    for (float z=Mathf.Ceil((r.Z+.5f)/2f)*2f; z<r.MaxZ-.5f; z+=2f)
                    {
                        var p = new Vector3(x, f.Y0, z);
                        iron.Box(p,new Vector3(.17f,.016f,.43f));
                        for(int i=-2;i<=2;i++)
                            brass.Box(p + new Vector3(0,.009f,i*.06f),new Vector3(.14f,.006f,.014f));
                        for(int side=-1;side<=1;side+=2)
                            brass.Cylinder(p+Vector3.forward*(side*.18f),Quaternion.identity,.015f,.02f,.013f,8);
                    }
                }
            }
            // Strops, sheaves and running tackle hanging from the yards, outboard of the sails.
            var line = w.Kit.B("Running tackle","rope",.26f);
            var blocks = w.Kit.B("Running tackle","wood_dark",.45f);
            var axle = Quaternion.Euler(90,0,0);
            foreach(var yard in new[]{new Vector4(11.5f,7.2f,7.5f,4.04f),
                new Vector4(8,10.2f,29.4f,7.15f),new Vector4(8,9.2f,47.5f,6.15f)})
            for(int side=-1;side<=1;side+=2)
            {
                var top = new Vector3(yard.x+side*yard.w,yard.y,yard.z);
                var upper = top-Vector3.up*.45f;
                var lower = upper-Vector3.up*rng.Range(1.55f,2.65f);
                line.Rope(top,upper,0,.026f,3);
                foreach(var p in new[]{upper,lower})
                {
                    for(int face=-1;face<=1;face+=2)
                        blocks.Cylinder(p+Vector3.forward*(face*.08f-.024f),axle,.048f,.18f,.18f,12);
                    iron.Cylinder(p-Vector3.forward*.12f,axle,.24f,.05f,.05f,8);
                }
                for(int j=-1;j<=1;j++)
                    line.Rope(upper+Vector3.right*(j*.12f),lower+Vector3.right*(j*.12f),0,.021f,4);
                line.Rope(lower, new Vector3(yard.x, yard.y-.6f, yard.z-.8f),.44f,.019f,9);
            }
        }

        public static float Strand(RectXZ r, float x, float z)
        {
            float a = x-Mathf.Clamp(x,r.X,r.MaxX), b=z-Mathf.Clamp(z,r.Z,r.MaxZ);
            float d = Mathf.Sqrt(a*a+b*b);
            float bars = .14f*Mathf.Sin(2.1f*x+.91f*z)+.07f*Mathf.Sin(3.8f*z-x)+.11f*Mathf.Cos(4*d);
            return -.38f*d + Mathf.Clamp01(d*1.8f)*bars;
        }

        public static void Wrack(World w, RectXZ r)
        {
            var rng = new Rng((int)r.Z + 440);
            var shell = w.Kit.B("Strand line", "bone", .17f);
            var reeds = w.Kit.B("Strand line", "hedge", .5f);
            for(int i=0;i<95;i++)
            {
                float x=rng.Range(r.X,r.MaxX), z=rng.Range(r.Z,r.MaxZ);
                float d=rng.Range(.19f,1.44f);
                switch(i%4)
                {
                    case 0: x=r.X-d; break;
                    case 1: x=r.MaxX+d; break;
                    case 2: z=r.Z-d; break;
                    default: z=r.MaxZ+d; break;
                }
                if(w.Act.RoomAt(x,z)!=null) continue;
                var p=new Vector3(x,Strand(r,x,z)-.025f,z);
                float size=rng.Range(.03f,.09f);
                shell.Cylinder(p,Quaternion.Euler(rng.Range(-20f,20f),i*37,12),size*.85f,size,size*.36f,7);
                if(d>.9f) continue;
                for(int k=0;k<9;k++)
                {
                    var tip=p+new Vector3(rng.Range(-.2f,.11f),rng.Range(.16f,.58f),rng.Range(-.1f,.22f));
                    var root=p+new Vector3(rng.Range(-.05f,.05f),-.08f,rng.Range(-.05f,.05f));
                    var mid=Vector3.Lerp(root,tip,.56f)+Vector3.up*.06f;
                    reeds.Tube(new[]{root,mid,tip},.006f,3);
                }
            }
        }

        static void Graveyard(World w, Rng rng)
        {
            // The crescent of a stranded hull beside each open bridge. Frames thin out toward the break.
            foreach(var id in new[]{"a2_g2","a2_plank","a2_sunk"})
            {
                var r=w.Act.Room(id).Rect;
                var ribs=w.Kit.B(id,"hull_dark",1.2f);
                var weed=w.Kit.B(id,"algae");
                float x = id=="a2_plank" ? r.MaxX+6.5f : r.X-6.5f;
                var keel=new Vector3(x,-.86f,r.Z);
                ribs.Box(keel+Vector3.forward*(r.D*.5f),new Vector3(.34f,.37f,r.D));
                for(int i=0;i<14;i++)
                {
                    float t=(i+.5f)/14f;
                    float span=1.35f+1.33f*Mathf.Sin(Mathf.PI*t);
                    var p=keel+Vector3.forward*(t*r.D);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(rng.Chance(.12f)) continue;
                        var end=p+new Vector3(side*span,rng.Range(.64f,3.2f),.11f);
                        ribs.Tube(new[]{p,p+new Vector3(side*span*.65f,.28f,0),end},.117f,7);
                        var tail=end+new Vector3(.14f,-rng.Range(.31f,1.4f),.13f);
                        weed.Rope(end,tail,.12f,.029f,5);
                    }
                }
            }
        }

        static void Saltmere(World w,Rng rng)
        {
            var face=w.Kit.B("Saltmere cliffs","stone",2.8f);
            var grass=w.Kit.B("Saltmere cliffs","hedge",.45f);
            var path=w.Act.Room("a3_cliff");
            // Sloping talus below both railings, joining the chapel's granite foundation.
            for(int side=-1;side<=1;side+=2)
            {
                float edge=side<0?path.Rect.Z:path.Rect.MaxZ;
                float Height(float x,float d)
                {
                    float uneven=.22f*Mathf.Sin(x*1.48f+d)+.15f*Mathf.Sin(x*5.3f-3*d);
                    return path.FloorAt(x,edge)-.08f-.37f*d*d+Mathf.Min(1,d)*uneven;
                }
                face.Grid(new Vector3(path.Rect.X,0,side<0?edge-5:edge),new Vector2(path.Rect.W,5f),
                    96,24,(x,z)=>Height(x+path.Rect.X,side<0?5-z:z),2.8f);
                for(int i=0;i<56;i++)
                {
                    float x=rng.Range(57f,73f);
                    float d=rng.Range(.2f,1.2f);
                    var p=new Vector3(x,Height(x,d)-.08f,edge+side*d);
                    for(int j=0;j<11;j++)
                    {
                        var root=p+new Vector3(rng.Range(-.1f,.1f),0,rng.Range(-.1f,.1f));
                        var blade=new Vector3(rng.Range(-.26f,.06f),rng.Range(.2f,.54f),rng.Range(-.13f,.13f));
                        grass.Tri(root,root+blade,root+Vector3.forward*.026f);
                        grass.Tri(root,root+Vector3.forward*.026f,root+blade);
                    }
                }
                for(int j=0;j<26;j++)
                    Crag(face,rng,new Vector3(rng.Range(57f,73f),-4f,edge+side*rng.Range(2f,5f)),
                        rng.Range(.6f,1.45f),rng.Range(3.4f,5.25f));
            }
            for(int i=0;i<23;i++)
                Crag(face,rng,new Vector3(rng.Range(90.5f,96f),-4f,rng.Range(48f,79f)),
                    rng.Range(.77f,2.05f),rng.Range(3.4f,6.2f));

            // Raised kerbs and cast grates become visible when the clock drains the streets.
            var stone=w.Kit.B("Saltmere drainage","stone",.65f);
            var iron=w.Kit.B("Saltmere drainage","iron",.42f);
            var drain=w.Kit.B("Saltmere drainage","black");
            foreach(var id in new[]{"a3_lane","a3_street","a3_square"})
            {
                var r=w.Act.Room(id).Rect;
                bool alongX=id=="a3_lane";
                var rot=Quaternion.Euler(0,alongX?90:0,0);
                int count=Mathf.FloorToInt((alongX?r.W:r.D)/.62f);
                for(int i=0;i<count;i++)
                for(int side=0;side<2;side++)
                {
                    float t=.62f*i+.31f;
                    var p=alongX?new Vector3(r.X+t,0,side==0?r.Z+.32f:r.MaxZ-.32f)
                        :new Vector3(side==0?r.X+.32f:r.MaxX-.32f,0,r.Z+t);
                    if (i%8!=4)
                    {
                        stone.Box(p,new Vector3(.34f,rng.Range(.045f,.067f),.608f),rot);
                        continue;
                    }
                    drain.Box(p,new Vector3(.34f,.031f,.608f),rot);
                    for(int bar=0;bar<9;bar++)
                        iron.Box(p+rot*new Vector3(0,.024f,(bar-4)*.072f),new Vector3(.34f,.02f,.022f),rot);
                    for(int j=-1;j<=1;j+=2)
                        iron.Box(p+rot*new Vector3(.16f*j,.023f,0),new Vector3(.024f,.021f,.61f),rot);
                }
            }
        }

        static void Sanctuary(World w,Rng rng)
        {
            var sand=w.Kit.B("Drowned sanctuary","sand",3.1f);
            var pillars=w.Kit.B("Drowned sanctuary","temple",2f);
            // Out beyond the glass. Stop before the line of the Tide Stair, including at high tide.
            float Bed(float x,float z) => -4.65f+.7f*Mathf.Sin(.27f*x+.16f*z)+
                .27f*Mathf.Cos(.93f*z-.21f*x)+.09f*Mathf.Sin(3.2f*z+.26f*x);
            sand.Grid(new Vector3(22.62f,0,59f),new Vector2(41f,30f),100,90,
                (x,z)=>Bed(x+22.62f,z+59f),3.1f);
            for(int i=0;i<18;i++)
            {
                float z=60+i%9*3.3f, x=34+(i/9)*9.5f;
                var p=new Vector3(x,Bed(x,z)-.3f,z);
                float h=i%4==1?3.8f:10.6f;
                pillars.Cylinder(p,Quaternion.identity,h,.74f,.56f,14,true,1.8f);
                pillars.Cylinder(p+Vector3.up*(h-.45f),Quaternion.identity,.46f,.62f,.97f,14);
                pillars.Box(p+Vector3.up*h,new Vector3(2,.42f,2));
                if(i%9<8 && i%4!=1 && i%4!=0)
                {
                    var end=new Vector3(x,Bed(x,z+3.3f)-.3f+h,z+3.3f);
                    pillars.Tube(new[]{p+Vector3.up*h,end},.48f,8);
                }
            }
            var kelp=w.Kit.B("Drowned sanctuary","algae");
            for(int i=0;i<88;i++)
            {
                float x=rng.Range(23f,34f), z=rng.Range(60f,79f);
                var p=new Vector3(x,Bed(x,z)-.17f,z);
                var frond=new Vector3[9];
                float height=rng.Range(1.4f,6.4f);
                for(int k=0;k<9;k++)
                    frond[k]=p+new Vector3(.19f*Mathf.Sin(k*1.23f+i),k*height/8f,k*.12f);
                kelp.Tube(frond,.047f,5);
            }
            // Bronze ribs and setting marks follow the four mirror alcoves. No emissive material here:
            // the player's reflected light is what makes the metal read.
            var trim=w.Kit.B("Tidal vault","brass",.46f);
            var stone=w.Kit.B("Tidal vault","temple",1.6f);
            for(int i=1;i<=4;i++)
            {
                var room=w.Act.Room("a4_m"+i+"r");
                var r=room.Rect;
                foreach(float z in new[]{r.Z+1f,r.MaxZ-1f})
                {
                    var arch=new Vector3[21];
                    for(int j=0;j<arch.Length;j++)
                    {
                        float a=j*Mathf.PI/20f;
                        arch[j]=new Vector3(r.Center.X+Mathf.Cos(a)*(r.W*.5f),
                            room.CeilH-1.72f+1.68f*Mathf.Sin(a),z);
                    }
                    stone.Tube(arch,.19f,8);
                    for(int j=0;j<arch.Length;j++) arch[j].y-=.18f;
                    trim.Tube(arch,.033f,6);
                    for(int j=0;j<i;j++)
                    {
                        var mark=arch[10]+new Vector3((j-(i-1)*.5f)*.15f,-.025f,0);
                        trim.Box(mark,new Vector3(.074f,.095f,.27f));
                    }
                }
            }
            PilchardShoal.Create(w,rng);
        }
    }

    // One mesh for the shoal. Travel on a closed path, bending the tail much further than the nose.
    public sealed class PilchardShoal : MonoBehaviour
    {
        Mesh _mesh;
        Renderer _renderer;
        Vector3[] _rest, _live;
        float[] _phase, _flex;

        public static void Create(World w,Rng rng)
        {
            var b=new MeshBuilder();
            const int count=37;
            var phases = new float[count];
            var offsets = new Vector3[count];
            var first=new int[count];
            for(int i=0;i<count;i++)
            {
                first[i]=b.VertexCount;
                phases[i]=rng.Range(0f,6.28f);
                var p=offsets[i]=new Vector3(rng.Range(-1.4f,1.4f),rng.Range(-1f,1f),rng.Range(-3.4f,3.4f));
                var head=p+Vector3.forward*.31f;
                var tail=p-Vector3.forward*.26f;
                var up=p+Vector3.up*.088f;
                var down=p-Vector3.up*.081f;
                foreach(int side in new[]{-1,1})
                {
                    var flank=p+Vector3.right*(side*.046f);
                    var fin=tail+new Vector3(0,side*.115f,-.135f);
                    var notch=tail-Vector3.forward*.075f;
                    b.Tri(head,side<0?flank:up,side<0?up:flank);
                    b.Tri(head,side<0?down:flank,side<0?flank:down);
                    b.Tri(tail,side<0?up:flank,side<0?flank:up);
                    b.Tri(tail,side<0?flank:down,side<0?down:flank);
                    b.Tri(tail,fin,notch);
                    b.Tri(tail,notch,fin);
                }
            }
            var go=Kit.Object("Pilchards",w.Root,new Vector3(27f,3.6f,68f),Quaternion.identity,b,"silhouette",false);
            var s=go.AddComponent<PilchardShoal>();
            s._renderer=go.GetComponent<Renderer>();
            s._mesh=go.GetComponent<MeshFilter>().sharedMesh;
            s._mesh.MarkDynamic();
            s._rest=s._mesh.vertices;
            s._live=(Vector3[])s._rest.Clone();
            s._phase=new float[s._rest.Length];
            s._flex=new float[s._rest.Length];
            int fish=0;
            for(int j=0;j<s._rest.Length;j++)
            {
                if(fish+1<count && j==first[fish+1]) fish++;
                s._phase[j]=phases[fish];
                s._flex[j]=Mathf.Clamp01((offsets[fish].z-s._rest[j].z)*2.5f);
            }
            s._mesh.bounds=new Bounds(Vector3.zero,new Vector3(4,4,9));
        }

        void Update()
        {
            float t=Time.time;
            float a=.23f*t;
            transform.localPosition=new Vector3(27.3f+2.35f*Mathf.Cos(a),3.7f+.85f*Mathf.Sin(a*2),68+7.2f*Mathf.Sin(a));
            transform.localRotation=Quaternion.LookRotation(new Vector3(-2.35f*Mathf.Sin(a),1.7f*Mathf.Cos(2*a),7.2f*Mathf.Cos(a)));
            if(!_renderer.isVisible || Time.deltaTime<=0) return;
            for(int i=0;i<_rest.Length;i++)
            {
                float k=_flex[i];
                var p=_rest[i];
                p.x+=.13f*k*k*Mathf.Sin(t*12+_phase[i]-k);
                p.y+=.17f*Mathf.Sin(t*1.5f+_phase[i]);
                _live[i]=p;
            }
            _mesh.vertices=_live;
        }

        void OnDestroy()
        {
            if(_mesh) Destroy(_mesh);
        }
    }
}
