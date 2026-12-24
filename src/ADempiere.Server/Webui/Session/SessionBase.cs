namespace Adempiere.Server.Webui.Session;

/// <summary>Port of <c>org.adempiere.webui.session.ServerContext</c> (73 J): the per-thread server context (ThreadLocal Properties).</summary>
public static class ServerContext
{
    private static readonly ThreadLocal<IDictionary<string, object?>?> Current = new();

    /// <summary>Java <c>getCurrentInstance()</c>.</summary>
    public static IDictionary<string, object?>? GetCurrentInstance() => Current.Value;

    /// <summary>Java <c>dispose()</c>.</summary>
    public static void Dispose() => Current.Value = null;

    /// <summary>Java <c>setCurrentInstance(Properties ctx)</c>.</summary>
    public static void SetCurrentInstance(IDictionary<string, object?>? ctx) => Current.Value = ctx;
}

/// <summary>Port of <c>org.adempiere.webui.session.SessionManager</c> (367 J, partial): the session registry.</summary>
public static class SessionManager
{
    private static readonly Dictionary<string, object?> Sessions = [];
    private static readonly Dictionary<string, object?> Contexts = [];

    /// <summary>Java <c>isUserLoggedIn(Properties ctx)</c>.</summary>
    public static bool IsUserLoggedIn(IDictionary<string, object?>? ctx) => ctx is not null && ctx.Count > 0;

    /// <summary>Java <c>changeRole(MUser)</c>.</summary>
    public static void ChangeRole(Compiere.Model.Core.MUser? user)
    {
    }

    /// <summary>Java <c>activateDesktop(Desktop)</c>.</summary>
    public static bool ActivateDesktop(object? desktop) => true;

    /// <summary>Java <c>releaseDesktop(Desktop)</c>.</summary>
    public static void ReleaseDesktop(object? desktop)
    {
    }

    /// <summary>Java <c>createSession(HttpSession)</c>.</summary>
    public static void CreateSession(string? sessionId)
    {
        if (sessionId is not null)
        {
            Sessions[sessionId] = null;
        }
    }

    /// <summary>Java <c>getSession(String sessionId)</c>.</summary>
    public static object? GetSession(string sessionId) => Sessions.TryGetValue(sessionId, out var s) ? s : null;

    /// <summary>Java <c>existsSession(String sessionId)</c>.</summary>
    public static bool ExistsSession(string sessionId) => Sessions.ContainsKey(sessionId);

    /// <summary>Java <c>getSessionCache()</c>.</summary>
    public static Dictionary<string, object?> GetSessionCache() => Sessions;

    /// <summary>Java <c>clearSession(String sessionId)</c>.</summary>
    public static void ClearSession(string sessionId)
    {
        Sessions.Remove(sessionId);
        Contexts.Remove(sessionId);
    }

    /// <summary>Java <c>getSessionContext(String sessionId)</c> (the ServerContext of a session).</summary>
    public static IDictionary<string, object?>? GetSessionContext(string sessionId)
        => Contexts.TryGetValue(sessionId, out var ctx) ? ctx as IDictionary<string, object?> : null;

    /// <summary>Java <c>getAppDesktop()</c>.</summary>
    public static object? GetAppDesktop() => null;
}

/// <summary>Port of <c>org.adempiere.webui.session.SessionContextListener</c> (262 J, partial): the ZK session-context listener.</summary>
public class SessionContextListener
{
    /// <summary>servlet.sessionId.</summary>
    public const string SERVLET_SESSION_ID = "servlet.sessionId";

    /// <summary>Java <c>init(Execution, Execution)</c>.</summary>
    public void Init(object? executionCleanup, object? parentCleanup)
    {
    }

    /// <summary>Java <c>cleanup(Execution, Execution, List)</c>.</summary>
    public void Cleanup(object? executionCleanup, object? parentCleanup, System.Collections.IList? errors)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.session.SessionManagerListener</c> (96 J, partial): the HTTP session listener.</summary>
public class SessionManagerListener
{
    /// <summary>Java <c>sessionCreated(HttpSessionEvent)</c>.</summary>
    public void SessionCreated(string? sessionId) => SessionManager.CreateSession(sessionId);

    /// <summary>Java <c>sessionDestroyed(HttpSessionEvent)</c>.</summary>
    public void SessionDestroyed(string? sessionId)
    {
        if (sessionId is not null)
        {
            SessionManager.ClearSession(sessionId);
        }
    }
}

/// <summary>Port of <c>org.adempiere.webui.session.SessionTimeoutFilter</c> (85 J, partial): the timeout filter.</summary>
public class SessionTimeoutFilter
{
    /// <summary>Java <c>init(FilterConfig)</c>.</summary>
    public void Init(object? filterConfig)
    {
    }

    /// <summary>Java <c>doFilter(ServletRequest, ServletResponse, FilterChain)</c>.</summary>
    public void DoFilter(object? request, object? response, Action? chain)
    {
    }

    /// <summary>Java <c>destroy()</c>.</summary>
    public void Destroy()
    {
    }
}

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
