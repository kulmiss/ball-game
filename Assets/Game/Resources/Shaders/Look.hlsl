// Light and shine shared by World.shader and Ball.shader. tools/web/wwwroot/view.js does the same in the browser.
#ifndef BALLGAME_LOOK
#define BALLGAME_LOOK
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// Set once per level by GameView. They are linear colours.
float4 _LookSkyTop, _LookSkyLow, _LookAmbTop, _LookAmbLow;
// How bright lamps and windows are. More than one makes them glow on strong phones.
float _LookGlow;

// Richer colour and a soft contrast curve. Very bright spots stay above one, so that they glow.
half3 LookGrade(half3 c)
{
    c = max(0, lerp(dot(c, half3(0.3, 0.6, 0.1)).xxx, c, 1.13)); half3 g = sqrt(min(c, 1)); g = lerp(g, g * g * (3 - 2 * g), 0.38); return g * g + max(c - 1, 0);
}
// The haze is warmer and brighter towards the sun.
half3 LookFog(half3 c, float3 w, half fog, Light l)
{
    half s = saturate(dot(normalize(w - _WorldSpaceCameraPos), l.direction)), s2 = s * s; return MixFogColor(c, unity_FogColor.rgb + l.color * (s2 * s2 * s * 0.45), fog);
}

half3 LookAmbient(float3 n) { return lerp(_LookAmbLow.rgb, _LookAmbTop.rgb, n.y * 0.5 + 0.5); }
half3 LookShine(half3 c, float3 n, float3 w, half gloss, half lit, Light l)
{
    float3 v = normalize(GetWorldSpaceViewDir(w)), r = reflect(-v, n); half nv = saturate(dot(n, v)), e = 1 - nv, e2 = e * e, fr = e2 * e2 * e;
    half3 sky = lerp(_LookSkyLow.rgb, _LookSkyTop.rgb, smoothstep(-0.05, 0.75, r.y)); sky = lerp(half3(0.30, 0.20, 0.10), sky, smoothstep(-0.25, 0.05, r.y));
    float rs = saturate(dot(r, l.direction));
    c = lerp(c, sky, gloss * (0.10 + 0.55 * fr)); c += l.color * gloss * lit * (pow(rs, 18) * 0.55 + pow(rs, 160) * 2.5); c += _LookSkyLow.rgb * e2 * e * 0.07;
    return LookGrade(c);
}
#endif
