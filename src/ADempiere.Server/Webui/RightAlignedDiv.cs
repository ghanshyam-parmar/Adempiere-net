namespace org.adempiere.webui;

/// <summary>The Div wrapper of LayoutUtils.makeRightAlign: label + style "text-align: right".</summary>
public sealed class RightAlignedDiv
{
    /// <summary>Creates the wrapper.</summary>
    public RightAlignedDiv(object? label) => Label = label;

    /// <summary>The wrapped label.</summary>
    public object? Label { get; }

    /// <summary>The Java div style.</summary>
    public string Style => "text-align: right";
}
