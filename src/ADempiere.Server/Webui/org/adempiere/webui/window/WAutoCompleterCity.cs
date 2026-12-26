using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.WAutoCompleterCity</c> (245 J, partial): the city autocompleter.</summary>
public class WAutoCompleterCity : Component.AutoComplete
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>Java ctor.</summary>
    public WAutoCompleterCity(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>getC_City_ID()</c>.</summary>
    public int getC_City_ID() => 0;

    /// <summary>Java <c>getAD_Client_ID()</c>: Env.getAD_Client_ID(Env.getCtx()).</summary>
    public int getAD_Client_ID() => Compiere.Util.Env.GetAD_Client_ID(Compiere.Util.Env.GetCtx());

    /// <summary>Java <c>getC_Country_ID()</c>.</summary>
    public int getC_Country_ID() => 0;

    /// <summary>Java <c>getC_Region_ID()</c>.</summary>
    public int getC_Region_ID() => 0;

    /// <summary>Java <c>refreshData(String)</c>.</summary>
    public void refreshData(string? value)
    {
    }

    /// <summary>Java <c>fillList()</c>.</summary>
    public void fillList()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>onChanging(InputEvent evt)</c>: restarts the popup timer (ZK timer not ported), refreshes the
    /// city list for the typed value and calls the base handler.</summary>
    public override void onChanging(object? evt)
    {
        refreshData(evt as string);
        base.onChanging(evt);
    }
}
