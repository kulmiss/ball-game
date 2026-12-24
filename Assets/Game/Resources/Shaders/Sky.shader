Shader "BallGame/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; half4 c : COLOR; }; struct V { float4 p : SV_POSITION; half3 c : COLOR0; float3 w : TEXCOORD0; };
            V vert (A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.c = SRGBToLinear(i.c.rgb); return o; }
            half4 frag (V i) : SV_Target { Light l = GetMainLight(); half s = saturate(dot(normalize(i.w - _WorldSpaceCameraPos), l.direction)); return half4(i.c + l.color * (pow(s, 7) * 0.24 + pow(s, 60) * 0.5), 1); }
            ENDHLSL
        }
    }
}
