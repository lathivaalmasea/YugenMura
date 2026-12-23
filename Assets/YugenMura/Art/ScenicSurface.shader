Shader "Yugen Mura/Scenic Surface"
{
 Properties {
 _BaseColor("Tint", Color)=(1,1,1,1)
 _Snow("Snow", Color)=(.92,.95,1,1)
 _Alpine("Snow line", Range(0,1))=0
 _Wind("Wind", Range(0,1))=0
 [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull",Float)=2
 }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
 Cull [_Cull]
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor,_Snow; half _Alpine,_Wind,_Cull;
 CBUFFER_END
 struct A { float4 p:POSITION; float3 n:NORMAL; float4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 col:COLOR; half fog:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
 V vert(A a) {
 UNITY_SETUP_INSTANCE_ID(a); V o; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.w=TransformObjectToWorld(a.p.xyz);
 o.w.xz += _Wind*a.col.a*.11*float2(sin(o.w.x*.28+_Time.y*1.9+o.w.y*.45),cos(o.w.z*.31+_Time.y*1.4));
 o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(a.n);o.col=a.col;o.fog=ComputeFogFactor(o.p.z);return o;
 }
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.54);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 frag(V i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target {
 half3 n=normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
 half direct=saturate(dot(n,sun.direction));
 half3 base=_BaseColor.rgb*i.col.rgb;
 if(_Alpine>.5){
  float n1=noise(i.w.xz*.065), n2=noise(i.w.xz*.21);
  float frost=smoothstep(.17,.88,i.col.a+(n2-.5)*.16);
  base=lerp(_BaseColor.rgb*i.col.rgb*(.64+.47*n1+.16*n2),_Snow.rgb*(.72+.29*n1+.10*n2),frost);
 }
 half3 light=max(half3(.12,.15,.19),SampleSH(n)*.72)+sun.color*(.17+.55*direct*sun.shadowAttenuation);
 half3 c=base*light;
 if(_Alpine>.5) c=lerp(c,unity_FogColor.rgb,(1-smoothstep(12,62,i.w.y))*.62);
 return half4(MixFog(c,i.fog),1);
 }
 ENDHLSL
 }
 }
}
