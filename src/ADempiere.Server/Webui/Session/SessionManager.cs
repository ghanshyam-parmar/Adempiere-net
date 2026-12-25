namespace org.adempiere.webui.session;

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
