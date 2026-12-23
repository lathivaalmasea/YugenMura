using UnityEngine;

namespace YugenMura
{
    internal static partial class VillageBuilder
    {
        static void GardenPresentation(Transform garden)
        {
            // Clear the landing pad and let the crowns frame the route from its sides.
            var grove = new (float x,float z,float scale)[]
            {
                (136.1f,75.8f,1.03f),(139.5f,73.1f,.77f),(145.8f,69.8f,.83f),
                (150.1f,72.2f,1.05f),(155.8f,75.0f,1.24f),(161.4f,74.7f,.87f),
                (167.8f,76.6f,1.12f),(173.5f,79.4f,.98f),(173.5f,91.5f,1.24f),
                (170.1f,97.2f,1.13f),(161.8f,103.1f,1.21f),(156.3f,103.9f,.76f),
                (151.0f,103.6f,1.06f),(144.6f,100.2f,1.14f),(138.4f,95.4f,1.29f),
                (135.7f,89.8f,.82f),(165.8f,104.6f,.84f),(170.7f,102.7f,.72f)
            };
            foreach (var tree in grove)
                if (VillageWorld.PondDistance(tree.x,tree.z)>14.25f)
                    SpringTree(tree.x,tree.z,tree.scale,true);

            GardenWalk(P(143.1f,0,77),P(149.1f,0,76.3f));
            GardenWalk(P(149.1f,0,76.3f),P(156.2f,0,77.1f));
            GardenWalk(P(156.2f,0,77.1f),P(162.8f,0,77.6f));
            GardenWalk(P(162.8f,0,77.6f),P(166.9f,0,79.15f));
            GardenWalk(P(166.9f,0,79.15f),P(171.5f,0,82.4f));
            GardenWalk(P(171.5f,0,82.4f),P(173,0,88.9f));

            var details=new PaintedMesh();
            var leaves=Scenic("Sakura garden understory",0xFFFFFF,.34f,true);
            foreach(var tree in grove)
            {
                var pink=BloomColors[Mathf.Abs(Mathf.RoundToInt(tree.x))%BloomColors.Length];
                for(int i=0;i<30;i++)
                {
                    float angle=Next(0,Mathf.PI*2),radius=Next(.62f,3.35f);
                    float x=tree.x+Mathf.Cos(angle)*radius, z=tree.z+Mathf.Sin(angle)*radius;
                    if(VillageWorld.PondDistance(x,z)<12.1f) continue;
                    var ground=P(x,terrain.SampleHeight(P(x,0,z))+.027f,z);
                    Flower(details,ground,P(0,1,.04f),Next(.043f,.096f),Color.Lerp(pink,BloomColors[i%BloomColors.Length],.56f));
                    if(i%5!=0 || Vector2.Distance(new Vector2(x,z),VillageWorld.Sites[3])<3.8f)continue;
                    float shrub=Next(.20f,.48f);
                    Color tint=Color.Lerp(VillageWorld.Hex(0x4F6A47),VillageWorld.Hex(0x8E9C5A),Next(0,1));
                    BloomLobe(details,ground+Vector3.up*shrub*.29f,tint,shrub,4,7);
                    for(int j=0;j<4;j++)
                        Flower(details,ground+P(Next(-shrub*.66f,shrub*.66f),shrub*Next(.61f,1),Next(-shrub*.66f,shrub*.66f)),
                            P(.14f,1,.2f),Next(.048f,.094f),pink);
                }
            }
            InstallArt(environment,"Sakura garden shrubs and petals",details.Create("Sakura garden understory"),leaves);
            GroundLantern(153.4f,75.6f);
            GroundLantern(170.2f,82.6f);
            GroundLantern(147.4f,97.5f);

            foreach(var location in new[]{new Vector2(145.5f,75.3f),new Vector2(155.5f,77.7f),new Vector2(163.8f,81.0f)})
            {
                float baseY=terrain.SampleHeight(P(location.x,0,location.y));
                var position=garden.InverseTransformPoint(P(location.x,baseY+5.4f,location.y));
                var emitter=Particles(Group("Petals drifting through the grove",garden,position),true);
                var main=emitter.main;
                main.maxParticles=44;
                var emission=emitter.emission;
                emission.rateOverTime=7;
            }

            void GardenWalk(Vector3 start,Vector3 end)
            {
                var pivot=Group("Curving garden walk",environment,start);
                var direction=end-start;
                pivot.rotation=Quaternion.LookRotation(direction);
                int rows=Mathf.Max(1,Mathf.RoundToInt(direction.magnitude));
                StoneLane(pivot,0,0,rows,direction.magnitude/rows,1.62f);
            }

        }

        static void FujiLayers()
        {
            Ridge("Distant indigo range",695,0x8299B0,38);
            Ridge("Near folded foothills",515,0x657E91,28);

            void Ridge(string name,float depth,int tint,float amplitude)
            {
                var art=new PaintedMesh();
                const int width=122;
                for(int j=0;j<5;j++)
                    for(int i=0;i<=width;i++)
                    {
                        float x=-431+i*9;
                        float valley=Mathf.Lerp(.38f,1,Mathf.SmoothStep(0,1,Mathf.Abs(x-129)/180));
                        float fold=Mathf.PerlinNoise(x*.013f+31,depth*.04f)*.60f +
                            Mathf.PerlinNoise(x*.029f+12,depth*.01f)*.40f;
                        float profile=j==0||j==4?.06f:j==2?1:.64f;
                        float y=-7+profile*(20+fold*amplitude)*valley;
                        Color baseColor=VillageWorld.Hex(tint);
                        art.Vertex(P(x,y,depth-103+j*54+12*Mathf.Sin(x*.018f)),
                            Color.Lerp(baseColor,baseColor*.73f,Mathf.PerlinNoise(x*.031f,depth*.08f)*.7f));
                        if(j==4||i==width)continue;
                        int a=j*(width+1)+i,b=a+width+1;
                        art.Triangle(a,b,a+1);
                        art.Triangle(a+1,b,b+1);
                    }
                InstallArt(environment,name,art.Create(name),Scenic(name+" material",0xFFFFFF));
            }
        }
    }
}
