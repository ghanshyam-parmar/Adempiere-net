namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Tab</c> (49 J): a tab with the label constructor and onClose delegation.</summary>
public class Tab
{
    /// <summary>The tab label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>The linked panel close action (Java getLinkedPanel().onClose()).</summary>
    public Action? closeAction { get; set; }

    /// <summary>Java <c>Tab(String str)</c>.</summary>
    public Tab(string str) => Label = str;

    /// <summary>Java <c>Tab()</c>.</summary>
    public Tab()
    {
    }

    /// <summary>Java <c>onClose()</c> - closes the linked panel.</summary>
    public void onClose() => closeAction?.Invoke();
}
