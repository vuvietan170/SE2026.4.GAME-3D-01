Shader "HUS/V36/Apparition Fabric"
{
    Properties
    {
        _Tint("Tint", Color) = (.54,.64,.71,1)
        _Presence("Presence", Range(0,1)) = 1
        _Motion("Fabric motion", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Presence;
                float _Motion;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                float3 p = input.positionOS;
                float tail = input.uv.y * input.uv.y * _Motion;
                p.x += sin(input.uv.x * 12.566 + _Time.y * 1.9) * .043 * tail;
                p.z += cos(input.uv.x * 18.849 - _Time.y * 2.6) * .065 * tail;
                Varyings output;
                output.positionWS = TransformObjectToWorld(p);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 grainCell = floor(input.positionWS * 55);
                float grain = frac(sin(dot(grainCell, float3(27.32,61.31,13.33))) * 12547.71);
                float fringe = smoothstep(.65, 1, input.uv.y) * _Motion;
                clip(_Presence * (1 - fringe * .72) - grain);
                float3 toward = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(1 - saturate(abs(dot(normalize(input.normalWS), toward))), 2.4);
                half folds = .68 + .32 * saturate(dot(normalize(input.normalWS), normalize(half3(.31,.70,-.36))));
                return half4(_Tint.rgb * folds * (.82 + .23 * rim) + _Tint.rgb * .29 * rim, 1);
            }
            ENDHLSL
        }
    }
}
