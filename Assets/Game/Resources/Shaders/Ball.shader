// The player's ball: a painted texture with a soft highlight and optional glow.
Shader "BallGame/Ball"
{
    Properties { _MainTex ("Paint", 2D) = "white" {} _Shine ("Shine", Range(0,1)) = 0.3 _Glow ("Glow", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Look.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; float _Shine; float _Glow;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; half fog : TEXCOORD3; };
            V vert (A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag (V i) : SV_Target
            {
                half3 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb; float3 n = normalize(i.n), v = normalize(GetWorldSpaceViewDir(i.w)); Light l = GetMainLight();
                half d = saturate(dot(n, l.direction));
                half3 c = a * (LookAmbient(n) + l.color * d + _Glow + 0.08);
                return half4(LookFog(LookShine(c, n, i.w, 0.45 + 0.3 * _Shine, d, l), i.w, i.fog, l), 1);
            }
            ENDHLSL
        }
        UsePass "BallGame/World/SHADOWCASTER"
        UsePass "BallGame/World/DEPTHONLY"
    }
}
