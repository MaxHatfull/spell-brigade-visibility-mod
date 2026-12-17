namespace VisibilityMod.Highlights;

/// <summary>Engine material-property-block operations needed to merge highlight values.</summary>
public interface IHighlightPropertyBlock
{
    void SetColor(string propertyName, ColorRgba color);
    void SetTexture(string propertyName, IHighlightTexture texture);
}
