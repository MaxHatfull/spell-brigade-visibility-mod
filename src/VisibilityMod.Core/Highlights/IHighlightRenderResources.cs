namespace VisibilityMod.Highlights;

/// <summary>Shared engine resources for overlay highlights.</summary>
public interface IHighlightRenderResources
{
    string AdditiveShaderName { get; }
    IHighlightTexture WhiteTexture { get; }

    /// <summary>Creates a new material using the additive overlay shader, or null if unavailable.</summary>
    IHighlightMaterial CreateAdditiveMaterial();
}
