using Component = org.adempiere.webui.component;
using Adempiere.Server.Webui.Part;
using Compiere.Model.Core;

namespace Adempiere.Server.Webui;

/// <summary>Port of <c>org.adempiere.webui.WArchive</c> (171 J, partial): the archive menu action.</summary>
public class WArchive
{
    /// <summary>The invoker (ZK component).</summary>
    public object? Invoker { get; }

    /// <summary>AD_Table_ID.</summary>
    public int AD_Table_ID { get; }

    /// <summary>Record_ID.</summary>
    public int Record_ID { get; }

    /// <summary>Java ctor.</summary>
    public WArchive(object? invoker, int adTableId, int recordId)
    {
        Invoker = invoker;
        AD_Table_ID = adTableId;
        Record_ID = recordId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.WLogin</c> (222 J, partial): the login UI part.</summary>
public class WLogin : AbstractUIPart
{
    /// <summary>The typed password (Java getTypedPassword).</summary>
    public string? TypedPassword { get; private set; }

    /// <summary>Java <c>WLogin()</c>.</summary>
    public WLogin()
    {
    }

    /// <inheritdoc />
    protected override object? DoCreatePart(object? parent) => this;

    /// <inheritdoc />
    public override object? GetComponent() => this;

    /// <summary>Java <c>changeRole(Locale, Properties)</c>.</summary>
    public void ChangeRole(object? locale, IDictionary<string, object?>? properties)
    {
    }

    /// <summary>Java <c>externalAuthentication(Locale, Properties, MUser)</c>.</summary>
    public void ExternalAuthentication(object? locale, IDictionary<string, object?>? properties, MUser? user)
    {
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? GetTypedPassword() => TypedPassword;

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void SetTypedPassword(string? password) => TypedPassword = password;

    /// <summary>Java <c>cleanup()</c>.</summary>
    public void Cleanup()
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.WRequest</c> (166 J, partial): the request menu action.</summary>
public class WRequest
{
    /// <summary>The invoker.</summary>
    public object? Invoker { get; }

    /// <summary>The table id.</summary>
    public int TableId { get; }

    /// <summary>The record id.</summary>
    public int RecordId { get; }

    /// <summary>The partner id.</summary>
    public int PartnerId { get; }

    /// <summary>Java ctor.</summary>
    public WRequest(object? invoker, int tableId, int recordId, int partnerId)
    {
        Invoker = invoker;
        TableId = tableId;
        RecordId = recordId;
        PartnerId = partnerId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.WSearch</c> (163 J, partial): the search menu action.</summary>
public class WSearch
{
    /// <summary>The window panel.</summary>
    public object? Panel { get; }

    /// <summary>The invoker.</summary>
    public object? Invoker { get; }

    /// <summary>The current grid tab.</summary>
    public object? CurrentTab { get; }

    /// <summary>The grid fields.</summary>
    public object? GridFields { get; }

    /// <summary>Java ctor.</summary>
    public WSearch(object? panel, object? invoker, object? currentTab, object? gridFields)
    {
        Panel = panel;
        Invoker = invoker;
        CurrentTab = currentTab;
        GridFields = gridFields;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.WZoomAcross</c> (125 J, partial): the zoom-across menu.</summary>
public class WZoomAcross
{
    /// <summary>The invoker.</summary>
    public object? Invoker { get; }

    /// <summary>The table name (Java ctor 1).</summary>
    public string? TableName { get; }

    /// <summary>The window id.</summary>
    public int WindowID { get; }

    /// <summary>The query.</summary>
    public Compiere.Model.MQuery? Query { get; }

    /// <summary>The PO (Java ctor 2).</summary>
    public object? PO { get; }

    /// <summary>Java ctor (table name).</summary>
    public WZoomAcross(object? invoker, string? tableName, int windowId, Compiere.Model.MQuery? query)
    {
        Invoker = invoker;
        TableName = tableName;
        WindowID = windowId;
        Query = query;
    }

    /// <summary>Java ctor (PO).</summary>
    public WZoomAcross(object? invoker, object? po, int windowId)
    {
        Invoker = invoker;
        PO = po;
        WindowID = windowId;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>
/// Port of <c>org.adempiere.webui.TimelineEventFeed</c> (132 J, partial): the timeline XML feed servlet.
/// </summary>
/// <remarks>
/// The Java <c>doGet</c> reads S_Resource_ID / uuid / tlid / date parameters, uses ScheduleUtil.getAssignmentSlots and builds the
/// timeline XML (TimelineUtil, XmlFns, XMLs, ZkCssHelper helpers). The port has no HttpServlet: the data access part can be driven
/// through <see cref="BuildEvents"/> once the remaining helpers (TimelineUtil, XmlFns) are ported - the placeholder records the
/// requested resource id / date.
/// </remarks>
public class TimelineEventFeed
{
    /// <summary>The last requested S_Resource_ID.</summary>
    public int ResourceId { get; private set; }

    /// <summary>The last requested date.</summary>
    public DateTime? Date { get; private set; }

    /// <summary>Java <c>doGet(HttpServletRequest, HttpServletResponse)</c> - parameter handling.</summary>
    public void DoGet(int resourceId, DateTime? date)
    {
        ResourceId = resourceId;
        Date = date;
    }
}

/// <summary>
/// Port of <c>org.adempiere.webui.AdempiereWebUI</c> (475 J, partial): the ZK web application / main window.
/// </summary>
public class AdempiereWebUI : Component.Window, IWebClient
{
    /// <summary>APP_NAME.</summary>
    public const string APP_NAME = "ADempiere";

    /// <summary>UID.</summary>
    public const string UID = "3.5";

    /// <summary>Java ctor.</summary>
    public AdempiereWebUI()
    {
    }

    /// <summary>Java <c>onCreate()</c>.</summary>
    public void OnCreate()
    {
    }

    /// <summary>Java <c>onOk()</c>.</summary>
    public void OnOk()
    {
    }

    /// <summary>Java <c>onCancel()</c>.</summary>
    public void OnCancel()
    {
    }

    /// <inheritdoc />
    public void LoginCompleted()
    {
    }

    /// <inheritdoc />
    public void Logout()
    {
    }

    /// <inheritdoc />
    public object? GetApplicationDesktop() => null;

    /// <inheritdoc />
    public void ChangeRole(MUser user)
    {
    }

    /// <inheritdoc />
    public object? GetPage() => null;

    /// <inheritdoc />
    public System.Collections.IList GetChildren() => new System.Collections.ArrayList();

    /// <inheritdoc />
    public void Detach()
    {
    }

    /// <inheritdoc />
    public void ClearDesktop()
    {
    }

    /// <inheritdoc />
    public object? GetKeylistener() => null;
}

/// <summary>Port of <c>org.adempiere.webui.ValuePreference</c> (540 J, partial): the value-preference window.</summary>
public class ValuePreference : Component.Window
{
    /// <summary>ValuePreference name.</summary>
    public const string NAME = "ValuePreference";

    /// <summary>The window number.</summary>
    public int WindowNo { get; }

    /// <summary>Java ctor.</summary>
    public ValuePreference(int windowNo)
    {
        WindowNo = windowNo;
    }

    /// <summary>Java static <c>start(GridField, Object)</c>.</summary>
    public static ValuePreference Start(Compiere.Model.GridField? mField, object? aValue) => new(0);

    /// <summary>Java static <c>start(GridField, Object, String)</c>.</summary>
    public static ValuePreference Start(Compiere.Model.GridField? mField, object? aValue, string? displayValue) => new(0);

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }

    /// <summary>Java <c>delete()</c>.</summary>
    public int Delete() => 0;

    /// <summary>Java <c>insert()</c>.</summary>
    public void Insert()
    {
    }
}
