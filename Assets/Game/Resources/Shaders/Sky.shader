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
            struct A { float4 p : POSITION; half4 c : COLOR; }; struct V { float4 p : SV_POSITION; half3 c : COLOR0; };
            V vert (A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = SRGBToLinear(i.c.rgb); return o; }
            half4 frag (V i) : SV_Target { return half4(i.c, 1); }
            ENDHLSL
        }
    }
}
