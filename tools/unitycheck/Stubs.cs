// Stand-ins for Unity packages that are not available outside Unity.
namespace UnityEngine.InputSystem
{
    public class ButtonControl { public bool wasPressedThisFrame; }
    public class Keyboard { public static Keyboard current; public ButtonControl escapeKey; }
}
namespace UnityEngine.Rendering.Universal
{
    public class UniversalRenderPipelineAsset : RenderPipelineAsset { public float renderScale { get; set; } public int msaaSampleCount { get; set; } public float shadowDistance { get; set; } public override RenderPipeline CreatePipeline() => null; }
}
namespace UnityEngine.Android { public static class AndroidApplication { public static AndroidJavaObject currentActivity; } }
