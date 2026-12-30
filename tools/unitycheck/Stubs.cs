// Stand-ins for Unity packages that are not available outside Unity.
namespace UnityEngine.InputSystem
{
    public class ButtonControl { public bool wasPressedThisFrame, isPressed; }
    public class InputDevice { } public class Keyboard : InputDevice { public static Keyboard current; public ButtonControl escapeKey; }
    public static class InputSystem { public static void ResetDevice(InputDevice device, bool alsoResetDontResetControls = false) { } }
}
namespace UnityEngine.Rendering.Universal
{
    public class UniversalRenderPipelineAsset : RenderPipelineAsset { public float renderScale { get; set; } public int msaaSampleCount { get; set; } public float shadowDistance { get; set; } public bool supportsHDR { get; set; } public override RenderPipeline CreatePipeline() => null; }
    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing { get; set; } }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) => null; }
    public enum BloomDownscaleMode { Half, Quarter }
    public class Bloom : VolumeComponent { public P<float> threshold, intensity, scatter, clamp; public P<bool> highQualityFiltering; public P<BloomDownscaleMode> downscale; public P<int> maxIterations; }
    public class Vignette : VolumeComponent { public P<Color> color; public P<float> intensity, smoothness; }
}
namespace UnityEngine.Rendering
{
    public class P<T> { public T value { get; set; } } public class VolumeComponent : ScriptableObject { }
    public class VolumeProfile : ScriptableObject { public T Add<T>(bool overrides) where T : VolumeComponent => null; }
    public class Volume : MonoBehaviour { public bool isGlobal { get; set; } public VolumeProfile profile { get; set; } }
}
namespace UnityEngine.Android { public static class AndroidApplication { public static AndroidJavaObject currentActivity; } }
