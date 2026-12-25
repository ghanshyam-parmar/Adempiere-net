using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace Adempiere.Server.Webui.Acct
{

/// <summary>Port of <c>org.adempiere.webui.acct.WAcctViewer</c> (1516 J, partial): the accounting viewer window.</summary>
public class WAcctViewer : Component.Window
{
    /// <summary>The client id.</summary>
    public int AD_Client_ID { get; }

    /// <summary>The table id.</summary>
    public int AD_Table_ID { get; }

    /// <summary>The record id.</summary>
    public int Record_ID { get; }

    /// <summary>Lookup mode (Java isLookup).</summary>
    public bool Lookup { get; }

    /// <summary>Java <c>WAcctViewer()</c>.</summary>
    public WAcctViewer()
    {
    }

    /// <summary>Java ctor.</summary>
    public WAcctViewer(int clientId, int tableId, int recordId, bool isLookup = false)
    {
        AD_Client_ID = clientId;
        AD_Table_ID = tableId;
        Record_ID = recordId;
        Lookup = isLookup;
    }

    /// <summary>Java <c>isLookup()</c>.</summary>
    public bool IsLookup() => Lookup;

    /// <summary>Java <c>stateChanged()</c>.</summary>
    public void StateChanged()
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.acct.WAcctViewerData</c> (649 J, partial): the accounting-viewer query data.</summary>
public class WAcctViewerData
{
    /// <summary>WindowNo.</summary>
    public int WindowNo;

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
}

}

namespace Adempiere.Server.Webui.Grid
{
/// <summary>Port of the <c>org.adempiere.webui.grid</c> package: <c>WBPartner</c> (584 J, partial), the business-partner window.</summary>
public class WBPartner : Component.Window
{
    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>The selected business partner id (Java getC_BPartner_ID).</summary>
    public int C_BPartner_ID { get; private set; }

    /// <summary>Java ctor.</summary>
    public WBPartner(int windowNo) => WindowNo = windowNo;

    /// <summary>Java <c>loadBPartner(int)</c>.</summary>
    public bool LoadBPartner(int cBPartnerId)
    {
        C_BPartner_ID = cBPartnerId;
        return true;
    }

    /// <summary>Java <c>getC_BPartner_ID()</c>.</summary>
    public int GetC_BPartner_ID() => C_BPartner_ID;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>.</summary>
    public void ValueChange(object? evt)
    {
    }
}

}

namespace Adempiere.Server.Webui.Exceptions
{
    /// <summary>Port of <c>org.adempiere.webui.exception.ApplicationException</c> (42 J).</summary>
    public class ApplicationException : System.Exception
    {
        /// <summary>Java ctor.</summary>
        public ApplicationException(string? msg) : base(msg)
        {
        }

        /// <summary>Java ctor (msg, ex).</summary>
        public ApplicationException(string? msg, System.Exception? ex) : base(msg, ex)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Install
{
    /// <summary>Port of <c>org.adempiere.webui.install.WTranslationDialog</c> (251 J, partial): the translation dialog.</summary>
    public class WTranslationDialog
    {
        /// <summary>Java <c>getForm()</c>.</summary>
        public object? GetForm() => this;

        /// <summary>Java <c>onEvent(Event)</c>.</summary>
        public void OnEvent(object? e)
        {
        }
    }
}

namespace Adempiere.Server.Webui.Report
{
    /// <summary>Port of <c>org.adempiere.webui.report.HTMLExtension</c> (141 J, partial): the HTML report extension.</summary>
    public class HTMLExtension
    {
        /// <summary>The context path.</summary>
        public string? ContextPath { get; }

        /// <summary>The class prefix.</summary>
        public string? ClassPrefix { get; }

        /// <summary>The component id.</summary>
        public string? ComponentId { get; }

        /// <summary>Java ctor.</summary>
        public HTMLExtension(string? contextPath, string? classPrefix, string? componentId)
        {
            ContextPath = contextPath;
            ClassPrefix = classPrefix;
            ComponentId = componentId;
        }

        /// <summary>Java <c>getClassPrefix()</c>.</summary>
        public string? GetClassPrefix() => ClassPrefix;

        /// <summary>Java <c>getScriptURL()</c>.</summary>
        public string? GetScriptURL() => null;

        /// <summary>Java <c>getStyleURL()</c>.</summary>
        public string? GetStyleURL() => null;

        /// <summary>Java <c>getComponentId()</c>.</summary>
        public string? GetComponentId() => ComponentId;
    }
}

