using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallGame
{
    /// <summary>The glow around bright spots and slightly darker corners. Only for phones that have power to spare.</summary>
    public sealed class Glow
    {
        readonly Camera _cam; readonly GameObject _box;
        public Glow(Camera cam, Transform parent)
        {
            _cam = cam; _box = new GameObject("Glow"); _box.transform.SetParent(parent, false); var v = _box.AddComponent<Volume>(); v.isGlobal = true; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.profile = p;
            var b = p.Add<Bloom>(true); b.threshold.value = 1.02f; b.intensity.value = .55f; b.scatter.value = .62f; b.clamp.value = 6; b.highQualityFiltering.value = false; b.downscale.value = BloomDownscaleMode.Half; b.maxIterations.value = 5;
            var g = p.Add<Vignette>(true); g.color.value = new Color(.10f, .04f, .12f); g.intensity.value = .20f; g.smoothness.value = .45f;
        }
        public void On(bool on) { _box.SetActive(on); _cam.GetUniversalAdditionalCameraData().renderPostProcessing = on; }
    }
}
