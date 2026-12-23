using UnityEngine;
using UnityEditor;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        static Material tatami, tatamiMuted;
        static void FinishMaterials()
        {
            Surface(wood,"Cedar grain",0);
            Surface(dark,"Smoked cedar grain",0);
            Surface(cream,"Lime and rice plaster",1);
            Surface(roof,"Kiln-fired ceramic",1);
            Surface(indigo,"Indigo weave",2);
            Surface(red,"Vermilion lacquer",0);
            Surface(paper,"Washi grain",1);
            tatami=Mat("Golden igusa",0xC4AE70);
            tatamiMuted=Mat("Muted igusa",0xAD9D6D);
            Surface(tatami,"Igusa ribbed weave",2);
            Surface(tatamiMuted,"Igusa ribbed weave",2);
            void Surface(Material m,string name,int style)
            {
                const int n=256;
                var tex=new Texture2D(n,n,TextureFormat.RGB24,true) { name=name,wrapMode=TextureWrapMode.Repeat, anisoLevel=4 };
                for(int y=0;y<n;y++)
                    for(int x=0;x<n;x++)
                    {
                        float grain = Mathf.PerlinNoise(x*.081f,y*.081f);
                        float value = style switch {
                            0 => .78f+.14f*grain+.075f*Mathf.Sin(x*.33f+4*Mathf.PerlinNoise(x*.033f,y*.008f))+
                                .05f*Mathf.Sin(x*1.36f+Mathf.PerlinNoise(x*.028f,y*.022f)*9),
                            2 => .78f+.12f*grain+.10f*Mathf.Cos(x*Mathf.PI*.5f)+.05f*Mathf.Sin(y*Mathf.PI*.25f+x*.4f),
                            _ => .80f+.20f*grain+.085f*Mathf.PerlinNoise(x*.45f,y*.45f)
                        };
                        tex.SetPixel(x,y,Color.white*value);
                    }
                tex.Apply();
                m.SetTexture("_BaseMap",Save(tex,Generated+"/Textures/"+name+".asset"));
                EditorUtility.SetDirty(m);
            }
        }

        static void ConfigureGrade()
        {
            const string path=Generated+"/Spring grade.asset";
            var profile=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
            if (!profile)
            {
                profile=ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile,path);
                var grade=profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
                grade.contrast.Override(9);
                grade.saturation.Override(4);
                var bloom=profile.Add<UnityEngine.Rendering.Universal.Bloom>();
                bloom.intensity.Override(0);
                AssetDatabase.AddObjectToAsset(grade,profile);
                AssetDatabase.AddObjectToAsset(bloom,profile);
                EditorUtility.SetDirty(profile);
            }
            if (profile.TryGet(out UnityEngine.Rendering.Universal.Bloom existingBloom))
            {
                existingBloom.intensity.Override(0);
                EditorUtility.SetDirty(existingBloom);
            }
            var volume=Group("Spring color grading",null,Vector3.zero).gameObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal=true;
            volume.sharedProfile=profile;
        }

        static Mesh FoldedPaper(string name,System.Collections.Generic.List<Vector3> shape,
            System.Collections.Generic.List<int> indices,int tint)
        {
            var art=new PaintedMesh();
            for(int i=0;i<shape.Count;i++)
                art.Vertex(shape[i],VillageWorld.Hex(tint)*(i==0?1.17f:.85f+.18f*Mathf.Abs(Mathf.Sin(i*1.25f))));
            art.triangles.AddRange(indices);
            return art.Create(name);
        }

        static void DistrictFinish()
        {
            var pools = new System.Collections.Generic.List<Light>();
            foreach(var spot in new[]{new Vector2(102,36),new Vector2(101,55),new Vector2(111,62),
                new Vector2(101,72),new Vector2(112,83),new Vector2(109,113),new Vector2(145,83),new Vector2(106,158)})
            {
                var light=Site("Lantern warm pool",spot.x,spot.y,1.88f).gameObject.AddComponent<Light>();
                light.type=LightType.Point;
                light.color=VillageWorld.Hex(0xFFC277);
                light.range=7.7f;
                light.shadows=LightShadows.None;
                pools.Add(light);
            }
            world.eveningLights=pools.ToArray();
            var plants=new PaintedMesh();
            var moss=Scenic("Courtyard foliage",0xFFFFFF,.45f,true);
            foreach(var site in new[]{new Vector2(99,41),new Vector2(113,43),new Vector2(100,56),new Vector2(112,68),
                new Vector2(99,83),new Vector2(113,90),new Vector2(148,82),new Vector2(139,87),new Vector2(160,99),
                new Vector2(98,158),new Vector2(110,155),new Vector2(52,138),new Vector2(61,139)})
                for(int j=0;j<26;j++)
                {
                    float x=site.x+Next(-1.9f,1.9f),z=site.y+Next(-2.7f,2.7f);
                    if(VillageWorld.PathDistance(x,z)<2.9f || VillageWorld.PondDistance(x,z)<10.9f)continue;
                    float y=terrain.SampleHeight(P(x,0,z));
                    float radius=Next(.14f,.38f);
                    var color=Color.Lerp(VillageWorld.Hex(0x43694A),VillageWorld.Hex(0x8F9955),Next(0,1));
                    BloomLobe(plants,P(x,y+radius*.30f,z),color,radius,4,7);
                    for(int b=0;b<3;b++)
                        Flower(plants,P(x+Next(-radius*.5f,radius*.5f),y+radius*Next(.63f,1.01f),z+Next(-radius*.5f,radius*.5f)),
                            P(.2f,1,-.2f),Next(.051f,.114f),j%3==0?VillageWorld.Hex(0xE5C178):BloomColors[j%BloomColors.Length]);
                }
            InstallArt(environment,"Planted thresholds and garden beds",plants.Create("Layered flowering borders"),moss);
        }

        static void TeaRoomFinish(Transform p,Transform tea)
        {
            for(int i=-4;i<=4;i++)
            {
                float x=i*1.1f;
                Block(p,"Ceiling cedar joist",x,2.81f,0,.12f,.18f,8.48f,dark);
                Block(p,"Ceiling interlocking plank",x,2.92f,0,1.09f,.085f,8.5f,wood);
            }
            foreach(int sign in new[]{-1,1})
            {
                Block(p,"Wall base rail",sign*4.97f,.58f,0,.14f,.33f,8.25f,wood);
                Block(p,"Wall head rail",sign*4.97f,2.53f,0,.14f,.18f,8.25f,dark);
                for(int z=-3;z<=3;z+=2)Block(p,"Wall cedar upright",sign*4.96f,1.61f,z,.14f,2.21f,.16f,wood);
                var window=Group("Diffuse washi window",p,P(sign*4.98f,1.67f,.49f));
                window.localRotation=Quaternion.Euler(0,sign*90,0);
                ScreenPanel(window,0,0,0,2.8f,1.52f);
            }
            for(int i=-2;i<=2;i++)
            {
                if (i != 0) Block(p,"Tokonoma frame",i*2.1f,1.61f,4.13f,.15f,2.25f,.16f,dark);
                Block(p,"Sliding timber panel lower rail",i*2.1f,.67f,4.16f,1.93f,.20f,.10f,wood);
            }
            Block(p,"Tokonoma horizontal rail",0,2.64f,4.03f,10.15f,.16f,.17f,dark);
            var scroll=Group("Painted spring landscape",p,P(0,1.95f,4.147f));
            Block(scroll,"Indigo silk mounting",0,0,0,.95f,1.39f,.023f,indigo);
            Block(scroll,"Ivory ink paper",0,.02f,-.017f,.70f,1.10f,.015f,cream);
            Beam(scroll,"Bottom scroll rod",P(-.51f,-.68f,-.02f),P(.51f,-.68f,-.02f),.053f,wood,true);
            var art=new PaintedMesh();
            var hill=VillageWorld.Hex(0x536567);
            int a=art.Vertex(P(-.34f,-.38f,-.034f),hill),b=art.Vertex(P(-.13f,-.03f,-.034f),hill);
            int c=art.Vertex(P(.04f,.26f,-.034f),VillageWorld.Hex(0xCBD0BC)),d=art.Vertex(P(.18f,-.09f,-.034f),hill),e=art.Vertex(P(.35f,-.38f,-.034f),hill);
            art.Triangle(a,b,e);art.Triangle(b,c,d);art.Triangle(b,d,e);
            Flower(art,P(-.11f,.37f,-.045f),Vector3.back,.080f,VillageWorld.Hex(0xBB6E61));
            InstallArt(scroll,"Ink and blossoms",art.Create("Original ink scroll"),Scenic("Scroll ink",0xFFFFFF,0,true));

            var lantern = Group("Warm ceiling washi",p,P(-1.02f,2.31f,.55f));
            Lantern(lantern,0,-1.12f,0,false);
            var key=Group("Interior warm bounce",p,P(-.95f,1.94f,.49f)).gameObject.AddComponent<Light>();
            key.type=LightType.Point;key.range=8;key.intensity=1.55f;key.color=VillageWorld.Hex(0xFFDBA5);
            key.shadows=LightShadows.None;
            Block(p,"Tea cabinet",2.7f,.87f,3.77f,1.45f,.95f,.67f,wood);
            for(int i=0;i<3;i++)
                Block(p,"Inset cabinet drawer",2.7f,.57f+i*.29f,3.40f,1.27f,.22f,.09f,dark);
            Bonsai(p,P(2.65f,1.34f,3.68f));
            Shape(PrimitiveType.Sphere,"Glazed flower vase",p,P(-1.07f,1.02f,3.57f),P(.37f,.49f,.37f),indigo);
            var flowers=new PaintedMesh();
            for(int i=0;i<8;i++)
            {
                float a2=i*2.3999f;
                var end=P(-1.07f+Mathf.Cos(a2)*.26f,1.48f+i*.052f,3.57f+Mathf.Sin(a2)*.23f);
                Beam(p,"Ikebana branch",P(-1.07f,1.17f,3.57f),end,.015f,wood,true);
                Flower(flowers,end,P(.15f,.8f,-.3f),.145f,BloomColors[i%BloomColors.Length]);
            }
            InstallArt(p,"Ikebana flowers",flowers.Create("Flower arrangement"),Scenic("Vase blossoms",0xFFFFFF,0,true));
            Shape(PrimitiveType.Cylinder,"Teapot lid",tea,P(.28f,.216f,0),P(.26f,.025f,.25f),indigo);
            Shape(PrimitiveType.Sphere,"Teapot finial",tea,P(.28f,.264f,0),P(.078f,.067f,.078f),white);
            for(int j=0;j<2;j++)
            {
                Shape(PrimitiveType.Cylinder,"Tea glaze rim",tea,P(-.23f-j*.25f,.067f,0),P(.156f,.009f,.156f),indigo);
                Shape(PrimitiveType.Cylinder,"Sencha surface",tea,P(-.23f-j*.25f,.079f,0),P(.119f,.007f,.119f),gold);
            }
        }
    }
}
