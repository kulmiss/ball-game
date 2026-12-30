// See-through shader for particles, the ball's shadow and the shield.
Shader "BallGame/Fx"
{
    Properties { _MainTex ("Shape", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) [HideInInspector] _Dst ("10 covers what is behind, 1 adds light", Float) = 10 [HideInInspector] _Pull ("Drawn as if it were this much nearer, so that the road does not cut it", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha [_Dst] ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Color; float _Dst; float _Pull;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 p : SV_POSITION; half4 c : COLOR0; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; float3 w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(w); if (_Pull > 0) { float4 n = TransformWorldToHClip(w + normalize(_WorldSpaceCameraPos - w) * _Pull); o.p.z = n.z / n.w * o.p.w; } o.c = i.c * _Color; o.uv = i.uv; return o; }
            half4 frag (V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c; }
            ENDHLSL
        }
    }
}
