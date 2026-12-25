using Component = org.adempiere.webui.component;
namespace Adempiere.Server.Webui.Panel;

/// <summary>Port of <c>org.adempiere.webui.panel.WSortTab</c> (647 J, partial): the sort-tab panel (implements IADTabPanel).</summary>
public class WSortTab : Component.Panel, IADTabPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The grid tab.</summary>
    public Compiere.Model.GridTab? GridTab { get; }

    /// <summary>Java ctor.</summary>
    public WSortTab(int windowNo, Compiere.Model.GridTab gridTab)
    {
        WindowNo = windowNo;
        GridTab = gridTab;
    }

    /// <summary>Java <c>addElement(Object)</c>.</summary>
    public void AddElement(object? obj)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <inheritdoc />
    public string? GetDisplayLogic() => null;

    /// <inheritdoc />
    public int GetTabLevel() => 0;

    /// <inheritdoc />
    public bool IsCurrent() => false;

    /// <inheritdoc />
    public string? GetTitle() => Title;

    /// <inheritdoc />
    public void CreateUI()
    {
    }

    /// <inheritdoc />
    public object? GetGridTab() => GridTab;

    /// <inheritdoc />
    public void Activate(bool b)
    {
    }

    /// <inheritdoc />
    public void Query()
    {
    }

    /// <summary>The title.</summary>
    public string? Title { get; set; }
}

/// <summary>Port of <c>InfoInvoicePanel</c> (652 J, partial): the invoice info panel.</summary>
public class InfoInvoicePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoInvoicePanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;
}

/// <summary>Port of <c>InfoCashLinePanel</c> (710 J, partial): the cash-line info panel.</summary>
public class InfoCashLinePanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoCashLinePanel(int windowNo, int recordId, string? value) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }
}

/// <summary>Port of <c>InfoPAttributePanel</c> (816 J, partial): the product-attribute info window.</summary>
public class InfoPAttributePanel : Component.Window
{
    /// <summary>Java ctor.</summary>
    public InfoPAttributePanel(object? parent)
    {
    }

    /// <summary>Java <c>getWhereClause()</c>.</summary>
    public string? GetWhereClause() => null;

    /// <summary>Java <c>getDisplay()</c>.</summary>
    public string? GetDisplay() => null;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>InfoBPartnerPanel</c> (864 J, partial): the business-partner info panel.</summary>
public class InfoBPartnerPanel : InfoPanel
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public InfoBPartnerPanel(int recordId, string? value, int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>InvoiceHistory</c> (940 J, partial): the invoice-history window.</summary>
public class InvoiceHistory : Component.Window
{
    /// <summary>Java ctor.</summary>
    public InvoiceHistory(object? parent)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
