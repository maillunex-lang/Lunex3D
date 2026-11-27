// PROPOSED URP water — NOT original LD_water. NOT compiled in this cycle.
// Source params copied from cs_haitan_water.mat / RenderSettings for visual matching.
// Missing _MainTex/_Normal originals: use labeled adaptations (water_N.tga etc.), never claim original GUID.
Shader "Lunex/Proposed/CoastWaterURP"
{
    Properties
    {
        [Header(Maps)]
        _MainTex ("Main (adaptation if original absent)", 2D) = "white" {}
        _Normal ("Normal (adaptation if original absent)", 2D) = "bump" {}
        _ReflectionTex ("Reflection", 2D) = "black" {}
        _liuguang ("Flow A", 2D) = "white" {}
        _liuguang01 ("Flow B", 2D) = "white" {}
        _wenli ("Detail", 2D) = "white" {}

        [Header(Original Colors)]
        _Color ("Color", Color) = (1,1,1,1)
        _MainColor ("MainColor", Color) = (0.008326122, 0.00938431, 0.16176468, 1)
        _FogColor ("WaterFogColor", Color) = (0.10845588, 0.39642477, 0.86764705, 1)
        _liuguang_color ("FlowColor", Color) = (0.13813798, 0.22282171, 0.25735295, 1)
        _wenli_color ("DetailColor", Color) = (0.13246109, 0.2005056, 0.25735295, 1)

        [Header(Original Transparency / Reflect)]
        _Alpha ("Alpha", Range(0,1)) = 1
        _MainAlpha ("MainAlpha", Range(0,1)) = 0.528
        _ReflectionAlpha ("ReflectionAlpha", Range(0,1)) = 0.676
        _ReflectionBias ("ReflectionBias", Float) = 1.33
        _Shininess ("Shininess", Float) = 23
        _FogShininess ("FogShininess", Float) = 3.51
        _FogStrength ("FogStrength", Float) = 1
        _InvFadeParemeter ("InvFade", Float) = 7.63
        _DarkenDegree ("DarkenDegree", Float) = 1
        _Cutoff ("Cutoff", Range(0,1)) = 0.5

        [Header(Original Motion / Tiling)]
        _DirectionUv ("DirectionUv", Vector) = (2,2,0,-2)
        _TexAtlasTiling ("TexAtlasTiling", Vector) = (20,100,15,14)
        _u ("u", Float) = -0.07
        _u_copy ("u_copy", Float) = -0.04
        _v ("v", Float) = 0
        _v_copy ("v_copy", Float) = 0
        _SunPos ("SunPos", Vector) = (0,72.3,205.3,-12.37)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Normal); SAMPLER(sampler_Normal);
            TEXTURE2D(_liuguang); SAMPLER(sampler_liuguang);
            TEXTURE2D(_wenli); SAMPLER(sampler_wenli);
            float4 _Color, _MainColor, _FogColor, _liuguang_color, _wenli_color;
            float _MainAlpha, _ReflectionAlpha, _Shininess, _FogStrength;
            float4 _DirectionUv, _TexAtlasTiling;
            float _u, _v, _u_copy, _v_copy;
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; float3 normalOS:NORMAL; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 posWS:TEXCOORD1; float3 nWS:TEXCOORD2; };
            V vert(A v){
                V o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.posWS = TransformObjectToWorld(v.positionOS.xyz);
                o.nWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uvMain = i.uv * _TexAtlasTiling.xy * 0.01 + float2(_u,_v) * _Time.y;
                float2 uvFlow = i.uv * _DirectionUv.xy + float2(_u_copy,_v_copy) * _Time.y;
                half4 baseTex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uvMain);
                half4 flow = SAMPLE_TEXTURE2D(_liuguang, sampler_liuguang, uvFlow) * _liuguang_color;
                half4 detail = SAMPLE_TEXTURE2D(_wenli, sampler_wenli, i.uv * _TexAtlasTiling.zw * 0.1) * _wenli_color;
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_Normal, sampler_Normal, uvMain));
                Light light = GetMainLight();
                half ndl = saturate(dot(normalize(i.nWS + n), light.direction));
                half3 col = lerp(_MainColor.rgb, baseTex.rgb * _Color.rgb, 0.65);
                col = lerp(col, flow.rgb, 0.25);
                col = lerp(col, detail.rgb, 0.15);
                col += light.color * ndl * (_Shininess / 100.0);
                col = lerp(col, _FogColor.rgb, _FogStrength * 0.25);
                half alpha = saturate(_MainAlpha * (0.85 + _ReflectionAlpha * 0.15));
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
