using System.Collections.Generic;

namespace VisibilityMod.Highlights;

public enum HighlightRendererKind
{
    Mesh,
    SkinnedMesh,
}

/// <summary>Engine renderer operations needed by a tracked highlight target.</summary>
public interface IHighlightRenderer
{
    HighlightRendererKind Kind { get; }
    string GameObjectName { get; }
    bool Exists { get; }
    bool Enabled { get; set; }
    bool IsActiveInHierarchy { get; }
    IHighlightMaterial SharedMaterial { get; }
    int SharedMaterialCount { get; }

    IHighlightPropertyBlock CreatePropertyBlock();
    void GetPropertyBlock(IHighlightPropertyBlock block);
    void SetPropertyBlock(IHighlightPropertyBlock block);

    /// <summary>Creates a child overlay renderer sharing this renderer's mesh/bones, or null if not possible.</summary>
    IHighlightRenderer CreateOverlay(IHighlightMaterial material);
    void Destroy();
}
