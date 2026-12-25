Shader "HUS Escape/T3 Invisibility Cloth"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.55, 0.68, 0.89, 0.36)
        _Cloth ("Cloth effect", Float) = 0
        _Amount ("Invisibility", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Cloaked surface"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cloth;
                half _Amount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 n = normalize(input.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half rim = pow(1 - saturate(abs(dot(n,v))), 2.3);
                if (_Cloth > .5)
                {
                    half hem = smoothstep(.95, .999, input.uv.y);
                    half threads = .96 + .04 * cos(input.uv.x * 70 + input.uv.y * 1.3);
                    half folds = .81 + .19 * saturate(dot(n, normalize(half3(.20, .88, .44))));
                    half3 dye = _BaseColor.rgb * (threads * folds + .10 * rim);
                    half alpha = _BaseColor.a + .12 * rim + .09 * hem;
                    return half4(dye, alpha * _Amount);
                }
                half3 original = texel.rgb * _BaseColor.rgb;
                half luma = dot(saturate(original), half3(.2126, .7152, .0722));
                // Compress highlights across all skin and clothing slots, including the face and shoes.
                half3 ghost = half3(.21, .25, .25) + luma * .14;
                ghost += clamp(original - luma, -.17, .17) * .28 + rim * .036;
                half light = .68 + .32 * saturate(n.y);
                return half4(lerp(original * light, ghost, _Amount),
                    texel.a * _BaseColor.a * lerp(1.0, .41 + .05 * rim, _Amount));
            }
            ENDHLSL
        }
    }
}
