namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Decimalbox</c> stand-in: the numeric input of a <see cref="NumberBox"/> (width,
/// format and style).</summary>
public class Decimalbox
{
    /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
    public string? Width { get; private set; }

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>getWidth()</c>.</summary>
    public string? getWidth() => Width;

    /// <summary>Format pattern (Java ZK <c>getFormat()</c>/<c>setFormat(String)</c>).</summary>
    public string? Format { get; private set; }

    /// <summary>Java ZK <c>setFormat(String)</c>.</summary>
    public void setFormat(string? format) => Format = format;

    /// <summary>Java ZK <c>getFormat()</c>.</summary>
    public string? getFormat() => Format;

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;
}
