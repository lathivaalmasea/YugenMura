Shader "Yugen Mura/Glowing Washi"
{
 Properties {
 _BaseMap("Paper fibers",2D)="white"{}
 _BaseColor("Paper color",Color)=(.93,.81,.63,1)
 [HDR]_EmissionColor("Warm lantern glow",Color)=(0,0,0,1)
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST;
 half4 _BaseColor,_EmissionColor;
 CBUFFER_END
 struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;half3 n:TEXCOORD0;float2 uv:TEXCOORD1;half fog:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A a) {
 UNITY_SETUP_INSTANCE_ID(a); V o; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
 o.p=TransformObjectToHClip(a.p.xyz);o.n=TransformObjectToWorldNormal(a.n);o.uv=TRANSFORM_TEX(a.uv,_BaseMap);
 o.fog=ComputeFogFactor(o.p.z);return o;
 }
 half4 frag(V i):SV_Target {
 half3 fibers=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
 half3 n=normalize(i.n);
 Light sun=GetMainLight();
 half3 color=fibers*(_BaseColor.rgb*(max(half3(.14,.14,.16),SampleSH(n))+.30*sun.color*saturate(dot(n,sun.direction)))+
 _EmissionColor.rgb);
 return half4(MixFog(color,i.fog),1);
 }
 ENDHLSL
 }
 }
}
