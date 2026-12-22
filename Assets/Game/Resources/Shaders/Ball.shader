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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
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
                half d = saturate(dot(n, l.direction) * 0.7 + 0.3); half s = pow(saturate(dot(n, normalize(l.direction + v))), lerp(12, 70, _Shine)) * _Shine;
                half rim = pow(1 - saturate(dot(n, v)), 3) * (0.15 + 0.5 * _Shine);
                half3 c = a * (SampleSH(n) + l.color * d + _Glow) + (s + rim * 0.4) * l.color;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "BallGame/World/SHADOWCASTER"
        UsePass "BallGame/World/DEPTHONLY"
    }
}
