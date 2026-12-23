using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        static void BuildBackdrop()
        {
            var nearby = Scenic("Valley surrounding hills", 0xFFFFFF);
            var distant = Scenic("Distant foothills", 0xFFFFFF);
            float Height(float x, float z)
            {
                float clampedX = Mathf.Clamp(x, 0, 220), clampedZ = Mathf.Clamp(z, 0, 220);
                float seam = Vector2.Distance(new Vector2(x,z), new Vector2(clampedX,clampedZ));
                float folds = 8 + Mathf.PerlinNoise(x*.014f+9,z*.018f+16) * 13;
                float ridge = Mathf.SmoothStep(0,1,Mathf.InverseLerp(230,352,z)) *
                    (8 + Mathf.PerlinNoise(x*.01f+12,z*.028f+7) * 22) *
                    Mathf.Lerp(.30f,1, Mathf.SmoothStep(0,1,Mathf.Abs(x-120)/138));
                return Mathf.Lerp(VillageWorld.Height(clampedX,clampedZ)-.06f, folds+ridge, Mathf.SmoothStep(0,1,seam/33));
            }

            Sheet("Western wooded hills", -260, 0, -160, 220, nearby);
            Sheet("Eastern wooded hills", 220, 492, -160, 220, nearby);
            Sheet("Southern spring fields", 0, 220, -160, 0, nearby);
            Sheet("Northern forest", -260, 492, 220, 286, nearby);
            Sheet("Distant foothill ridgeline", -260, 492, 286, 459, distant);

            void Sheet(string name, float x0, float x1, float z0, float z1, Material material)
            {
                int cols = Mathf.CeilToInt((x1-x0)/4), rows = Mathf.CeilToInt((z1-z0)/4);
                var vertices = new Vector3[(cols+1)*(rows+1)];
                var colors = new Color[vertices.Length];
                var tris = new List<int>(cols*rows*6);
                for (int y=0;y<=rows;y++)
                    for (int x=0;x<=cols;x++)
                    {
                        float wx = Mathf.Lerp(x0,x1,x/(float)cols);
                        float wz = Mathf.Lerp(z0,z1,y/(float)rows);
                        int a = y*(cols+1)+x, b = a+cols+1;
                        vertices[a]=P(wx,Height(wx,wz),wz);
                        float seam=Vector2.Distance(new Vector2(wx,wz),new Vector2(Mathf.Clamp(wx,0,220),Mathf.Clamp(wz,0,220)));
                        var close=Color.Lerp(VillageWorld.Hex(0x82905A),VillageWorld.Hex(0xA6A86B),Mathf.PerlinNoise(wx*.046f,wz*.045f));
                        var far=VillageWorld.Hex(wz>286?0x708999:0x718667);
                        colors[a]=Color.Lerp(close,far,Mathf.SmoothStep(0,1,seam/58));

                        if(x==cols || y==rows) continue;
                        tris.AddRange(new[]{a,b,a+1,a+1,b,b+1});
                    }
                var sheet = MeshObject(environment,name,vertices,tris.ToArray(),material);
                sheet.GetComponent<MeshFilter>().sharedMesh.colors=colors;
                sheet.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void BuildGroundDetail()
        {
            Material GroundColor(string name, int color)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
                {
                    name = name,
                    color = VillageWorld.Hex(color)
                };
                material.SetFloat("_Cull", 0);
                return Save(material, Generated + "/Materials/" + name + ".mat");
            }
            var grass = GroundColor("Spring grass fans", 0x869664);
            var violet = GroundColor("Wild violets", 0xAB92BF);
            var lily = GroundColor("Cream wildflowers", 0xF5DFC4);
            for (int site = 0; site < VillageWorld.Sites.Length; site++)
            {
                Vector2 center = VillageWorld.Sites[site];
                var blades = new List<Vector3>();
                var bladeIndices = new List<int>();
                var blossoms = new List<Vector3>();
                var blossomIndices = new List<int>();
                for (int i = 0; i < 360; i++)
                {
                    float x = center.x + Next(-15,15), z = center.y + Next(-17,17);
                    if (VillageWorld.PathDistance(x,z) < 2.9f || Mathf.Abs(z - VillageWorld.River(x)) < 6.2f ||
                        VillageWorld.PondDistance(x,z) < 13.2f || (x>71 && x<98 && z>69 && z<85)) continue;
                    if (site == 1 && (x<101 || x>111)) continue;
                    float y = terrain.SampleHeight(P(x,0,z))+.015f;
                    for (int j=0;j<5;j++)
                    {
                        float along = Next(-.26f,.26f), across = Next(-.27f,.27f), h = Next(.13f,.44f);
                        Vector3 bottom = P(x+along,y,z+across);
                        Vector3 axis = Quaternion.Euler(0,Next(0,360),0)*Vector3.right*Next(.025f,.052f);
                        int start = blades.Count;
                        blades.Add(bottom-axis); blades.Add(bottom+axis);
                        blades.Add(bottom+P(along*.34f,h,across*.3f));
                        bladeIndices.AddRange(new[]{start,start+1,start+2});
                    }
                    if(i%8!=0) continue;
                    Vector3 top=P(x,y+Next(.22f,.44f),z);
                    for(int j=0;j<5;j++)
                    {
                        float a=j*Mathf.PI*.4f;
                        Vector3 tip=top+P(Mathf.Cos(a)*.12f,.045f,Mathf.Sin(a)*.12f);
                        Vector3 cross=P(-Mathf.Sin(a)*.055f,0,Mathf.Cos(a)*.055f);
                        int start=blossoms.Count;
                        blossoms.Add(top); blossoms.Add(tip+cross); blossoms.Add(tip-cross);
                        blossomIndices.AddRange(new[]{start,start+1,start+2});
                    }
                }
                var group=Group("Meadow groundcover " + VillageWorld.Places[site], environment, Vector3.zero);
                MeshObject(group,"Grass clumps",blades.ToArray(),bladeIndices.ToArray(),grass).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                MeshObject(group,"Spring wildflowers",blossoms.ToArray(),blossomIndices.ToArray(),
                    site%2==0 ? lily : violet).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}


