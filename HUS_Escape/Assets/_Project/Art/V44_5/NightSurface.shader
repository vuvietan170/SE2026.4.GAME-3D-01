Shader "HUS Escape/Night Surface"
{
    Properties
    {
        _BaseMap("Soft mask", 2D) = "white" {}
        _Sky("Environment panorama", 2D) = "black" {}
        _Color("Tint", Color) = (0.3,0.35,0.4,0.35)
        _Mode("Surface / wet / haze", Float) = 0
        _Gloss("Reflection contribution", Range(0,1)) = 0.23
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Sky); SAMPLER(sampler_Sky);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Mode;
            float _Gloss;
            CBUFFER_END
            struct Input
            {
                float3 positionOS:POSITION;
                float2 uv:TEXCOORD0;
                half4 color:COLOR;
            };
            struct Variation
            {
                float4 positionCS:SV_POSITION;
                float3 world:TEXCOORD0;
                float2 uv:TEXCOORD1;
                half4 color:TEXCOORD2;
            };
            Variation vert(Input v)
            {
                Variation o;
                o.world=TransformObjectToWorld(v.positionOS);
                o.positionCS=TransformWorldToHClip(o.world);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            half4 frag(Variation p):SV_Target
            {
                float alpha=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv).a*_Color.a;
                half3 color=_Color.rgb;
                if (_Mode>1.5 && _Mode<2.5)
                {
                    float t=_Time.y*.017;
                    float n=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv*.68+float2(t,.13)).r;
                    float distanceToEye=distance(p.world,GetCameraPositionWS());
                    alpha*=n*smoothstep(1.5,4.5,distanceToEye);
                }
                else if (_Mode>.5 && _Mode<1.5)
                {
                    float3 v=normalize(GetCameraPositionWS()-p.world);
                    float2 curl=float2(sin(p.world.z*16+_Time.y*.8),cos(p.world.x*14-_Time.y*.52))*.012;
                    float3 n=normalize(float3(curl.x,1,curl.y));
                    float3 reflected=reflect(-v,n);
                    float2 skyUV=float2(.5-atan2(reflected.z,reflected.x)*.15915494,1-acos(clamp(reflected.y,-1,1))*.31830989);
                    float fresnel=pow(1-saturate(v.y),3.5);
                    half3 sky=SAMPLE_TEXTURE2D(_Sky,sampler_Sky,skyUV).rgb;
                    color+=min(sky,2.0h)*(_Gloss*(.11h+.43h*fresnel));
                }
                if (_Mode>2.5)
                {
                    color*=p.color.rgb;
                    alpha*=p.color.a;
                }
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
}
