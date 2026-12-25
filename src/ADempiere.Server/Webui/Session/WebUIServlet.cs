namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.WebUIServlet</c> (161 J, partial): the webui servlet.</summary>
public class WebUIServlet
{
    /// <summary>Java <c>init(ServletConfig)</c>.</summary>
    public void Init(object? servletConfig)
    {
    }

    /// <summary>Java <c>service(HttpServletRequest, HttpServletResponse)</c>.</summary>
    public void Service(object? request, object? response)
    {
    }

    /// <summary>Java <c>destroy()</c>.</summary>
    public void Destroy()
    {
    }

    /// <summary>Java <c>isShuttingDown()</c>.</summary>
    public bool IsShuttingDown() => ShuttingDown;

    /// <summary>The shutting-down flag (Java setShuttingDown).</summary>
    public bool ShuttingDown { get; private set; }

    /// <summary>Java <c>setShuttingDown(boolean)</c>.</summary>
    public void SetShuttingDown(bool flag) => ShuttingDown = flag;
}
