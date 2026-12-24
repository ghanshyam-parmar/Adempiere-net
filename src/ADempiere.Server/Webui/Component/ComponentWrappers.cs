namespace Adempiere.Server.Webui.Component;

/// <summary>Port of <c>org.adempiere.webui.component.IADTabList</c> (16 J): the tab-list contract.</summary>
public interface IADTabList
{
    /// <summary>Java <c>getSelectedIndex()</c>.</summary>
    int GetSelectedIndex();

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    void SetSelectedIndex(int curTabIndex);

    /// <summary>Java <c>refresh()</c>.</summary>
    void Refresh();
}

/// <summary>Port of <c>org.adempiere.webui.component.BackgroundColours</c> (27 J): the mandatory/error/correct background colour strings.</summary>
public static class BackgroundColours
{
    /// <summary>Mandatory field background.</summary>
    public const string MANDATORY = "background-color:#fbb5b5";

    /// <summary>Error background.</summary>
    public const string ERROR = "background-color:#ffffff";

    /// <summary>Correct background.</summary>
    public const string CORRECT = "background-color:#d18ae3";
}

/// <summary>
/// Port of the component-package ZK wrapper subclasses with no members of their own
/// (<c>ListHead</c> 26, <c>Columns</c> 27, <c>VerticalBox</c> 32, <c>Row</c> 32, <c>ListCell</c> 34, <c>ListHeader</c> 35).
/// </summary>
/// <remarks>
/// Java: <c>public class ListHead extends org.zkoss.zul.Listhead</c> etc. - empty subclasses (only ListCell adds the two constructors).
/// ZK's concrete component classes (Listhead/Columns/Rows/Vbox) have no .NET counterpart yet; the Blazor counterparts live in Razor
/// components (ADWindowPanel, ADTabpanel ...). The port keeps the class + name and the ListCell constructors as marker classes so the
/// class-for-class mapping exists when the component layer is built out.
/// </remarks>
public class ListHead
{
}

/// <summary>Port of <c>Columns</c> (27 J, ZK Columns subclass).</summary>
public class Columns
{
}

/// <summary>Port of <c>VerticalBox</c> (32 J, ZK Vbox subclass).</summary>
public class VerticalBox
{
}

/// <summary>Port of <c>Row</c> (32 J, ZK Row subclass).</summary>
public class Row
{
    /// <summary>The row style (Java setStyle, used by Rows.setNoStrip).</summary>
    public string? Style { get; set; }
}

/// <summary>Port of <c>ListCell</c> (34 J, ZK Listcell subclass with the String/empty constructors).</summary>
public class ListCell
{
    /// <summary>The cell text (Java super(str)).</summary>
    public string? Value { get; }

    /// <summary>Java <c>ListCell(String str)</c>.</summary>
    public ListCell(string? value)
    {
        Value = value;
    }

    /// <summary>Java <c>ListCell()</c>.</summary>
    public ListCell()
    {
    }
}

/// <summary>Port of <c>ListHeader</c> (35 J, ZK Listheader subclass).</summary>
public class ListHeader
{
}

