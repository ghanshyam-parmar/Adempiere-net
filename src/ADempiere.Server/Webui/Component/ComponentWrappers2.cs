namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.Panel</c> (43 J): a Div with the horizontal/vertical constants.</summary>
public class Panel
{
    /// <summary>Horizontal.</summary>
    public const string HORIZONTAL = "horizontal";

    /// <summary>Vertical.</summary>
    public const string VERTICAL = "vertical";
}

/// <summary>Port of <c>org.adempiere.webui.component.Tabs</c> (37 J, ZK Tabs subclass with the default constructor).</summary>
public class Tabs
{
}

/// <summary>Port of <c>org.adempiere.webui.component.Tabpanels</c> (37 J, ZK Tabpanels subclass).</summary>
public class Tabpanels
{
}

/// <summary>Port of <c>org.adempiere.webui.component.ComboItem</c> (43 J): label + value item.</summary>
public class ComboItem
{
    /// <summary>The label (Java super(label)).</summary>
    public string? Label { get; set; }

    /// <summary>The value (Java setValue).</summary>
    public object? Value { get; set; }

    /// <summary>Java <c>ComboItem(String label)</c>.</summary>
    public ComboItem(string label) => Label = label;

    /// <summary>Java <c>ComboItem(String label, Object value)</c>.</summary>
    public ComboItem(string label, object? value)
    {
        Label = label;
        Value = value;
    }
}

/// <summary>Port of <c>org.adempiere.webui.component.Tab</c> (49 J): a tab with the label constructor and onClose delegation.</summary>
public class Tab
{
    /// <summary>The tab label (Java setLabel).</summary>
    public string? Label { get; set; }

    /// <summary>The linked panel close action (Java getLinkedPanel().onClose()).</summary>
    public Action? CloseAction { get; set; }

    /// <summary>Java <c>Tab(String str)</c>.</summary>
    public Tab(string str) => Label = str;

    /// <summary>Java <c>Tab()</c>.</summary>
    public Tab()
    {
    }

    /// <summary>Java <c>onClose()</c> - closes the linked panel.</summary>
    public void OnClose() => CloseAction?.Invoke();
}

/// <summary>Port of <c>org.adempiere.webui.component.Tabbox</c> (53 J): Tabbox with getTabpanel(index).</summary>
public class Tabbox
{
    /// <summary>The tab panels (Java getTabpanels().getChildren()).</summary>
    public System.Collections.IList Panels { get; set; } = new System.Collections.ArrayList();

    /// <summary>Java <c>getTabpanel(int index)</c>: index out of bounds throws.</summary>
    public object? GetTabpanel(int index)
    {
        try
        {
            return Panels[index];
        }
        catch (Exception exception)
        {
            throw new IndexOutOfRangeException(exception.Message, exception);
        }
    }
}
