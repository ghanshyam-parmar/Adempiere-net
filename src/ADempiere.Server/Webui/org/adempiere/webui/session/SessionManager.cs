using Compiere.Util;
using org.adempiere.webui.util;

namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.SessionManager</c> (367 J, partial): the session registry.</summary>
public static class SessionManager
{
    private static readonly Dictionary<string, object?> Sessions = [];
    private static readonly Dictionary<string, object?> DesktopCache = [];
    private static readonly Dictionary<string, object?> Contexts = [];
    private static readonly Dictionary<string, IDictionary<string, object?>> SessionContextCache = [];
    private static readonly Dictionary<string, object?> ApplicationCache = [];
    private static readonly Dictionary<string, object?> ExecutionCarryOverCache = [];
    private static readonly Dictionary<string, object?> SessionUserPreferenceCache = [];
    private static readonly Dictionary<string, string> UserAuthenticationCache = [];

    /// <summary>Java <c>isUserLoggedIn(Properties ctx)</c>.</summary>
    public static bool isUserLoggedIn(IDictionary<string, object?>? ctx) => ctx is not null && ctx.Count > 0;

    /// <summary>Java <c>changeRole(MUser)</c>.</summary>
    public static void changeRole(Compiere.Model.Core.MUser? user)
    {
    }

    /// <summary>Java <c>activateDesktop(desktop)</c>.</summary>
    public static bool activateDesktop(object? desktop) => true;

    /// <summary>Java <c>releaseDesktop(desktop)</c>.</summary>
    public static void releaseDesktop(object? desktop)
    {
    }

    /// <summary>Java <c>createSession(HttpSession)</c>.</summary>
    public static void createSession(string? sessionId)
    {
        if (sessionId is not null)
        {
            Sessions[sessionId] = null;
        }
    }

    /// <summary>Java <c>getSession(String sessionId)</c>.</summary>
    public static object? getSession(string sessionId) => Sessions.TryGetValue(sessionId, out var s) ? s : null;

    /// <summary>Java <c>existsSession(String sessionId)</c>.</summary>
    public static bool existsSession(string sessionId) => Sessions.ContainsKey(sessionId);

    /// <summary>Java <c>getSessionCache()</c>.</summary>
    public static Dictionary<string, object?> getSessionCache() => Sessions;

    /// <summary>Java <c>clearSession(String sessionId)</c>.</summary>
    public static void clearSession(string sessionId)
    {
        Sessions.Remove(sessionId);
        Contexts.Remove(sessionId);
        SessionContextCache.Remove(sessionId);
    }

    /// <summary>Java <c>getSessionContext(String sessionId)</c> (the ServerContext of a session).</summary>
    public static IDictionary<string, object?>? getSessionContext(string sessionId)
        => Contexts.TryGetValue(sessionId, out var ctx) ? ctx as IDictionary<string, object?> : null;

    /// <summary>Java <c>setApplicationDesktop(String sessionId, IDesktop desktop)</c>.</summary>
    public static void setApplicationDesktop(string sessionId, object? desktop) => DesktopCache[sessionId] = desktop;

    /// <summary>Java <c>getApplicationDesktop(String sessionId)</c>.</summary>
    public static object? getApplicationDesktop(string sessionId) => DesktopCache.TryGetValue(sessionId, out var desktop) ? desktop : null;

    /// <summary>Java <c>getAppDesktop()</c>: the application desktop registered for the current servlet session.</summary>
    public static object? getAppDesktop()
    {
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        return string.IsNullOrEmpty(sessionId) ? null : getApplicationDesktop(sessionId);
    }

    /// <summary>Java <c>removeSession(String sessionId)</c>.</summary>
    public static void removeSession(string sessionId)
    {
        if (Sessions.ContainsKey(sessionId))
        {
            Sessions.Remove(sessionId);
            removeSessionCache(sessionId);
        }
    }

    /// <summary>Java <c>createSessionContext(String sessionId)</c>.</summary>
    public static void createSessionContext(string sessionId)
    {
        var context = new Dictionary<string, object?>();
        context[SessionContextListener.SERVLET_SESSION_ID] = sessionId;
        SessionContextCache[sessionId] = context;
    }

    /// <summary>Java <c>containsKeySessionContext(String sessionId)</c>.</summary>
    public static bool containsKeySessionContext(string sessionId) => SessionContextCache.ContainsKey(sessionId);

    /// <summary>Java <c>removeSessionContext(String sessionId)</c>.</summary>
    public static void removeSessionContext(string sessionId) => SessionContextCache.Remove(sessionId);

    /// <summary>Java <c>getSessionContextCache()</c>.</summary>
    public static Dictionary<string, IDictionary<string, object?>> getSessionContextCache() => SessionContextCache;

    /// <summary>Java <c>setApplication(String sessionId, IWebClient application)</c>.</summary>
    public static void setApplication(string sessionId, object? application) => ApplicationCache[sessionId] = application;

    /// <summary>Java <c>getApplication(String sessionId)</c>.</summary>
    public static object? getApplication(string sessionId)
        => ApplicationCache.TryGetValue(sessionId, out var application) ? application : null;

