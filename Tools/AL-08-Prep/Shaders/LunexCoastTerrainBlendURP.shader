// PROPOSED URP terrain/splat stand-in for T4M — NOT original T4M shader/scripts.
// Do not port T4MObjSC. Use imported control/splat maps from coast closure when present.
Shader "Lunex/Proposed/CoastTerrainBlendURP"
{
    Properties
    {
        _Control ("Control (RGBA)", 2D) = "red" {}
        _Splat0 ("Splat0", 2D) = "white" {}
        _Splat1 ("Splat1", 2D) = "white" {}
        _Splat2 ("Splat2", 2D) = "white" {}
        _Splat3 ("Splat3", 2D) = "white" {}
        _Splat0_ST ("Splat0 Tiling", Vector) = (1,1,0,0)
        _Splat1_ST ("Splat1 Tiling", Vector) = (1,1,0,0)
        _Splat2_ST ("Splat2 Tiling", Vector) = (1,1,0,0)
        _Splat3_ST ("Splat3 Tiling", Vector) = (1,1,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _AmbientBoost ("AmbientBoost", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Control); SAMPLER(sampler_Control);
            TEXTURE2D(_Splat0); TEXTURE2D(_Splat1); TEXTURE2D(_Splat2); TEXTURE2D(_Splat3);
            SAMPLER(sampler_Splat0);
            float4 _Splat0_ST,_Splat1_ST,_Splat2_ST,_Splat3_ST,_Color;
            float _AmbientBoost;
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float3 normalOS:NORMAL; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 nWS:TEXCOORD1; };
            V vert(A v){
                V o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.uv=v.uv; o.nWS=TransformObjectToWorldNormal(v.normalOS); return o;
            }
            half4 frag(V i):SV_Target
            {
                half4 ctrl = SAMPLE_TEXTURE2D(_Control, sampler_Control, i.uv);
                half4 s0 = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, i.uv * _Splat0_ST.xy + _Splat0_ST.zw);
                half4 s1 = SAMPLE_TEXTURE2D(_Splat1, sampler_Splat0, i.uv * _Splat1_ST.xy + _Splat1_ST.zw);
                half4 s2 = SAMPLE_TEXTURE2D(_Splat2, sampler_Splat0, i.uv * _Splat2_ST.xy + _Splat2_ST.zw);
                half4 s3 = SAMPLE_TEXTURE2D(_Splat3, sampler_Splat0, i.uv * _Splat3_ST.xy + _Splat3_ST.zw);
                half4 albedo = s0*ctrl.r + s1*ctrl.g + s2*ctrl.b + s3*ctrl.a;
                Light light = GetMainLight();
                half ndl = saturate(dot(normalize(i.nWS), light.direction));
                half3 col = albedo.rgb * _Color.rgb * (ndl * light.color + _AmbientBoost * 0.35);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
