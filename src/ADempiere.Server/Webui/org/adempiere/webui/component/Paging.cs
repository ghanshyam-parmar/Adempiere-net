namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.zkoss.zul.Paging</c> stand-in: the active page and page size of a paged list.</summary>
public class Paging : HtmlBasedComponent
{
    /// <summary>The active page (Java <c>getActivePage()</c>/<c>setActivePage(int)</c>).</summary>
    public int ActivePage { get; set; }

    /// <summary>Java ZK <c>getActivePage()</c>.</summary>
    public int getActivePage() => ActivePage;

    /// <summary>Java ZK <c>setActivePage(int)</c>.</summary>
    public void setActivePage(int activePage) => ActivePage = activePage;

    /// <summary>The page size (Java ZK <c>getPageSize()</c>/<c>setPageSize(int)</c>).</summary>
    public int PageSize { get; private set; }

    /// <summary>Java ZK <c>setPageSize(int)</c>.</summary>
    public void setPageSize(int pageSize) => PageSize = pageSize;

    /// <summary>Java ZK <c>getPageSize()</c>.</summary>
    public int getPageSize() => PageSize;

    /// <summary>The total number of rows (Java ZK <c>getTotalSize()</c>/<c>setTotalSize(int)</c>).</summary>
    public int TotalSize { get; private set; }

    /// <summary>Java ZK <c>getTotalSize()</c>.</summary>
    public int getTotalSize() => TotalSize;

    /// <summary>Java ZK <c>setTotalSize(int)</c>.</summary>
    public void setTotalSize(int totalSize) => TotalSize = totalSize;

    /// <summary>Whether the detailed pager is shown (Java ZK <c>isDetailed()</c>/<c>setDetailed(boolean)</c>).</summary>
    public bool Detailed { get; private set; }

    /// <summary>Java ZK <c>setDetailed(boolean)</c>.</summary>
    public void setDetailed(bool detailed) => Detailed = detailed;

    /// <summary>Java ZK <c>isDetailed()</c>.</summary>
    public bool isDetailed() => Detailed;

    /// <summary>Whether the pager hides itself when there is only one page (Java ZK <c>isAutohide()</c>/<c>setAutohide(boolean)</c>).</summary>
    public bool Autohide { get; private set; }

    /// <summary>Java ZK <c>setAutohide(boolean)</c>.</summary>
    public void setAutohide(bool autohide) => Autohide = autohide;

    /// <summary>Java ZK <c>isAutohide()</c>.</summary>
    public bool isAutohide() => Autohide;
}
