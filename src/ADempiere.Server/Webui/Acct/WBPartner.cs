using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.grid;

/// <summary>Port of the <c>org.adempiere.webui.grid</c> package: <c>WBPartner</c> (584 J, partial), the business-partner window.</summary>
public class WBPartner : Component.Window
{
    /// <summary>The window number.</summary>
    public int windowNo { get; }

    /// <summary>The selected business partner id (Java getC_BPartner_ID).</summary>
    public int C_BPartner_ID { get; private set; }

    /// <summary>Java ctor.</summary>
    public WBPartner(int windowNo) => this.windowNo = windowNo;

    /// <summary>Java <c>loadBPartner(int)</c>.</summary>
    public bool loadBPartner(int cBPartnerId)
    {
        C_BPartner_ID = cBPartnerId;
        return true;
    }

    /// <summary>Java <c>getC_BPartner_ID()</c>.</summary>
    public int getC_BPartner_ID() => C_BPartner_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
    public void valueChange(object? evt)
    {
    }
}
