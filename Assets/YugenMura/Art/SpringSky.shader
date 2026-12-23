Shader "Yugen Mura/Spring Sky"
{
 Properties { _SkyTint("Zenith",Color)=(.2,.42,.65,1) _GroundColor("Horizon",Color)=(.8,.83,.82,1) _Exposure("Exposure",Float)=1 _Night("Night",Float)=0 }
 SubShader
 {
  Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
  Cull Off ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   float4 _SkyTint,_GroundColor; float _Exposure,_Night;
   struct V { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
   V vert(float4 p:POSITION) { V o; o.position=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o; }
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.54);}
   float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
   half4 frag(V i):SV_Target
   {
    float3 d=normalize(i.ray);
    float h=max(0,d.y);
    float3 sky=lerp(_GroundColor.rgb,_SkyTint.rgb,pow(saturate(h*1.55),.54));
    float2 p=d.xz/max(.085,h)*float2(2.1,3.7);
    float n=.55*noise(p)+.29*noise(p*2.3)+.11*noise(p*5)+.05*noise(p*11);
    float wisps=smoothstep(.50,.80,n)*smoothstep(.035,.20,h)*(1-smoothstep(.52,.93,h));
    float sun=saturate(dot(d,_MainLightPosition.xyz));
    float3 cloud=lerp(lerp(_GroundColor.rgb,half3(1,.94,.89),.78),_SkyTint.rgb,.62*_Night);
    sky=lerp(sky,cloud,wisps*lerp(.67,.34,_Night));
    sky+=_MainLightColor.rgb*(pow(sun,31)*.21+smoothstep(.99965,.99994,sun)*1.1)*(1-_Night);
    return half4(sky*_Exposure,1);
   }
   ENDHLSL
  }
 }
}
