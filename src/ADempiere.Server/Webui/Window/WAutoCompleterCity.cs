using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WAutoCompleterCity</c> (245 J, partial): the city autocompleter.</summary>
public class WAutoCompleterCity : Component.AutoComplete
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public WAutoCompleterCity(int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>getC_City_ID()</c>.</summary>
    public int GetC_City_ID() => 0;

    /// <summary>Java <c>getAD_Client_ID()</c>.</summary>
    public int GetAD_Client_ID() => 0;

    /// <summary>Java <c>getC_Country_ID()</c>.</summary>
    public int GetC_Country_ID() => 0;

    /// <summary>Java <c>getC_Region_ID()</c>.</summary>
    public int GetC_Region_ID() => 0;

    /// <summary>Java <c>refreshData(String)</c>.</summary>
    public void RefreshData(string? value)
    {
    }

    /// <summary>Java <c>fillList()</c>.</summary>
    public void FillList()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
