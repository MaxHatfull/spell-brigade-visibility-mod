using System;
using UnityEngine;
using UnityEngine.Rendering;
using VisibilityMod.Highlights.Adapters.Discovery;
using VisibilityMod.Highlights.Sources;

namespace VisibilityMod.Highlights;

/// <summary>
/// Thin Unity MonoBehaviour wrapper: forwards lifecycle callbacks and the SRP
/// camera-render hook to the engine-independent <see cref="HighlightRuntime"/>.
/// </summary>
public class HighlightController : MonoBehaviour
{
    public static HighlightController Instance { get; private set; }

    private HighlightRuntime _runtime;

    public HighlightController(IntPtr pointer) : base(pointer)
    {
    }

    private void Awake()
    {
        Instance = this;
        RenderPipelineManager.beginCameraRendering += (Action<ScriptableRenderContext, Camera>)OnBeginCameraRendering;

        var resources = UnityHighlightRenderResources.Shared;
        var log = new BepInExHighlightLog(Plugin.Log);
        var sources = new IHighlightSource[]
        {
            new EnemyHighlightSource(new EnemyFinder(), log, resources),
            new AllyHighlightSource(new AllyFinder(), log, resources),
            new HealthPotionHighlightSource(new HealthPotionFinder(), log, resources),
            new ScrollHighlightSource(new ScrollFinder(), log, resources),
            new MagnetHighlightSource(new MagnetFinder(), log, resources),
        };

        _runtime = new HighlightRuntime(
            sources,
            resources,
            log,
            new UnityHighlightHost(),
            () => Plugin.Config.ReadHighlightSettings(),
            enabled => Plugin.Config.Enabled.Value = enabled);

        Plugin.Log.LogInfo("Highlight controller initialised.");
    }

    /// <summary>Called by the mod-level diagnostics coordinator when the dump key is pressed.</summary>
    public void DumpDiagnostics()
    {
        _runtime?.DumpDiagnostics();
    }

    private void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= (Action<ScriptableRenderContext, Camera>)OnBeginCameraRendering;
        _runtime?.Shutdown();
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        _runtime?.Update();
    }

    private void LateUpdate()
    {
        _runtime?.LateUpdate();
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        _runtime?.OnBeginCameraRendering();
    }
}
