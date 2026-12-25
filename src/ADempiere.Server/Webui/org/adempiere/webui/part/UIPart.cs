namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.UIPart</c> (28 J): the UI part contract.</summary>
public interface UIPart
{
    /// <summary>Java <c>createPart(Object parent)</c>.</summary>
    object? createPart(object? parent);

    /// <summary>Java <c>getComponent()</c>.</summary>
    object? getComponent();
}
