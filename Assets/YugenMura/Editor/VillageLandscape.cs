using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        const float WaterLevel = 3.82f;
        static float BridgeHeight(float z)
        {
            float t = Mathf.Clamp01(Mathf.Abs(z - VillageWorld.River(106)) / 9.5f);
            return Mathf.Lerp(6.05f, 4.88f, t*t);
        }

        static void BuildWater()
        {
            var shader = Shader.Find("Yugen Mura/Shallow Water");
            water = Save(new Material(shader) { color = VillageWorld.Hex(0x57928E) }, Generated + "/Materials/Shallow Water.mat");
            world.water = water;
            const int samples = 110;
            var v = new Vector3[(samples+1)*2];
            var indices = new int[samples*6];
            for (int i = 0; i <= samples; i++)
            {
                float x = i * 2;
                float z = VillageWorld.River(x);
                v[2*i] = P(x, WaterLevel, z - 6.25f);
                v[2*i+1] = P(x, WaterLevel, z + 6.25f);
                if (i == samples) continue;
                int a = 2*i, b = 6*i;
                indices[b] = a; indices[b+1] = a+1; indices[b+2] = a+2;
                indices[b+3] = a+1; indices[b+4] = a+3; indices[b+5] = a+2;
            }
            var river = MeshObject(environment, "River surface", v, indices, water);
            river.layer = Water;
            river.AddComponent<MeshCollider>().sharedMesh = river.GetComponent<MeshFilter>().sharedMesh;
            river.AddComponent<VillageMotion>().surface = water;
            var pond = Shape(PrimitiveType.Cylinder, "Koi pond water", environment,
                P(VillageWorld.Pond.x, WaterLevel-.07f, VillageWorld.Pond.y), P(26.4f,.07f,19.5f), water, true);
            pond.layer = Water;
        }

        const float FujiBaseY = -29;

        static void BuildFuji()
        {
            var root = Group("Mount Fuji / summit and lava apron", environment, P(132,FujiBaseY,473));
            var mountain = Scenic("Fuji summit and basalt gullies", 0x496784);
            mountain.SetFloat("_Alpine",1);
            mountain.SetColor("_Snow",VillageWorld.Hex(0xF8F3EC));
            UnityEditor.EditorUtility.SetDirty(mountain);
            var profile = new AnimationCurve(
                new Keyframe(0,202,0,0), new Keyframe(.046f,213,0,0),
                new Keyframe(.10f,196,-300,-300), new Keyframe(.23f,148,-365,-365),
                new Keyframe(.44f,85,-240,-240), new Keyframe(.70f,34,-143,-143),
                new Keyframe(1,0,-61,-61));
            var art = new PaintedMesh();
            const int sides=224, rings=104;
            for(int row=0;row<=rings;row++)
            {
                float u=row/(float)rings;
                for(int step=0;step<sides;step++)
                {
                    float a=step*(2*Mathf.PI/sides), x=Mathf.Cos(a), z=Mathf.Sin(a);
                    float throat=Mathf.SmoothStep(0,1,u/.075f);
                    float skirt=Mathf.SmoothStep(0,1,(u-.27f)/.73f);
                    float bend=2.4f*u+.48f*Mathf.Sin(a*3);
                    float drainage=.56f*Mathf.Sin(a*8+bend)+.29f*Mathf.Cos(a*15-bend*.7f)
                        +.15f*Mathf.Sin(a*25+bend*1.7f);
                    float erosion=Mathf.PerlinNoise(12+x*(3+9*u),28+z*(3+9*u))-.5f;
                    float reach=u*(1+.10f*Mathf.Sin(a-.42f)*skirt+drainage*.10f*skirt);
                    float crater=4.7f*Mathf.Cos(a*3+.66f)*Mathf.Exp(-Mathf.Pow((u-.068f)/.044f,2))*throat;
                    float gullies=(drainage*14+erosion*11)*Mathf.Sin(Mathf.PI*u)*throat;
                    float y=profile.Evaluate(u)+crater+gullies;
                    float spur=Mathf.Pow(Mathf.Max(0,Mathf.Cos(a-.8f)),9)*skirt;
                    float snowDrift=66+11*Mathf.Sin(a*5+bend)+5*Mathf.Sin(a*17-bend)+erosion*11;
                    float snow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(snowDrift-2,snowDrift+7,y-29));
                    float rock=Mathf.Clamp01(.87f+drainage*.09f+erosion*.16f);
                    art.Vertex(P(reach*376*x+27*u*u+18*spur,y+5*spur,reach*237*z),new Color(rock,rock,rock,snow));
                    if(row==rings) continue;
                    int i=row*sides+step, j=row*sides+(step+1)%sides;
                    art.Triangle(i,j,i+sides);
                    art.Triangle(j,j+sides,i+sides);
                }
            }
            InstallArt(root,"Carved crater, upper ridges and lava apron",art.Create("Fuji summit and drainage mesh"),mountain);
            var foothillMaterial = Scenic("Fuji foothill layers",0xFFFFFF);
            InstallArt(root,"Eastern shoulder",CreateFoothillRidge(false),foothillMaterial);
            InstallArt(root,"Western forest ridge",CreateFoothillRidge(true),foothillMaterial);
        }

        static Mesh CreateFoothillRidge(bool western)
        {
            string name = western ? "Western forest ridge mesh" : "Eastern shoulder mesh";
            float x = western ? -164 : 121;
            float z = western ? -113 : -67;
            float width = western ? 200 : 216;
            float depth = western ? 63 : 48;
            float height = western ? 42 : 37;
            int tint = western ? 0x657E7A : 0x607D86;
            var art=new PaintedMesh();
            const int columns=68, rows=22;
            for(int row=0;row<=rows;row++)
                for(int col=0;col<=columns;col++)
                {
                    float u=col/(float)columns, v=row/(float)rows;
                    // Sin(pi) can round below zero at the last row or column.
                    float horizontal = Mathf.Max(0, Mathf.Sin(u * Mathf.PI));
                    float vertical = Mathf.Max(0, Mathf.Sin(v * Mathf.PI));
                    float envelope = Mathf.Pow(horizontal, .67f) * Mathf.Pow(vertical, .7f);
                    float noise=Mathf.PerlinNoise(7+u*7,13+v*2.7f);
                    float worldY=13+height*envelope*(.46f+noise*.54f+.10f*Mathf.Sin(u*19+v*5));
                    Color color=Color.Lerp(VillageWorld.Hex(tint)*.86f,VillageWorld.Hex(tint)*1.15f,noise);
                    art.Vertex(P(x+(u-.5f)*width*2,worldY-FujiBaseY,z+(v-.5f)*depth*2),color);
                    if(row==rows || col==columns)continue;
                    int i=row*(columns+1)+col, j=i+columns+1;
                    art.Triangle(i,j,i+1);art.Triangle(i+1,j,j+1);
                }
            var mesh = art.Create(name);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void RebuildFujiFoothillMeshes()
        {
            ReplaceFoothill("0002 Eastern shoulder mesh", false);
            ReplaceFoothill("0003 Western forest ridge mesh", true);
        }

        static void ReplaceFoothill(string assetName, bool western)
        {
            string path = Generated + "/Meshes/" + assetName + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!asset) throw new System.InvalidOperationException("Missing foothill mesh: " + path);
            var replacement = CreateFoothillRidge(western);
            try
            {
                replacement.name = assetName;
                EditorUtility.CopySerialized(replacement, asset);
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(replacement);
            }
        }

        static void BuildSky()
        {
            var sun = Group("Sun / moonlight key", environment, Vector3.zero).gameObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadowNormalBias = .28f;
            sun.shadowBias = .07f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .86f;
            world.sun = RenderSettings.sun = sun;
            world.sky = Save(new Material(Shader.Find("Yugen Mura/Spring Sky")), Generated + "/Materials/Valley sky.mat");
            world.sky.SetFloat("_AtmosphereThickness", .74f);
            world.sky.SetFloat("_SunSize", .035f);
            world.windows = paper;
            var celestial = Save(new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = VillageWorld.Hex(0xFAE6CE) },
                Generated + "/Materials/Moonlight.mat");
            world.moon = Shape(PrimitiveType.Sphere, "Moon", environment, P(13,180,470), P(17,17,17), celestial).transform;
            var stars = Group("Stars", environment, Vector3.zero);
            var points = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i < 105; i++)
            {
                float x = Next(-260, 490), y = Next(89, 350), z = Next(480, 650), size = Next(.23f,.93f);
                int a = points.Count;
                points.Add(P(x-size,y,z)); points.Add(P(x,y+size,z)); points.Add(P(x+size,y,z)); points.Add(P(x,y-size,z));
                tris.AddRange(new[] { a,a+1,a+2, a,a+2,a+3 });
            }
            MeshObject(stars, "Northern sky stars", points.ToArray(), tris.ToArray(), celestial);
            world.stars = stars.gameObject;
        }

        static readonly Mesh[] bankStoneShapes = new Mesh[5];
        static void Rock(Transform p,Vector3 at,float size,Material material)
        {
            int variant=Mathf.Abs(Mathf.RoundToInt((p.position.x+at.x)*17+(p.position.z+at.z)*31))%bankStoneShapes.Length;
            if (!bankStoneShapes[variant])
            {
                var art=new PaintedMesh();
                BloomLobe(art,P(variant*.28f,0,0),Color.white,1,6,11);
                for(int i=0;i<art.points.Count;i++)
                {
                    var q=art.points[i]-P(variant*.28f,0,0);
                    q.y=Mathf.Max(-.39f,q.y*.83f);
                    q.z*=1+.13f*Mathf.Sin(q.x*7+variant);
                    art.points[i]=q;
                }
                bankStoneShapes[variant]=art.Create("River-worn stone "+variant);
            }
            var holder=Group("Weathered stone",p,at);
            holder.localScale=P(size*.68f,size*.72f,size*.58f);
            holder.localEulerAngles=P(Next(-12,12),Next(0,360),Next(-16,16));
            var rock=InstallArt(holder,"Rounded sedimentary mesh",bankStoneShapes[variant],material);
            rock.shadowCastingMode=ShadowCastingMode.On;
        }

        static void Tree(float x,float z,float scale,bool blossom) => SpringTree(x,z,scale,blossom);

        static void Scatter()
        {
            for (int i = 0; i < 128; i++)
            {
                float x = Next(8,212), z = Next(13,208);
                if (VillageWorld.PathDistance(x,z) < 11 || Mathf.Abs(z-VillageWorld.River(x)) < 7 ||
                    VillageWorld.PondDistance(x,z) < 17 || (x > 71 && x < 140 && z < 104) ||
                    (x > 83 && x < 123 && z > 140 && z < 184)) continue;
                Tree(x,z,Next(.7f,1.38f),i%3 != 0);
            }
            for (int i = 0; i < 95; i++)
            {
                float x = Next(25,191), z = Next(22,182);
                if (VillageWorld.PathDistance(x,z) < 3.5f || Mathf.Abs(z-VillageWorld.River(x)) < 5.5f ||
                    VillageWorld.PondDistance(x,z) < 13 || (x>79 && x<133 && z<101)) continue;
                var p = Site("Meadow stones and greenery",x,z);
                Rock(p,P(0,.1f,0),Next(.3f,1.5f),i%3 == 0 ? stone : foliage[i%foliage.Length]);
            }
        }
    }
}





