using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace BallGame.EditorTools
{
    /// <summary>Checks that the surface patterns are imported and that every shader compiles for the editor and for Android phones.</summary>
    public static class CheckLook
    {
        [MenuItem("Ball Game/Check the look")]
        public static void Run()
        {
            int bad = 0; var tex = Resources.Load<Texture2DArray>("Art/surfaces");
            if (tex == null || tex.depth != 8) { bad++; Debug.LogError("[Look] surfaces: " + (tex == null ? "not imported as an array" : tex.depth + " layers")); }
            else Debug.Log("[Look] surfaces: " + tex.width + "x" + tex.height + ", " + tex.depth + " layers, " + tex.format + ", " + tex.wrapMode + ", linear " + !tex.isDataSRGB);
            string[][] keys = { new string[0], new[] { "FOG_LINEAR", "_MAIN_LIGHT_SHADOWS" }, new[] { "FOG_LINEAR", "_MAIN_LIGHT_SHADOWS", "_SHADOWS_SOFT" }, new[] { "FOG_LINEAR", "_MAIN_LIGHT_SHADOWS", "_SHADOWS_SOFT", "INSTANCING_ON" } };
            foreach (var name in new[] { "World", "Ball", "Sky", "Fx" })
            {
                var shader = Resources.Load<Shader>("Shaders/" + name); if (shader == null) { bad++; Debug.LogError("[Look] " + name + " is missing"); continue; }
                foreach (var m in ShaderUtil.GetShaderMessages(shader)) { if (m.severity == ShaderCompilerMessageSeverity.Error) bad++; Debug.Log("[Look] " + name + " " + m.severity + ": " + m.message + " " + m.file + ":" + m.line); }
                var sub = ShaderUtil.GetShaderData(shader).GetSubshader(0); int ok = 0;
                for (int p = 0; p < sub.PassCount; p++)
                {
                    var pass = sub.GetPass(p); if (name == "Ball" && pass.Name != "Forward") continue; // borrowed from World with UsePass, checked there
                    foreach (var k in keys)
                    {
                        Try(ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64); Try(ShaderCompilerPlatform.GLES3x, BuildTarget.Android); Try(ShaderCompilerPlatform.Vulkan, BuildTarget.Android);
                        void Try(ShaderCompilerPlatform api, BuildTarget target)
                        {
                            // On GLES and Vulkan the vertex result holds both halves, so ask for each and report only real errors.
                            foreach (var type in new[] { ShaderType.Vertex, ShaderType.Fragment })
                            {
                                var r = pass.CompileVariant(type, k, api, target); var text = new StringBuilder(); bool error = false;
                                foreach (var m in r.Messages) { if (m.severity == ShaderCompilerMessageSeverity.Error) error = true; text.Append(" ").Append(m.severity).Append(": ").Append(m.message).Append(" (").Append(m.file).Append(":").Append(m.line).Append(")"); }
                                if (error || (!r.Success && type == ShaderType.Vertex)) { bad++; Debug.LogError("[Look] " + name + "/" + pass.Name + " " + api + " " + type + " failed:" + text); } else ok++;
                                if (!error && text.Length > 0) Debug.Log("[Look] " + name + "/" + pass.Name + " " + api + " note:" + text);
                            }
                        }
                    }
                }
                Debug.Log("[Look] " + name + ": " + ok + " versions compiled");
            }
            Debug.Log("[Look] " + (bad == 0 ? "All good" : bad + " problems")); if (Application.isBatchMode) EditorApplication.Exit(bad == 0 ? 0 : 1);
        }
    }
}
