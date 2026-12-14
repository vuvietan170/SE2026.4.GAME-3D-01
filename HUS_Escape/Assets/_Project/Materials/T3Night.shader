Shader "HUSEscape/T3 Night Sky" {
SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
Cull Off ZWrite Off
Pass { HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
V vert(float4 v:POSITION) { V o; o.pos=TransformObjectToHClip(v.xyz); o.dir=v.xyz; return o; }
half4 frag(V i):SV_Target {
float3 d=normalize(i.dir); float h=saturate(d.y);
float dist=length(d-normalize(float3(-.46,.48,.73)));
float3 sky=lerp(float3(.085,.105,.145),float3(.006,.012,.035),sqrt(h));
sky+=float3(.5,.62,.76)*(1-smoothstep(.022,.025,dist)) + float3(.04,.055,.075)*exp(-10*dist);
return half4(sky,1);
}
ENDHLSL } } }
