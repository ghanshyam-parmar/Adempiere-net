using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.acct;

/// <summary>Port of <c>org.adempiere.webui.acct.WAcctViewerData</c> (649 J, partial): the accounting-viewer query data.</summary>
public class WAcctViewerData
{
    /// <summary>windowNo.</summary>
    public int windowNo;

    /// <summary>AD_Client_ID.</summary>
    public int AD_Client_ID;

    /// <summary>The accounting schemas (Java MAcctSchema[] ASchemas).</summary>
    public object[]? ASchemas;

    /// <summary>The schema (Java MAcctSchema ASchema).</summary>
    public object? ASchema;

    /// <summary>documentQuery.</summary>
    public bool documentQuery;

    /// <summary>C_AcctSchema_ID.</summary>
    public int C_AcctSchema_ID;

    /// <summary>PostingType.</summary>
    public string PostingType = string.Empty;

    /// <summary>AD_Org_ID.</summary>
    public int AD_Org_ID;

    /// <summary>DateFrom.</summary>
    public DateTime? DateFrom;

    /// <summary>DateTo.</summary>
    public DateTime? DateTo;

    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID;

    /// <summary>Java <c>dispose()</c>: clears the schema selection and the window context (the whereInfo cache is not
    /// modelled in the port).</summary>
    public void dispose()
    {
        ASchemas = null;
        ASchema = null;
        Compiere.Util.Env.ClearWinContext(Compiere.Util.Env.GetCtx(), windowNo);
    }
}
