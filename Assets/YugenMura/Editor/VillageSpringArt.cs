using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        sealed class PaintedMesh
        {
            public readonly List<Vector3> points = new();
            public readonly List<Color> colors = new();
            public readonly List<int> triangles = new();

            public int Vertex(Vector3 p, Color color)
            {
                points.Add(p);
                colors.Add(color);
                return points.Count - 1;
            }

            public void Triangle(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            public Mesh Create(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }

        static Material Scenic(string name, int color, float wind = 0, bool doubleSided = false)
        {
            var m = new Material(Shader.Find("Yugen Mura/Scenic Surface")) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", VillageWorld.Hex(color));
            m.SetFloat("_Wind", wind);
            m.SetFloat("_Cull", doubleSided ? 0 : 2);
            return Save(m, Generated + "/Materials/" + name + ".mat");
        }

        static MeshRenderer InstallArt(Transform parent, string name, Mesh mesh, Material material)
        {
            var node = Group(name,parent,Vector3.zero).gameObject;
            node.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        static readonly Color[] BloomColors = { VillageWorld.Hex(0xF9B5C7),VillageWorld.Hex(0xFFDBC9),
            VillageWorld.Hex(0xE77CA0), VillageWorld.Hex(0xF9CCD4), VillageWorld.Hex(0xFFE8DB) };
        static readonly Color[] GroveColors = { VillageWorld.Hex(0x566D39),VillageWorld.Hex(0x749150),VillageWorld.Hex(0x3B674D) };
        static readonly Dictionary<int,(Mesh bark,Mesh close,Mesh far)> treeArt = new();
        static Material barkArt, blossomsArt;

        static void SpringTree(float x,float z,float scale,bool cherry,bool physical = true, float ground = -1000, Transform parent = null)
        {
            int variation = Mathf.Abs(Mathf.RoundToInt(x*33+z*19))%6+(cherry ? 0 : 6);
            if (!treeArt.TryGetValue(variation,out var meshes))
                treeArt[variation] = meshes = MakeTree(variation,cherry);
            if (!barkArt) barkArt = Scenic("Cedar bark vertex color",0xFFFFFF);
            if (!blossomsArt) blossomsArt = Scenic("Spring foliage vertex color",0xFFFFFF,.9f,true);
            var p = ground < -900 ? Site(cherry ? "Budding cherry" : "Mountain cedar",x,z)
                : Group("Woodland silhouette",parent ? parent : environment,P(x,ground,z));
            p.localScale = Vector3.one*scale;
            p.localEulerAngles = P(0,(x*67+z*27)%360,0);
            if (!physical)
            {
                InstallArt(p,"Distant tinted crown",meshes.far,blossomsArt);
                return;
            }
            var trunk = p.gameObject.AddComponent<CapsuleCollider>();
            trunk.radius=.26f;
            trunk.height=2.35f;
            trunk.center=Vector3.up*1.14f;
            var bark = InstallArt(p,"Curved trunk and limbs",meshes.bark,barkArt);
            var canopy = InstallArt(p,"Layered flowers",meshes.close,blossomsArt);
            var low = InstallArt(p,"Cluster silhouette",meshes.far,blossomsArt);
            var lod=p.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.085f,new Renderer[]{bark,canopy}),new LOD(.009f,new Renderer[]{bark,low})});
            lod.RecalculateBounds();
        }

        static (Mesh,Mesh,Mesh) MakeTree(int variation,bool cherry)
        {
            var seed = new System.Random(151+variation*997);
            float Range(float a,float b) => Mathf.Lerp(a,b,(float)seed.NextDouble());
            var bark = new PaintedMesh();
            var close = new PaintedMesh();
            var far = new PaintedMesh();
            var palette = cherry ? BloomColors : GroveColors;
            Vector3 knee = P(Range(-.45f,.45f),2.15f,Range(-.35f,.35f));
            Vector3 leader=knee+P(Range(-.6f,.6f),3.6f,Range(-.6f,.6f));
            Tube(bark,P(0,-.38f,0),knee*.48f,knee, .38f,.17f,9);
            Tube(bark,knee,knee+P(.28f,1.9f,.25f),leader,.20f,.035f,8);
            for(int b=0;b<8;b++)
            {
                float angle=b*2.39996f+Range(-.42f,.42f);
                float span=b==7 ?.38f : Range(1.5f,3.3f)*(cherry?1:.63f);
                var start=knee+P(0,b*.21f-.25f,0);
                var end=knee+P(Mathf.Cos(angle)*span,Range(1.55f,3.35f)+b*.12f,Mathf.Sin(angle)*span);
                var bend=Vector3.Lerp(start,end,.52f)-Vector3.up*Range(.08f,.42f);
                Tube(bark,start,bend,end,Range(.10f,.16f),.024f,6);
                for(int j=0;j<3;j++)
                {
                    var spread=P(Range(-.65f,.65f),Range(.14f,.72f),Range(-.65f,.65f));
                    var tip=end+spread;
                    Tube(bark,Vector3.Lerp(bend,end,j*.26f+.21f),end,tip,.047f,.012f,5);
                    var color=palette[(b+j+variation)%palette.Length];
                    BloomLobe(far,tip,color,Range(.53f,.83f),4,8);
                    for(int k=0;k<6;k++)
                    {
                        float az=Range(0,Mathf.PI*2), r=Range(.18f,.80f);
                        var clump=tip+P(Mathf.Cos(az)*r,Range(-.38f,.44f),Mathf.Sin(az)*r);
                        BloomLobe(close,clump,Color.Lerp(color,palette[(b+k+1)%palette.Length],Range(.12f,.52f)),Range(.28f,.51f),6,10);
                        if(!cherry) continue;
                        for (int petal=0;petal<5;petal++)
                        {
                            float t=Range(0,6.283f);
                            var front=clump+P(Mathf.Cos(t)*Range(.28f,.54f),Range(-.18f,.4f),Mathf.Sin(t)*Range(.28f,.54f));
                            Flower(close,front,P(Mathf.Cos(t),Range(.18f,.7f),Mathf.Sin(t)),Range(.073f,.145f),palette[(b+petal+2)%palette.Length]);
                        }
                    }
                }
            }
            return (bark.Create("Cherry sinuous bark "+variation),close.Create("Cherry fine clusters "+variation),far.Create("Cherry outer silhouette "+variation));
        }

        static void Tube(PaintedMesh art,Vector3 start,Vector3 control,Vector3 end,float root,float tip,int sides)
        {
            int offset=art.points.Count;
            const int steps=5;
            for(int step=0;step<=steps;step++)
            {
                float t=step/(float)steps;
                var from=Vector3.Lerp(start,control,t);
                var to=Vector3.Lerp(control,end,t);
                var tangent=(to-from).normalized;
                var right=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.9f?Vector3.forward:Vector3.up).normalized;
                var normal=Vector3.Cross(tangent,right);
                for(int side=0;side<sides;side++)
                {
                    float a=side*6.283185f/sides;
                    float w=Mathf.Lerp(root,tip,t)*(1+.13f*Mathf.Sin(a*3+t*1.8f));
                    Color color=Color.Lerp(VillageWorld.Hex(0x4F382D),VillageWorld.Hex(0x88634E),.27f+.28f*Mathf.Sin(a*2+t*4)+.2f*t);
                    art.Vertex(Vector3.Lerp(from,to,t)+w*(right*Mathf.Cos(a)+normal*Mathf.Sin(a)),color);
                    if(step==steps) continue;
                    int u=offset+step*sides+side,v=offset+step*sides+(side+1)%sides;
                    art.Triangle(u,v,u+sides);
                    art.Triangle(v,v+sides,u+sides);
                }
            }
        }

        static void BloomLobe(PaintedMesh art,Vector3 p,Color color,float radius,int rings,int sides)
        {
            int offset=art.points.Count;
            for(int ring=0;ring<=rings;ring++)
                for(int side=0;side<sides;side++)
                {
                    float phi=ring*Mathf.PI/rings, theta=side*6.283185f/sides;
                    var v=P(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta));
                    float shape=1+.105f*Mathf.Sin(theta*3+phi*5)+.055f*Mathf.Cos(theta*5-phi*4+p.x*13);
                    Color tint=color*(.83f+.18f*(v.y*.5f+.5f)+.10f*Mathf.Sin(theta*3+phi*9+p.z));
                    tint.a=.92f;
                    art.Vertex(p+radius*shape*Vector3.Scale(v,P(1,.63f,1)),tint);
                    if(ring==rings)continue;
                    int a=offset+ring*sides+side,b=offset+ring*sides+(side+1)%sides;
                    art.Triangle(a,b,a+sides); art.Triangle(b,b+sides,a+sides);
                }
        }

        static void Flower(PaintedMesh art,Vector3 p,Vector3 normal,float size,Color color)
        {
            normal.Normalize();
            var u=Vector3.Cross(normal,Mathf.Abs(normal.y)>.92f?Vector3.forward:Vector3.up).normalized;
            var v=Vector3.Cross(normal,u);
            int core=art.Vertex(p,Color.Lerp(color,VillageWorld.Hex(0xF1B56A),.5f));
            for(int i=0;i<5;i++)
            {
                float a=i*1.256637f;
                var dir=Mathf.Cos(a)*u+Mathf.Sin(a)*v;
                var wing=Vector3.Cross(normal,dir);
                int l=art.Vertex(p+dir*size*.65f+wing*size*.42f+normal*size*.08f,color);
                int tip=art.Vertex(p+dir*size+normal*size*.16f,color);
                int r=art.Vertex(p+dir*size*.65f-wing*size*.42f+normal*size*.08f,color);
                art.Triangle(core,l,tip); art.Triangle(core,tip,r);
            }
        }

        static void SpringMeadows()
        {
            var meadow = Scenic("Meadow leaf and blossom",0xFFFFFF,.65f,true);
            for(int cz=0;cz<8;cz++)
                for(int cx=0;cx<8;cx++)
                {
                    var patch = new PaintedMesh();
                    for(int i=0;i<91;i++)
                    {
                        float x=(cx+Next(.03f,.97f))*27.5f,z=(cz+Next(.03f,.97f))*27.5f;
                        float path=VillageWorld.PathDistance(x,z);
                        if(path<2.75f || Mathf.Abs(z-VillageWorld.River(x))<5.2f ||
                            VillageWorld.PondDistance(x,z)<11.3f ||
                            (x>68 && x<125 && z>44 && z<86 && path<15) ||
                            (x>94 && x<112 && z>146 && z<177)) continue;
                        float y=terrain.SampleHeight(P(x,0,z));
                        var color=Color.Lerp(VillageWorld.Hex(0x657C3B),VillageWorld.Hex(0xADAC59),
                            Mathf.PerlinNoise(x*.12f,z*.13f));
                        for(int j=0;j<6;j++)
                        {
                            float r=Next(.02f,.32f), angle=Next(0,6.28f), h=Next(.16f,.53f);
                            var dir=P(Mathf.Cos(angle),0,Mathf.Sin(angle));
                            var wing=Vector3.Cross(dir,Vector3.up)*Next(.025f,.057f);
                            var pos=P(x,y+.02f,z)+dir*r;
                            int a=patch.Vertex(pos-wing,color*.67f), b=patch.Vertex(pos+wing,color*.67f);
                            int m=patch.Vertex(pos+dir*h*.36f+Vector3.up*h*.72f,color);
                            int t=patch.Vertex(pos+dir*h*.62f+Vector3.up*h,color*1.18f);
                            patch.Triangle(a,b,m);patch.Triangle(b,t,m);
                        }
                        if(i%6==0)
                            for(int j=0;j<4;j++)
                                Flower(patch,P(x+Next(-.36f,.36f),y+Next(.19f,.37f),z+Next(-.36f,.36f)),P(.2f,1,.16f),Next(.05f,.13f),
                                    i%3==0?VillageWorld.Hex(0xE8CC73):i%2==0?VillageWorld.Hex(0xDAB3D7):VillageWorld.Hex(0xF4DFC2));
                    }
                    if(patch.points.Count>0)InstallArt(environment,"Spring meadow "+cx+" "+cz,patch.Create("Meadow patch"),meadow);
                }
        }

        static void StoneLane(Transform p,float x,float z,int count,float spacing,float width)
        {
            var mesh=new PaintedMesh();
            var bed=new PaintedMesh();
            int steps=count*6;
            for(int row=0;row<=steps;row++)
            {
                float lz=z+row*spacing/6;
                for(int j=0;j<5;j++)
                {
                    float u=(j/4f-.5f)*2;
                    float lx=x+u*(width*.54f+.17f*Mathf.Sin(lz*1.4f+u*2)+.15f*Mathf.Cos(lz*4.6f));
                    var v=p.TransformPoint(P(lx,0,lz));
                    v.y=terrain.SampleHeight(v)+.019f;
                    float grain=Mathf.PerlinNoise(v.x*3.2f,v.z*3.6f);
                    bed.Vertex(v,Color.Lerp(VillageWorld.Hex(0x78674F),VillageWorld.Hex(0xA58E6D),grain));
                    if(row==steps || j==4)continue;
                    int a=row*5+j;
                    bed.Triangle(a,a+5,a+1);bed.Triangle(a+1,a+5,a+6);
                }
            }
            InstallArt(environment,"Gravel bed",bed.Create("Weathered gravel substrate"),Scenic("Gravel substrate",0xFFFFFF));
            var palette=new[]{0x8F877A,0xA39A8A,0x797E76,0xA8A18B,0xB0A28F,0x8A8B7D};
            for(int row=0;row<count*3;row++)
            {
                float lz=z+row*spacing/3f;
                for(int col=0;col<7;col++)
                {
                    float lx=x+(col/6f-.5f)*width+Next(-.14f,.14f);
                    float side=width/7*Next(.64f,1.16f);
                    float depth=spacing/3*Next(.61f,1.05f);
                    var center=p.TransformPoint(P(lx,0,lz+Next(-.12f,.12f)));
                    center.y=terrain.SampleHeight(center)+.063f;
                    var tint=VillageWorld.Hex(palette[(row*13+col*7+random.Next(6))%6]);
                    int top=mesh.Vertex(center+Vector3.up*.035f,tint*Next(.99f,1.11f));
                    int border=mesh.points.Count;
                    for(int k=0;k<7;k++)
                    {
                        float a=(k+.2f)*6.283185f/7, jitter=Next(.83f,1.09f);
                        mesh.Vertex(center+P(Mathf.Cos(a)*side*.58f*jitter,Next(-.016f,.027f),Mathf.Sin(a)*depth*.62f*jitter),tint*Next(.73f,.94f));
                    }
                    for(int k=0;k<7;k++)mesh.Triangle(top,border+(k+1)%7,border+k);
                }
            }
            var stones=InstallArt(environment,"Setts and joints",mesh.Create("Hand-set river stone paving"),Scenic("River stone pavement",0xFFFFFF));
            stones.receiveShadows=true;
        }
        static void RiverbankFinish()
        {
            var bank = new PaintedMesh();
            var woodlands = new PaintedMesh();
            var petals = new PaintedMesh();
            var reed = VillageWorld.Hex(0x89945C);
            for(int i=0;i<320;i++)
            {
                float x=Next(7,213);
                float z=VillageWorld.River(x)+Next(4.7f,7.9f)*(i%2==0?1:-1);
                if(Mathf.Abs(x-106)<5)continue;
                float y=terrain.SampleHeight(P(x,0,z));
                if(y<WaterLevel-.31f)continue;
                var pos=P(x,y-.07f,z);
                for(int j=0;j<5;j++)
                {
                    float h=Next(.36f,.92f), a=Next(0,6.28f);
                    var wing=P(Mathf.Cos(a),0,Mathf.Sin(a))*.043f;
                    var tip=P(Next(-.22f,.22f),h,Next(-.22f,.22f));
                    int b=bank.Vertex(pos-wing,reed*.63f),c=bank.Vertex(pos+wing,reed*.76f);
                    int m=bank.Vertex(pos+tip*.68f+wing*.44f,reed),d=bank.Vertex(pos+tip,reed*1.27f);
                    bank.Triangle(b,c,m);bank.Triangle(c,d,m);
                }
            }
            for(int i=0;i<280;i++)
            {
                float x=Next(-27,248),z=Next(193,258);
                if(x>84 && x<164 && z<228) continue;
                float y=z<220 && x>=0 && x<=220 ? terrain.SampleHeight(P(x,0,z)) :
                    Mathf.Lerp(VillageWorld.Height(Mathf.Clamp(x,0,220),Mathf.Clamp(z,0,220))-.12f,
                    8+Mathf.PerlinNoise(x*.014f+9,z*.018f+16)*13,
                    Mathf.SmoothStep(0,1,Vector2.Distance(new Vector2(x,z),new Vector2(Mathf.Clamp(x,0,220),Mathf.Clamp(z,0,220)))/33));
                float h=Next(1.9f,4.8f);
                var tint=Color.Lerp(VillageWorld.Hex(0x3F5B47),VillageWorld.Hex(0x7F8F5B),Next(0,1));
                for(int tier=0;tier<3;tier++)
                    BloomLobe(woodlands,P(x,y+h*.39f+tier*h*.24f,z),tint,h*(.44f-tier*.093f),3,6);
            }
            foreach(var site in new[]{VillageWorld.Sites[0],VillageWorld.Sites[3],VillageWorld.Sites[5]})
                for(int i=0;i<145;i++)
                {
                    float x=site.x+Next(-8,8),z=site.y+Next(-8,8);
                    float y=terrain.SampleHeight(P(x,0,z))+.083f;
                    Flower(petals,P(x,y,z),Vector3.up,Next(.022f,.074f),BloomColors[i%BloomColors.Length]);
                }
            InstallArt(environment,"River reed shelves",bank.Create("Batched reed beds"),Scenic("Riverbank foliage",0xFFFFFF,1,true));
            InstallArt(environment,"Distant wooded ridge",woodlands.Create("Combined woodland silhouettes"),Scenic("Distant woodland",0xFFFFFF));
            InstallArt(environment,"Settled spring petals",petals.Create("Petals along the route"),Scenic("Fallen petals",0xFFFFFF,0,true));
        }
    }
}
