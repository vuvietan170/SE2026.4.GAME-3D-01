Shader "HUS/V37/Spectral Surface"
{
    Properties
    {
        _BaseMap("Original albedo", 2D) = "white" {}
        _Tint("Tint", Color) = (.8,.88,.96,1)
        _Presence("Presence", Range(0,1)) = 1
        _Shade("Cloth lighting", Range(0,1)) = .75
        _Body("Body density", Range(0,1)) = .94
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                half _Presence, _Shade, _Body;
            CBUFFER_END
            struct Attributes { float3 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normal);
                half rim = pow(1 - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(i.world))), 2.3);
                float3 cell = floor(i.world * float3(37, 28, 37));
                float z = frac(sin(dot(cell, float3(22.61,73.93,31.59))) * 19391.49);
                half alive = smoothstep(0,1,_Presence);
                clip(alive * (lerp(_Body, .99, rim)) - z);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half side = saturate(dot(normal, normalize(half3(.28,.63,-.57))));
                half3 shaped = tex.rgb * _Tint.rgb * _Shade * lerp(.42,.88,side);
                half3 edge = _Tint.rgb * rim * lerp(.10,.24,saturate(1-_Body));
                return half4(shaped + edge, 1);
            }
            ENDHLSL
        }
    }
}
