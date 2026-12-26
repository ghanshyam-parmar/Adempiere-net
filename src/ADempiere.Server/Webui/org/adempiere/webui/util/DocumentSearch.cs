using Compiere.Model;

namespace org.adempiere.webui.util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.DocumentSearch</c> (51 J): the document-number search that opens the window with a one-record query.
/// </summary>
/// <remarks>
/// Java calls <c>SessionManager.getAppDesktop().showWindow(windowId, query)</c>; the Blazor client has no SessionManager desktop yet
/// (the session package is a later zkwebui package), so the port records the request (WindowId/Query/WindowRequested) and raises
/// <see cref="WindowOpenRequested"/> for the UI to open the window. Everything else is the Java code: <c>query.setRecordCount(1)</c> and
/// return true.
/// </remarks>
public class DocumentSearch : AbstractDocumentSearch
{
    /// <summary>The window the search asked to open.</summary>
    public int? WindowId { get; private set; }

    /// <summary>The one-record query the search set.</summary>
    public MQuery? Query { get; private set; }

    /// <summary>True after a window request.</summary>
    public bool WindowRequested { get; private set; }

    /// <summary>Raised with (windowId, query) for the UI to show the window (the Java <c>showWindow</c> call).</summary>
    public event Action<int, MQuery>? WindowOpenRequested;

    /// <inheritdoc />
    protected override bool OpenWindow(int windowId, MQuery query)
    {
        query.SetRecordCount(1);
        WindowId = windowId;
        Query = query;
        WindowRequested = true;
        WindowOpenRequested?.Invoke(windowId, query);
        return true;
    }

    /// <summary>Java <c>openWindow(int windowId, MQuery query)</c>: the Java name of the open-window hook.</summary>
    protected bool openWindow(int windowId, MQuery query) => OpenWindow(windowId, query);
}

