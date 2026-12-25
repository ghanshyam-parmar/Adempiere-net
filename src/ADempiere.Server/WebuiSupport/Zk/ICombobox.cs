namespace org.zkoss.zkmax.zul.render;

/// <summary>The combo-box model the ported <c>Combobox2Default.render</c> reads (the ZK Combobox members the Java
/// renderer uses: uuid, zclass, width, button visibility, inner/outer attrs and the rendered children).</summary>
public interface ICombobox
{
    /// <summary>Java <c>getUuid()</c>.</summary>
    string? getUuid();

    /// <summary>Java <c>getZclass()</c>.</summary>
    string? getZclass();

    /// <summary>Java <c>getWidth()</c>.</summary>
    string? getWidth();

    /// <summary>Java <c>isButtonVisible()</c>.</summary>
    bool isButtonVisible();

    /// <summary>Java <c>getInnerAttrs()</c>.</summary>
    string? getInnerAttrs();

    /// <summary>Java <c>getOuterAttrs()</c>.</summary>
    string? getOuterAttrs();

    /// <summary>Java <c>writeChildren(SmartWriter)</c> - the rendered children markup.</summary>
    string? writeChildren();
}
