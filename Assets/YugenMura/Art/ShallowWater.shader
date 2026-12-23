Shader "Yugen Mura/Shallow Water"
{
    Properties
    {
        _BaseColor("Water color", Color) = (.35,.58,.56,1)
        _ReflectionTint("Sky reflection", Color)=(.53,.72,.79,1)
        _Flow("Flow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_ReflectionTint;
            float _Flow;
            CBUFFER_END
            struct Input { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vert(Input input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float t=_Flow;
                float v1=p.x*.81+p.y*2.3-t*1.9;
                float v2=p.x*1.7-p.y*3.2+t*2.13;
                float v3=p.x*.32+p.y*.71-t*.84;
                float3 normal=normalize(float3(.075*cos(v1)+.052*cos(v2),1,.12*cos(v1)-.067*cos(v2)+.06*cos(v3)));
                float3 view=normalize(_WorldSpaceCameraPos-i.positionWS);
                float fresnel=pow(1-saturate(dot(normal,view)),3.1);
                float broken=sin(v2+sin(v3)*2.4)*.5+.5;
                float crest=pow(saturate(sin(v1+1.2*sin(v3))),16)*broken;
                float glint=pow(saturate(dot(reflect(-view,normal),normalize(float3(.3,.73,.48)))),43);
                half3 water=_BaseColor.rgb*(.83+.19*broken);
                half3 sky=_ReflectionTint.rgb*(.62+.25*sin(v3)+.13*broken);
                half3 rgb=lerp(water,sky,.07+.80*fresnel)+_ReflectionTint.rgb*(.18*crest+.43*glint);
                return half4(MixFog(rgb,i.fog),lerp(.57,.94,fresnel));
            }
            ENDHLSL
        }
    }
}

