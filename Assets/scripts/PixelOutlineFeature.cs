using UnityEngine;
using UnityEngine.Rendering.Universal;

// Reuse URP's RenderGraph-aware full-screen pass; only affect the football camera.
public sealed class PixelOutlineFeature : FullScreenPassRendererFeature
{
    public RenderTexture targetTexture;

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        Camera camera = renderingData.cameraData.camera;
        if (camera.cameraType != CameraType.Game || targetTexture == null ||
            camera.targetTexture != targetTexture)
            return;

        injectionPoint = InjectionPoint.BeforeRenderingPostProcessing;
        fetchColorBuffer = true;
        requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
        bindDepthStencilAttachment = false;
        base.AddRenderPasses(renderer, ref renderingData);
    }
}