    /// <summary>Java <c>getApplication()</c>: the application of the current servlet session.</summary>
    public static object? getApplication()
    {
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        return string.IsNullOrEmpty(sessionId) ? null : getApplication(sessionId);
    }

    /// <summary>Java <c>removeApplication(String sessionId)</c>.</summary>
    public static void removeApplication(string sessionId) => ApplicationCache.Remove(sessionId);

    /// <summary>Java <c>getAppicationCache()</c>.</summary>
    public static Dictionary<string, object?> getAppicationCache() => ApplicationCache;

    /// <summary>Java <c>getDesktopCache()</c>.</summary>
    public static Dictionary<string, object?> getDesktopCache() => DesktopCache;

    /// <summary>Java <c>removeDestop(String sessionId)</c> (Java spelling).</summary>
    public static void removeDestop(string sessionId) => DesktopCache.Remove(sessionId);

    /// <summary>Java <c>setExecutionCarryOverCache(String sessionId, ExecutionCarryOver)</c>.</summary>
    public static void setExecutionCarryOverCache(string sessionId, object? executionCarryOver)
        => ExecutionCarryOverCache[sessionId] = executionCarryOver;

    /// <summary>Java <c>getExecutionCarryOver(String sessionId)</c>.</summary>
    public static object? getExecutionCarryOver(string sessionId)
        => ExecutionCarryOverCache.TryGetValue(sessionId, out var value) ? value : null;

    /// <summary>Java <c>existsExecutionCarryOver(String sessionId)</c>.</summary>
    public static bool existsExecutionCarryOver(string sessionId) => ExecutionCarryOverCache.ContainsKey(sessionId);

    /// <summary>Java <c>getExecutionCarryOverCache()</c>.</summary>
    public static Dictionary<string, object?> getExecutionCarryOverCache() => ExecutionCarryOverCache;

    /// <summary>Java <c>removeExecutionCarryOver(String sessionId)</c>.</summary>
    public static void removeExecutionCarryOver(string sessionId) => ExecutionCarryOverCache.Remove(sessionId);

    /// <summary>Java <c>loadUserPreference(Integer authenticatedUserId)</c>.</summary>
    public static void loadUserPreference(int authenticatedUserId)
    {
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        var userPreference = new UserPreference();
        userPreference.loadPreference(authenticatedUserId);
        if (!string.IsNullOrEmpty(sessionId))
        {
            SessionUserPreferenceCache[sessionId] = userPreference;
        }
    }

    /// <summary>Java <c>getUserPreference()</c>: the preference of the current servlet session.</summary>
    public static UserPreference? getUserPreference()
    {
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        return string.IsNullOrEmpty(sessionId) ? null : getUserPreference(sessionId);
    }

    /// <summary>Java <c>getUserPreference(String sessionId)</c>.</summary>
    public static UserPreference? getUserPreference(string sessionId)
        => SessionUserPreferenceCache.TryGetValue(sessionId, out var preference) ? preference as UserPreference : null;

    /// <summary>Java <c>removeSessionUserPreference(String sessionId)</c>.</summary>
    public static void removeSessionUserPreference(string sessionId) => SessionUserPreferenceCache.Remove(sessionId);

    /// <summary>Java <c>getSessionUserPreferenceCache()</c>.</summary>
    public static Dictionary<string, object?> getSessionUserPreferenceCache() => SessionUserPreferenceCache;

    /// <summary>Java <c>setUserAuthentication(String sessionId, String authentication)</c>.</summary>
    public static void setUserAuthentication(string sessionId, string? authentication)
    {
        if (authentication is not null)
        {
            UserAuthenticationCache[sessionId] = authentication;
        }
    }

    /// <summary>Java <c>getUserAuthentication(String sessionId)</c>.</summary>
    public static string? getUserAuthentication(string sessionId)
        => UserAuthenticationCache.TryGetValue(sessionId, out var authentication) ? authentication : null;

    /// <summary>Java <c>removeUserAuthentication(String sessionId)</c>.</summary>
    public static void removeUserAuthentication(string sessionId) => UserAuthenticationCache.Remove(sessionId);

    /// <summary>Java <c>getUserAuthenticationCache()</c>.</summary>
    public static Dictionary<string, string> getUserAuthenticationCache() => UserAuthenticationCache;

    /// <summary>Java <c>removeSessionCache(String sessionId)</c>.</summary>
    public static void removeSessionCache(string sessionId)
    {
        removeSessionUserPreference(sessionId);
        removeDestop(sessionId);
        removeExecutionCarryOver(sessionId);
        removeApplication(sessionId);
        removeSessionContext(sessionId);
        removeUserAuthentication(sessionId);
    }

    /// <summary>Java <c>cleanSessionBackground(String sessionId)</c>: log out the desktop and clear the caches.</summary>
    public static void cleanSessionBackground(string sessionId)
    {
        if (getApplication(sessionId) is IWebClient application)
        {
            var dashboard = application.getApplicationDesktop();
            if (dashboard is org.adempiere.webui.desktop.IDesktop desktop)
            {
                desktop.logout();
            }

            application.getChildren().Clear();
            application.detach();
            application.clearDesktop();
        }

        removeExecutionCarryOver(sessionId);
        removeDestop(sessionId);
        removeApplication(sessionId);
    }
}
