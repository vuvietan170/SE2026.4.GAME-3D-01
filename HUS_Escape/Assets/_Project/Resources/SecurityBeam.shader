Shader "HUS Escape/Security Beam"
{
    Properties { _BeamColor("Beam Color", Color) = (1,.04,.01,1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+2" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BeamColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half d = abs(i.uv.y * 2 - 1);
                half core = exp(-d*d*65);
                half halo = (1-d)*(1-d);
                half3 hue = _BeamColor.rgb;
                return half4(hue * (halo * .22h + core * 1.2h) + core * hue * half3(.42h,.42h,.35h), 1);
            }
            ENDHLSL
        }
    }
}
