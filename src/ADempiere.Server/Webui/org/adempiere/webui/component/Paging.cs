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
}
