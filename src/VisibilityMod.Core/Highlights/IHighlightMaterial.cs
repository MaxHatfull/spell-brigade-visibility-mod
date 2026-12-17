using System.Collections.Generic;

namespace VisibilityMod.Highlights;

/// <summary>Engine material operations needed by highlights and overlay materials.</summary>
public interface IHighlightMaterial
{
    string ShaderName { get; }
    bool HasShader { get; }
    int RenderQueue { get; set; }
    int ShaderRenderQueue { get; }
    IReadOnlyList<HighlightShaderProperty> Properties { get; }

    bool HasProperty(string propertyName);
    void SetFloat(string propertyName, float value);
    void SetInt(string propertyName, int value);
    void SetColor(string propertyName, ColorRgba color);
    void SetTexture(string propertyName, IHighlightTexture texture);
    IHighlightTexture GetTexture(string propertyName);
    void EnableKeyword(string keyword);
    void DisableKeyword(string keyword);

    IHighlightMaterial Clone();
}
