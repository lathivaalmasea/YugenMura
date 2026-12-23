using System.Collections.Generic;
using UnityEngine;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        static void Roof(Transform p, float width, float depth, float eaves, float rise, Material tiles)
        {
            const int rows = 9, cols = 22;
            for (int side = -1; side <= 1; side += 2)
            {
                var v = new Vector3[(rows + 1) * (cols + 1)];
                var indices = new List<int>();
                for (int row = 0; row <= rows; row++)
                    for (int col = 0; col <= cols; col++)
                    {
                        float s = row / (float)rows;
                        float x = (col / (float)cols - .5f) * width;
                        float curl = Mathf.Pow(Mathf.Abs(x / (width * .5f)), 5) * (.12f + .31f * s);
                        v[row * (cols + 1) + col] = P(x, eaves + rise * Mathf.Pow(1 - s, 1.56f) + curl,
                            side * (s * depth * .5f));
                        if (row == rows || col == cols) continue;
                        int a = row * (cols + 1) + col, b = a + cols + 1;
                        indices.AddRange(side == 1 ? new[] {a,b,a+1,a+1,b,b+1} : new[] {a,a+1,b,a+1,b+1,b});
                    }
                var roofMesh=MeshObject(p,"Curved ceramic roof",v,indices.ToArray(),tiles).GetComponent<MeshFilter>().sharedMesh;
                var tileUv=new Vector2[v.Length];
                for(int i=0;i<v.Length;i++)tileUv[i]=new Vector2(v[i].x*.56f,v[i].z*.62f);
                roofMesh.uv=tileUv;
                for(int col=0;col<=cols;col+=2)
                {
                    int edge=rows*(cols+1)+col;
                    var tip=v[edge]-Vector3.up*.10f;
                    Beam(p,"Exposed rafter", tip,tip+P(0,-.15f,-side*.57f),.118f,wood);
                    Beam(p,"Round end tile",v[edge]+P(0,.07f,0),v[edge]+P(0,.07f,side*.11f),.15f,tiles,true);
                }
                for (int col = 0; col <= cols; col++)
                    for (int row = 0; row < rows; row++)
                    {
                        int a = row * (cols+1) + col;
                        Beam(p,"Ceramic rib",v[a]+P(0,.018f,0),v[a+cols+1]+P(0,.018f,0),col%4==0?.108f:.075f,
                            col%4==0 ? dark : tiles);
                    }
                for (int col = 0; col < cols; col++)
                {
                    int a = rows*(cols+1)+col;
                    Beam(p,"Eave edge",v[a],v[a+1],.25f,dark);
                }
            }
            Block(p,"Capped ridge",0,eaves+rise+.10f,0,width-.02f,.24f,.32f,tiles);
            foreach (int side in new[] {-1,1})
                Shape(PrimitiveType.Sphere,"Ridge finial",p,P(side*width*.5f,eaves+rise+.24f,0),P(.57f,.43f,.48f),dark);
        }

        static void ScreenPanel(Transform p, float x, float y, float z, float width, float height, bool collision = false)
        {
            Block(p,"Shoji translucent paper",x,y,z,width,height,.13f,paper,collision);
            for (int i = 0; i <= 5; i++)
                Block(p,"Shoji cedar mullion",x+(i/5f-.5f)*width,y,z,.046f,height+.04f,.19f,dark);
            for (int i = 0; i <= 6; i++)
                Block(p,"Shoji cedar rail",x,y+(i/6f-.5f)*height,z,width,.035f,.19f,dark);
        }

        static VillageProp Prop(Transform node, VillageProp.Kind kind)
        {
            var prop = node.gameObject.AddComponent<VillageProp>();
            prop.kind = kind;
            prop.world = world;
            return prop;
        }

        static void Lantern(Transform p, float x, float y, float z, bool granite, bool interactive = false)
        {
            var l = Group(granite ? "Stone tōrō" : "Paper and cedar lantern",p,P(x,y,z));
            if (interactive) Prop(l,VillageProp.Kind.Lantern);
            if (granite)
            {
                Block(l,"Foot",0,.11f,0,.66f,.22f,.66f,stone);
                Block(l,"Pedestal",0,.54f,0,.23f,.85f,.23f,stone);
                Block(l,"Cage ledge",0,.97f,0,.58f,.14f,.58f,stone);
                var cap = Shape(PrimitiveType.Cylinder,"Stone canopy",l,P(0,1.42f,0),P(.7f,.105f,.7f),stone);
                cap.transform.localEulerAngles = P(0,15,0);
                Shape(PrimitiveType.Sphere,"Finial",l,P(0,1.57f,0),P(.2f,.24f,.2f),stone);
            }
            else
            {
                Block(l,"Cross arm",0,1.52f,0,.43f,.12f,.43f,dark);
                Beam(l,"Silk cord",P(0,1.63f,0),P(0,1.96f,0),.025f,dark,true);
            }
            var bulb = Shape(granite ? PrimitiveType.Cube : PrimitiveType.Sphere,"Diffusing paper",l,P(0,1.19f,0),
                granite ? P(.39f,.36f,.39f) : P(.47f,.61f,.47f),interactive ? glow : paper,interactive);
            if (interactive) l.GetComponent<VillageProp>().glow = bulb.GetComponent<Renderer>();
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Block(l,"Cage post",a*.22f,1.19f,b*.22f,.05f,.39f,.05f,granite?stone:wood);
        }

        static void GroundLantern(float x, float z, bool interactive = false) =>
            Lantern(Site("Pathside lantern",x,z),0,0,0,true,interactive);

        static void Bench(Transform p, float x, float y, float z)
        {
            for (int side = -1; side <= 1; side += 2) Block(p,"Bench foot",x+side*.78f,y+.22f,z,.24f,.44f,.57f,dark);
            Block(p,"Cedar bench",x,y+.48f,z,2.15f,.14f,.65f,wood,true);
            Block(p,"Bench back",x,y+.84f,z+.31f,2.15f,.17f,.12f,dark);
        }

        static void Fence(Transform p, Vector3 a, Vector3 b, int count, Material material)
        {
            for (int i = 0; i <= count; i++)
            {
                Vector3 point = Vector3.Lerp(a,b,i/(float)count);
                Block(p,"Fence post",point.x,point.y+.56f,point.z,.12f,1.2f,.12f,material,true);
            }
            Beam(p,"Top railing",a+Vector3.up*.99f,b+Vector3.up*.99f,.105f,material);
            Beam(p,"Lower railing",a+Vector3.up*.46f,b+Vector3.up*.46f,.077f,material);
        }

        static void Paving(Transform p,float x,float z,int count,float spacing,float width) =>
            StoneLane(p,x,z,count,spacing,width);

        static void BuildEntrance()
        {
            var p = Site("Area 01 / Entrance Gate",106,39);
            foreach (int side in new[] {-1,1})
            {
                Block(p,"Gate granite footing",side*4,.24f,0,.98f,.55f,.98f,stone,true);
                Block(p,"Gate cedar pillar",side*4,2.5f,0,.66f,4.8f,.66f,dark,true);
                Beam(p,"Diagonal brace",P(side*4,3.05f,0),P(side*3,4.12f,0),.24f,wood);
                Lantern(p,side*3.15f,1.63f,0,false);
            }
            Block(p,"Gate shoulder lintel",0,4.32f,0,9.2f,.33f,.54f,wood);
            Roof(p,10.5f,3.8f,4.66f,.96f,roof);
            Block(p,"Name plaque",0,3.84f,-.48f,3.58f,.76f,.17f,indigo);
            Text(p,"YŪGEN MURA",P(0,3.79f,-.615f),.105f);
            Paving(p,0,-11,17,1.45f,3.5f);
            GroundLantern(103,32,true); GroundLantern(109,33);
            Tree(97,37,1.24f,true); Tree(115,43,1.36f,true); Tree(97,49,1.07f,true);
        }

        static void Text(Transform p, string value, Vector3 point, float scale)
        {
            var node = Group(value,p,point);
            var text = node.gameObject.AddComponent<TextMesh>();
            text.text = value;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            var serifFont=UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(Root+"/Art/Title.ttf");
            if(serifFont)
            {
                text.font=serifFont;
                node.GetComponent<MeshRenderer>().sharedMaterial=serifFont.material;
            }
            text.fontSize = 48;
            text.color = VillageWorld.Hex(0xF5DEB4);
            text.characterSize = scale;
        }

        static void House(Transform p, float w, float d, bool enterable, int variant)
        {
            const float floor = .34f;
            float h = variant == 2 ? 3.55f : 2.93f;
            var deck = Block(p,"Raised foundation",0,.08f,0,w,.52f,d,wood,true);
            deck.layer = Walkable;
            var terrace = Block(p,"Veranda",0,.16f,-d*.5f-.5f,w+.6f,.36f,1.1f,wood,true);
            terrace.layer = Walkable;
            Block(p,"Granite step",0,.09f,-d*.5f-1.23f,3,.18f,.58f,stone,true).layer = Walkable;
            Block(p,"Rear plaster wall",0,1.64f,d*.5f-.12f,w,2.65f,.24f,cream,true);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(p,"Flank plaster wall",side*(w*.5f-.12f),1.64f,0,.24f,2.65f,d,cream,true);
                Block(p,"Front plaster bay",side*(w*.25f+.49f),1.65f,-d*.5f+.07f,w*.5f-.98f,2.67f,.23f,cream,true);
                ScreenPanel(p,side*w*.30f,1.74f,-d*.5f-.07f,w*.25f,1.37f);
                foreach(int corner in new[] {-1,1})
                    Block(p,"Cedar corner post",side*w*.49f,1.62f,corner*d*.49f,.24f,3.36f,.26f,dark);
                for (int i=0;i<5;i++)
                    Block(p,"Cedar skirt",side*w*.501f,.45f+i*.15f,0,.06f,.075f,d-.2f,wood);
            }
            for (int i=0;i<6;i++)
                Block(p,"Veranda plank seam",(i-2.5f)*w/6,.348f,-d*.5f-.5f,.035f,.018f,1.02f,dark);
            Block(p,"Front cedar lintel",0,2.79f,-d*.5f-.13f,w+.2f,.23f,.24f,dark);
            Block(p,"Roof support",0,2.98f,0,w,Mathf.Max(.26f,h-2.7f),d,wood);
            float rise = variant==2 ? 1.84f : 1.42f;
            Roof(p,w+1.45f,d+1.65f,h+.19f,rise,variant==1?indigo:roof);
            foreach (int side in new[]{-1,1})
            {
                float x = side * w * .49f;
                var points = new List<Vector3> { P(x,h+.06f,0) };
                var triangles = new List<int>();
                for (int j=0;j<=12;j++)
                {
                    float z = (j/12f-.5f)*d;
                    float y = h+.16f+rise*Mathf.Pow(1-Mathf.Abs(z)/((d+1.65f)*.5f),1.56f);
                    points.Add(P(x,y,z));
                    if(j>0) triangles.AddRange(side>0 ? new[]{0,j,j+1} : new[]{0,j+1,j});
                }
                MeshObject(p,"Cedar gable infill",points.ToArray(),triangles.ToArray(),wood);
            }
            var door = Group("Sliding shoji",p,P(0,floor,-d*.5f-.22f));
            ScreenPanel(door,0,1.15f,0,2.04f,2.35f,true);
            if (enterable)
            {
                var prop = Prop(door,VillageProp.Kind.Shoji);
                prop.travel = P(2.06f,0,0);
            }
            else
            {
                for(int i=0;i<3;i++)
                    Block(p,"Dyed noren",(.53f*i)-.53f,2.37f,-d*.5f-.66f,.49f,.69f,.064f,variant==1?indigo:red);
            }
            Lantern(p,-w*.36f,1.04f,-d*.5f-.49f,false);
            Lantern(p,w*.36f,1.04f,-d*.5f-.49f,false);
        }

        static void BuildStreet()
        {
            var p = Site("Area 02 / Village Street",106,62);
            Paving(p,0,-11,21,1.55f,4.35f);
            for (int k=0;k<6;k++)
            {
                int side = k%2==0 ? -1:1;
                float z = 51 + k/2*13 + (side==1?5:0);
                var home = Site("Machiya " + (k+1),106+side*(8.4f+k%3),z,.03f);
                home.SetParent(p,true);
                home.localEulerAngles = P(0,side*90,0);
                House(home,7.5f+k%3,6.1f+(k%2)*1.35f,false,k%3);
                Bench(home,2.65f,-.05f,-4.65f);
                for (int j=0;j<3;j++)
                    Pot(home,P(-2.6f+j*.45f,.17f,-4.55f),.38f+j*.04f);
                if(k==1) Text(home,"KEDAI TEH",P(0,2.91f,-4.02f),.099f);
            }
            Tree(116,80,1.13f,true);
            Tree(96,47,1.1f,true);
            GroundLantern(103,59); GroundLantern(109,69);
        }

        static void Pot(Transform p, Vector3 at, float size)
        {
            Shape(PrimitiveType.Cylinder,"Ceramic planter",p,at,P(size,size*.58f,size),indigo);
            Shape(PrimitiveType.Sphere,"Potted foliage",p,at+Vector3.up*size*.71f,P(size*.96f,size*.91f,size*.94f),green);
        }

        static void BuildHouseArea()
        {
            var p = Site("Area 03 / Traditional House",77,78,.13f);
            p.localEulerAngles = P(0,-90,0);
            const float d = 8.8f;
            House(p,10.4f,d,true,0);
            for(int x=-2;x<=2;x++)
                for(int z=-2;z<=2;z++)
                {
                    Block(p,"Tatami mat",x*1.44f,.368f,z*1.47f,1.40f,.066f,1.42f,(x+z)%2==0?tatami:tatamiMuted).layer = Walkable;
                    Block(p,"Tatami seam",x*1.44f-.68f,.405f,z*1.47f,.028f,.014f,1.42f,green);
                }
            Block(p,"Tea table",0,.85f,.64f,2.28f,.17f,1.48f,wood,true);
            foreach(int side in new[]{-1,1})
            {
                Block(p,"Tea table leg",side*.93f,.59f,.64f,.15f,.45f,1.1f,dark);
                Shape(PrimitiveType.Sphere,"Zabuton",p,P(side*1.63f,.46f,.64f),P(.9f,.2f,.83f),side<0?indigo:red);
            }
            var tea = Group("Tea Set",p,P(0,1.055f,.66f));
            Prop(tea,VillageProp.Kind.Tea);
            Block(tea,"Tea tray",0,-.09f,0,1.32f,.08f,.78f,dark,true);
            Shape(PrimitiveType.Sphere,"Porcelain teapot",tea,P(.29f,.08f,0),P(.39f,.3f,.37f),white,true);
            Beam(tea,"Teapot spout",P(.4f,.07f,0),P(.65f,.2f,.04f),.09f,white,true);
            for(int i=0;i<2;i++)
                Shape(PrimitiveType.Cylinder,"Sencha cup",tea,P(-.23f-i*.25f,.005f,0),P(.15f,.061f,.15f),white,true);
            Block(p,"Tokonoma shelf",0,.63f,3.55f,3.1f,.5f,.77f,dark,true);
            TeaRoomFinish(p,tea);
            var fan = Group("Folding silk fan",p,P(-.88f,.99f,.49f));
            fan.localEulerAngles = P(22,142,0);
            var fanRim = new List<Vector3> { Vector3.zero };
            var fanTriangles = new List<int>();
            for (int i = 0; i <= 12; i++)
            {
                float angle = (-67 + i * 11.18f) * Mathf.Deg2Rad;
                Vector3 tip = P(Mathf.Sin(angle)*.51f,.012f,Mathf.Cos(angle)*.51f);
                fanRim.Add(tip);
                Beam(fan,"Fan bamboo rib",P(0,.015f,0),tip+P(0,.014f,0),.012f,wood);
                if (i>0) fanTriangles.AddRange(new[]{0,i,i+1});
            }
            InstallArt(fan,"Painted fan paper",FoldedPaper("Silk folding fan",fanRim,fanTriangles,0xB66C79),Scenic("Fan silk paper",0xFFFFFF,0,true));
            Beam(p,"Wind chime cord",P(3.1f,2.84f,-5.2f),P(3.1f,2.43f,-5.2f),.013f,wood,true);
            Shape(PrimitiveType.Sphere,"Wind chime bell",p,P(3.1f,2.4f,-5.2f),P(.20f,.15f,.20f),gold);
            Block(p,"Wind chime ribbon",3.1f,2.18f,-5.2f,.11f,.32f,.024f,red);
            Pot(p,P(1.07f,1.04f,3.48f),.45f);
            Pot(p,P(-2.9f,.47f,2.96f),.59f);
            Bonsai(p,P(2.6f,.27f,-5.15f));
            Lantern(p,-2.57f,.34f,2.8f,true,true);
            Tree(82,86,.94f,true); Tree(72,71,1.23f,true);
        }

        static void Bonsai(Transform p, Vector3 at)
        {
            var b = Group("Bonsai",p,at);
            Shape(PrimitiveType.Cylinder,"Shallow bonsai pot",b,P(0,.12f,0),P(.85f,.12f,.65f),indigo);
            Beam(b,"Bonsai trunk",P(0,.18f,0),P(.16f,.95f,.08f),.13f,wood,true);
            Beam(b,"Bonsai branch",P(.07f,.51f,.02f),P(-.45f,.77f,.05f),.085f,dark,true);
            for(int i=0;i<5;i++)
            {
                float x = -.48f+i*.21f;
                Shape(PrimitiveType.Sphere,"Clipped pine pads",b,P(x,.78f+i*.084f,.07f),P(.48f,.21f,.36f),foliage[i%4]);
            }
        }

        static void BuildGarden()
        {
            var p = Site("Area 04 / Sakura Garden",143,79);
            Bench(p,-2.3f,.04f,2f);
            var parasol = Site("Wagasa parasol",138.6f,81.8f);
            parasol.SetParent(p,true);
            Beam(parasol,"Wagasa shaft",P(0,-.1f,0),P(0,2.8f,0),.075f,wood,true);
            var cloth = new List<Vector3> { P(0,2.78f,0) };
            var clothTriangles = new List<int>();
            for (int i=0;i<=24;i++)
            {
                float angle=i*Mathf.PI/12;
                Vector3 edge=P(Mathf.Cos(angle)*1.48f,2.13f,Mathf.Sin(angle)*1.48f);
                cloth.Add(edge);
                Beam(parasol,"Wagasa bamboo rib",P(0,2.74f,0),edge-P(0,.045f,0),.034f,dark,true);
                if(i>0) clothTriangles.AddRange(new[]{0,i+1,i});
            }
            InstallArt(parasol,"Vermilion waxed paper",FoldedPaper("Wagasa ribbed canopy",cloth,clothTriangles,0xB35553),Scenic("Wagasa waxed paper",0xFFFFFF,0,true));
            Paving(p,0,-4,11,.95f,1.8f);
            GardenPresentation(p);
            Tree(138,85,1.28f,true); Tree(146,94,1.14f,true); Tree(162,101,1.29f,true);
            Tree(170,87,.96f,true); Tree(145,74,1.12f,true); Tree(151,76,.92f,true);
            GroundLantern(141,82,true);
            Particles(Group("Falling petals",p,P(0,7,4)),true);
            Particles(Group("Pond edge blossoms",p,P(15,7,17)),true);
            for(int i=0;i<22;i++)
            {
                float angle = i * Mathf.PI*2/22;
                float x=VillageWorld.Pond.x+Mathf.Cos(angle)*13.1f;
                float z=VillageWorld.Pond.y+Mathf.Sin(angle)*9.15f;
                var at=Site("Pond edge stones",x,z);
                at.SetParent(p,true);
                Rock(at,P(0,.02f,0),Next(.65f,1.38f),stone);
            }
            for(int i=0;i<6;i++)
            {
                var koi=Group("Swimming koi",environment,Vector3.zero);
                var motion=koi.gameObject.AddComponent<VillageMotion>();
                motion.koi=true; motion.center=P(157,WaterLevel-.24f,90); motion.phase=i*1.12f;
                motion.speed=.27f+i*.018f; motion.radius=2.9f+i*1.13f;
                Shape(PrimitiveType.Sphere,"Koi porcelain body",koi,Vector3.zero,P(.31f,.17f,.88f),white);
                Shape(PrimitiveType.Sphere,"Koi scarlet saddle",koi,P(0,.046f,.07f),P(.26f,.113f,.38f),i%2==0?red:gold);
                Shape(PrimitiveType.Sphere,"Koi fan tail",koi,P(0,0,-.49f),P(.31f,.052f,.35f),red);
            }
        }

        static void Torii(Transform p)
        {
            foreach(int side in new[]{-1,1})
            {
                var pillar=Shape(PrimitiveType.Cylinder,"Vermilion torii pillar",p,P(side*2.56f,2.23f,0),P(.47f,2.23f,.47f),red,true);
                pillar.transform.localEulerAngles=P(0,0,side*4.5f);
                Shape(PrimitiveType.Cylinder,"Pillar stone foot",p,P(side*2.72f,.25f,0),P(.63f,.3f,.63f),stone);
            }
            Block(p,"Torii crossbeam",0,3.49f,0,6.65f,.3f,.43f,red);
            Block(p,"Torii lintel",0,4.48f,0,7.08f,.32f,.56f,red);
            for(int i=-3;i<3;i++)
                Beam(p,"Curved kasagi",P(i*1.3f,4.71f+i*i*.027f,0),P((i+1)*1.3f,4.71f+(i+1)*(i+1)*.027f,0),.34f,dark);
            Block(p,"Torii plaque",0,3.98f,-.26f,.78f,.85f,.15f,gold);
        }

        static void BuildShrine()
        {
            var p=Site("Area 05 / Shrine Courtyard",103,151);
            Torii(p);
            Paving(p,0,-8,23,1.23f,3.84f);
            GroundLantern(98,154); GroundLantern(108,154);
            var hall=Site("Shrine prayer hall",103,166);
            hall.SetParent(p,true);
            House(hall,11.7f,8.4f,false,2);
            for(int i=0;i<5;i++)
                Block(hall,"Shrine step",0,.065f*(i+1),-6.30f+i*.25f,5.7f,.13f*(i+1),.33f,stone,true).layer=Walkable;
            Block(hall,"Offering box",0,.43f,-5.18f,1.45f,.83f,.62f,red,true);
            var pivot=Group("Shrine bell / pull rope",hall,P(0,3.14f,-5.2f));
            Prop(pivot,VillageProp.Kind.Bell);
            Shape(PrimitiveType.Sphere,"Cast bronze bell",pivot,P(0,-.22f,0),P(.57f,.6f,.57f),gold);
            Shape(PrimitiveType.Cylinder,"Bronze bell lip",pivot,P(0,-.48f,0),P(.66f,.075f,.66f),wood);
            var rope=Shape(PrimitiveType.Cylinder,"Braided rope",pivot,P(0,-1.1f,0),P(.125f,.73f,.125f),cream,true);
            rope.GetComponent<Collider>().isTrigger=false;
            var ema=Group("Ema prayer plaques",hall,P(-4.6f,0,-5.9f));
            Block(ema,"Ema rack",0,1.17f,0,2.08f,.095f,.09f,wood);
            for(int i=0;i<7;i++) Block(ema,"Ema cedar tablet",-.83f+i*.27f,1.0f,0,.20f,.25f,.064f,i%2==0?gold:cream);
            Tree(91,155,1.24f,true); Tree(115,151,1.14f,true);
        }

        static void BuildViewpoint()
        {
            var p=Site("Area 06 / Fuji Viewpoint",56,132);
            var bench=Site("Viewpoint side bench",51,134);
            bench.SetParent(p,true);
            Bench(bench,0,-.08f,0);
            for(int i=0;i<7;i++)
            {
                float x=49+i*2.2f,z=138;
                var post=Site("Viewpoint fence section",x,z);
                post.SetParent(p,true);
                Fence(post,P(0,0,0),P(2.2f,terrain.SampleHeight(P(x+2.2f,0,z))-post.position.y,0),1,wood);
            }
            Tree(48,137,1.06f,true); Tree(65,140,.81f,true);
            GroundLantern(52,130);
        }

        static void BuildBridge()
        {
            var p=Group("Area 07 / Red Bridge",environment,P(106,0,VillageWorld.River(106)));
            const int n=36;
            var vertices=new Vector3[(n+1)*2];
            var tris=new List<int>();
            for(int i=0;i<=n;i++)
            {
                float z=-9.5f+i*19f/n,y=BridgeHeight(p.position.z+z);
                vertices[i*2]=P(-2.1f,y,z);
                vertices[i*2+1]=P(2.1f,y,z);
                if(i==n) continue;
                int a=i*2;
                tris.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});
                float nextZ=z+19f/n, nextY=BridgeHeight(p.position.z+nextZ);
                var board=Block(p,"Bridge deck plank",0,(y+nextY)*.5f-.063f,(z+nextZ)*.5f,4.24f,.16f,.52f,i%5==0?dark:wood);
                board.transform.localEulerAngles=P(-Mathf.Atan2(nextY-y,nextZ-z)*Mathf.Rad2Deg,0,0);
                foreach(int side in new[]{-1,1})
                {
                    Beam(p,"Arched vermilion rail",P(side*2.08f,y+1.01f,z),P(side*2.08f,nextY+1.01f,nextZ),.16f,red);
                    Beam(p,"Arched lower rail",P(side*2.08f,y+.27f,z),P(side*2.08f,nextY+.27f,nextZ),.13f,red);
                    if(i%3==0)
                    {
                        Block(p,"Rail post",side*2.08f,y+.56f,z,.18f,1.16f,.18f,red,true);
                        Shape(PrimitiveType.Sphere,"Brass rail cap",p,P(side*2.08f,y+1.18f,z),P(.21f,.18f,.21f),gold);
                    }
                }
            }
            var deck=MeshObject(p,"Continuous bridge walkable deck",vertices,tris.ToArray(),wood);
            deck.GetComponent<MeshRenderer>().enabled=false;
            deck.layer=Bridge;
            deck.AddComponent<MeshCollider>().sharedMesh=deck.GetComponent<MeshFilter>().sharedMesh;
            foreach(int s in new[]{-1,1})
            {
                float z=s*9.45f;
                float ground=terrain.SampleHeight(P(106,0,p.position.z+z));
                Block(p,"Bridge approach stone",0,(BridgeHeight(z+p.position.z)+ground)*.5f-.16f,z,4.25f,.4f,1.23f,stone,true).layer=Walkable;
            }
            GroundLantern(103,104,true); GroundLantern(109,128);
            Tree(99,106,.95f,true); Tree(114,126,1.03f,true);
        }
    }
}




