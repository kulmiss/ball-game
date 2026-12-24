// Cartoon shader for the track, scenery, obstacles and animals. Colour comes from the corners, the pattern from surfaces.png.
// The corner alpha holds the surface number times 32, plus how much the corner sways in the wind.
Shader "BallGame/World"
{
    Properties { _Glow ("Glow", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Glow;
        CBUFFER_END
        float _NearBall; // How deep in the picture the ball is. Set by GameView.
        float3 Sway (float3 w, half a)
        {
            float t = _Time.y, b = a * 255.0 + 0.5, k = (b - 32.0 * floor(b / 32.0)) / 31.0; k = k < 0.05 ? 0 : k;
            w.x += k * 0.16 * (sin(t * 1.9 + w.x * 0.35 - w.z * 0.25) + 0.4 * sin(t * 4.3 + w.x * 1.3)); w.z += k * 0.07 * sin(t * 1.4 + w.x * 0.5); return w;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #pragma multi_compile_local_fragment _ NEAR_FADE
            #pragma multi_compile_fragment _ LOOK_FINE
            #include "Look.hlsl"
            TEXTURE2D_ARRAY(_LookSurfaces); SAMPLER(sampler_LookSurfaces);
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 c : COLOR0; float3 uv : TEXCOORD0; float3 w : TEXCOORD1; float4 n : TEXCOORD2; half fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert (A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = Sway(TransformObjectToWorld(i.p.xyz), i.c.a); o.p = TransformWorldToHClip(o.w); { float b = i.c.a * 255.0 + 0.5, k = floor(b - 32.0 * floor(b / 32.0)); o.n = float4(TransformObjectToWorldNormal(i.n), k == 1 ? 1 : 0); }
                o.c = SRGBToLinear(i.c.rgb); o.uv = float3(i.uv, floor((i.c.a * 255.0 + 0.5) / 32.0)); o.fog = ComputeFogFactor(o.p.z); return o;
            }
            half4 frag (V i) : SV_Target
            {
                #if defined(NEAR_FADE)
                // Things the ball has passed dissolve before they cover the view.
                float2 d = floor(i.p.xy); clip(saturate((-TransformWorldToView(i.w).z - _NearBall + 3.4) / 2.2) - (frac(52.9829189 * frac(dot(d, float2(0.06711056, 0.00583715)))) * 0.98 + 0.01));
                #endif
                float3 n = normalize(i.n.xyz);
                half4 s = SAMPLE_TEXTURE2D_ARRAY(_LookSurfaces, sampler_LookSurfaces, i.uv.xy, round(i.uv.z));
                #if defined(LOOK_FINE)
                // Strong phones only: the light and dark spots of the pattern tilt the surface, so that it gets real depth.
                {
                    const float e = 1.25 / 1024; float2 u = i.uv.xy; half hx = SAMPLE_TEXTURE2D_ARRAY(_LookSurfaces, sampler_LookSurfaces, u + float2(e, 0), round(i.uv.z)).g - s.g, hy = SAMPLE_TEXTURE2D_ARRAY(_LookSurfaces, sampler_LookSurfaces, u + float2(0, e), round(i.uv.z)).g - s.g;
                    float3 a = cross(ddy(i.w), n), b = cross(n, ddx(i.w)); float2 u1 = ddx(u), u2 = ddy(u); float3 t = a * u1.x + b * u2.x, v = a * u1.y + b * u2.y;
                    float k = rsqrt(max(max(dot(t, t), dot(v, v)), 1e-12)) * 1.5 * saturate(1.4 - distance(i.w, _WorldSpaceCameraPos) * 0.04); n = normalize(n + (t * hx + v * hy) * k);
                }
                #endif
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); half lit = saturate(dot(n, l.direction)) * l.shadowAttenuation;
                half3 c = i.c * s.rgb * 2 * (LookAmbient(n) + l.color * lit + _Glow);
                if (i.n.w > 0.5) return half4(LookFog(LookGrade(i.c * s.rgb * 2 * _LookGlow), i.w, i.fog, l), 1);
                return half4(LookFog(LookShine(c, n, i.w, s.a, lit, l), i.w, i.fog, l), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert (A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 p = TransformWorldToHClip(ApplyShadowBias(Sway(TransformObjectToWorld(i.p.xyz), i.c.a), TransformObjectToWorldNormal(i.n), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert (float4 p : POSITION, half4 c : COLOR) : SV_POSITION { return TransformWorldToHClip(Sway(TransformObjectToWorld(p.xyz), c.a)); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
