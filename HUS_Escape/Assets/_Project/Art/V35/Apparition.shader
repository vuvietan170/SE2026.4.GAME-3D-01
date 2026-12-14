Shader "HUS/V35/Apparition"
{
    Properties
    {
        _BaseMap("Albedo", 2D) = "white" {}
        _Tint("Tint", Color) = (0.69, 0.78, 0.84, 1)
        _Presence("Presence", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="AlphaTest" }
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
                half _Presence;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD2; };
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
                float3 cell = floor(input.positionWS * float3(27, 16, 27));
                half grain = frac(sin(dot(cell, float3(21.37, 68.91, 29.07))) * 3817.51);
                clip(_Presence - grain);
                half4 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(surface.a - .28);
                half rim = pow(1 - saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS))), 3);
                half shade = lerp(.46, .73, saturate(input.normalWS.y * .55 + .44));
                return half4(surface.rgb * _Tint.rgb * shade + _Tint.rgb * rim * .16, 1);
            }
            ENDHLSL
        }
    }
}
