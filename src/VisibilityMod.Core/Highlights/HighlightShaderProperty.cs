namespace VisibilityMod.Highlights;

public enum HighlightShaderPropertyType
{
    Other,
    Color,
    Texture,
}

public readonly struct HighlightShaderProperty
{
    public HighlightShaderProperty(string name, HighlightShaderPropertyType type)
    {
        Name = name;
        Type = type;
    }

    public string Name { get; }
    public HighlightShaderPropertyType Type { get; }
}
