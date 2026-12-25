using Compiere.Model;

namespace org.adempiere.webui.panel;

/// <summary>Port of <c>org.adempiere.webui.panel.InfoProductPanel</c> (2126 J, partial): the product info panel.</summary>
public class InfoProductPanel : InfoPanel
{
    /// <summary>M_ATP_M_Warehouse_ID.</summary>
    protected int m_ATP_M_Warehouse_ID;

    /// <summary>M_Product_Category_ID.</summary>
    public int M_Product_Category_ID { get; private set; }

    /// <summary>M_AttributeSet_ID.</summary>
    public int M_AttributeSet_ID { get; private set; }

    /// <summary>Java ctor.</summary>
    public InfoProductPanel(int windowNo, int recordId = 0, string? value = null)
    {
    }

    /// <summary>Java <c>initInfo()</c>.</summary>
    public void InitInfo()
    {
    }

    /// <summary>Java <c>getFromClause()</c>.</summary>
    public string? GetFromClause() => null;

    /// <summary>Java <c>getSQLWhere()</c>.</summary>
    public string? GetSQLWhere() => null;

    /// <summary>Java <c>zoom()</c>.</summary>
    public void Zoom()
    {
    }

    /// <summary>Java <c>showHistory()</c>.</summary>
    public void ShowHistory()
    {
    }

    /// <summary>Java <c>getM_Product_Category_ID()</c>.</summary>
    public int GetM_Product_Category_ID() => M_Product_Category_ID;

    /// <summary>Java <c>getM_AttributeSet_ID()</c>.</summary>
    public int GetM_AttributeSet_ID() => M_AttributeSet_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}
