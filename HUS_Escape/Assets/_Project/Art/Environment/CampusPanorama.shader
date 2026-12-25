Shader "HUS/Environment/Campus Panorama"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("HDR Panorama", 2D) = "black" {}
        _Tint ("Tint", Color) = (0.5, 0.5, 0.5, 0.5)
        [Gamma] _Exposure ("Exposure", Float) = 1
        _Rotation ("Rotation", Range(0, 360)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            half4 _MainTex_HDR;
            half4 _Tint;
            half _Exposure;
            float _Rotation;

            struct SkyVertex
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            SkyVertex Vert(float4 position : POSITION)
            {
                float angle = radians(_Rotation);
                float sine, cosine;
                sincos(angle, sine, cosine);
                float3 rotated = float3(cosine * position.x - sine * position.z, position.y,
                    sine * position.x + cosine * position.z);
                SkyVertex result;
                result.position = UnityObjectToClipPos(rotated);
                result.direction = position.xyz;
                return result;
            }

            half4 Frag(SkyVertex input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float2 uv = float2(0.5 - atan2(direction.z, direction.x) / (2.0 * UNITY_PI),
                    1.0 - acos(clamp(direction.y, -1.0, 1.0)) / UNITY_PI);
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);
                // A quad crossing longitude 0/1 spans only a few pixels on the panorama.
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                half3 color = DecodeHDR(tex2Dgrad(_MainTex, uv, dx, dy), _MainTex_HDR);
                return half4(color * _Tint.rgb * unity_ColorSpaceDouble.rgb * _Exposure, 1);
            }
            ENDCG
        }
    }
}
