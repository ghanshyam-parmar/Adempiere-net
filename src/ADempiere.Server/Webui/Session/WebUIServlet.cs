namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.WebUIServlet</c> (161 J, partial): the webui servlet.</summary>
public class WebUIServlet
{
    /// <summary>Java <c>init(ServletConfig)</c>.</summary>
    public void init(object? servletConfig)
    {
    }

    /// <summary>Java <c>service(HttpServletRequest, HttpServletResponse)</c>.</summary>
    public void service(object? request, object? response)
    {
    }

    /// <summary>Java <c>destroy()</c>.</summary>
    public void destroy()
    {
    }

    /// <summary>Java <c>isShuttingDown()</c>.</summary>
    public bool isShuttingDown() => ShuttingDown;

    /// <summary>The shutting-down flag (Java setShuttingDown).</summary>
    public bool ShuttingDown { get; private set; }

    /// <summary>Java <c>setShuttingDown(boolean)</c>.</summary>
    public void setShuttingDown(bool flag) => ShuttingDown = flag;
}
