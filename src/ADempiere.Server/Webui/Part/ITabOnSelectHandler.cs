namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.ITabOnSelectHandler</c> (30 J).</summary>
public interface ITabOnSelectHandler
{
    /// <summary>The attribute key.</summary>
    public const string ATTRIBUTE_KEY = "TabOnSelectHandler";

    /// <summary>Java <c>onSelect()</c>.</summary>
    void OnSelect();
}
