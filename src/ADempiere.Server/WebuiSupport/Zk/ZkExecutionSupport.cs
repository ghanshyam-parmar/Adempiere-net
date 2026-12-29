using System.Globalization;

namespace org.zkoss.zk.ui
{
    /// <summary>
    /// Minimal substitute for the ZK execution/desktop/session API used by the ported zkwebui classes
    /// (<c>org.zkoss.zk.ui.Executions.getCurrent().getParameter(...)</c>,
    /// <c>getCurrent().getDesktop().getSession().setAttribute(...)</c>). The current execution is a process-wide
    /// stand-in whose request parameters and session attributes can be set by the host; a Blazor request layer can
    /// populate <see cref="Executions.Current"/> per request.
    /// </summary>
    public static class Executions
    {
        /// <summary>The current execution stand-in (created on first access).</summary>
        public static Execution? Current { get; set; }

        /// <summary>Java <c>Executions.getCurrent()</c>: the current execution (never null in the port).</summary>
        public static Execution getCurrent() => Current ??= new Execution();
    }

    /// <summary>Minimal stand-in for a ZK <c>Execution</c>: request parameters and the desktop/session.</summary>
    public class Execution
    {
        /// <summary>The request parameters readable through <see cref="getParameter"/>.</summary>
        public Dictionary<string, string?> Parameters { get; } = new(StringComparer.Ordinal);

        private readonly Desktop desktop = new();

        /// <summary>Java <c>getParameter(String name)</c>: the request parameter value or null.</summary>
        public string? getParameter(string? name)
            => name is not null && Parameters.TryGetValue(name, out var value) ? value : null;

        /// <summary>Java <c>setParameter(String name, String value)</c> (port helper for the host layer).</summary>
        public void setParameter(string name, string? value) => Parameters[name] = value;

        /// <summary>Java <c>getDesktop()</c>: the desktop of this execution.</summary>
        public Desktop getDesktop() => desktop;
    }

    /// <summary>Minimal stand-in for a ZK <c>Desktop</c>: only the session is modelled.</summary>
    public class Desktop
    {
        private readonly Session session = new();

        /// <summary>Java <c>getSession()</c>: the HTTP session of this desktop.</summary>
        public Session getSession() => session;
    }

    /// <summary>Minimal stand-in for a ZK <c>Session</c>: a name/value attribute map (the HTTP session attributes).
    /// </summary>
    public class Session
    {
        /// <summary>The session attributes (<c>getAttribute</c>/<c>setAttribute</c>).</summary>
        public Dictionary<string, object?> Attributes { get; } = new(StringComparer.Ordinal);

        /// <summary>Java <c>setAttribute(String name, Object value)</c>.</summary>
        public void setAttribute(string name, object? value) => Attributes[name] = value;

        /// <summary>Java <c>getAttribute(String name)</c>.</summary>
        public object? getAttribute(string name)
            => Attributes.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>
    /// Stand-in for the ZK <c>org.zkoss.zk.ui.WrongValueException</c> (the ported LoginPanel declares the same internal
    /// type in the webui panel namespace; this public one is for the other namespaces).
    /// </summary>
    public class WrongValueException : Exception
    {
        /// <summary>Java <c>WrongValueException(String message)</c>.</summary>
        public WrongValueException(string? message) : base(message)
        {
        }
    }
}

namespace org.zkoss.zk.au.@out
{
    /// <summary>Minimal stand-in for the ZK echo request <c>AuEcho</c> (target, event name, data): the client echo is
    /// not ported; the request object is recorded by <see cref="Clients.response(object?)"/>.</summary>
    public class AuEcho
    {
        /// <summary>Java ctor <c>AuEcho(Component target, String eventName, Object data)</c>.</summary>
        public AuEcho(object? target, string? eventName, object? data)
        {
            Target = target;
            EventName = eventName;
            Data = data;
        }

        /// <summary>The echo target component.</summary>
        public object? Target { get; }

        /// <summary>The event name to echo.</summary>
        public string? EventName { get; }

        /// <summary>The event data.</summary>
        public object? Data { get; }
    }

    /// <summary>Minimal stand-in for the ZK client script response <c>AuScript</c>: the target and the script text.
    /// </summary>
    public class AuScript
    {
        /// <summary>Java ctor <c>AuScript(Component target, String script)</c>.</summary>
        public AuScript(object? target, string? script)
        {
            Target = target;
            Script = script;
        }

        /// <summary>The target component (may be null).</summary>
        public object? Target { get; }

        /// <summary>The client script text.</summary>
        public string? Script { get; }
    }

    /// <summary>Minimal stand-in for the ZK client focus response <c>AuFocus</c>.</summary>
    public class AuFocus
    {
        /// <summary>Java ctor <c>AuFocus(Component target)</c>.</summary>
        public AuFocus(object? target)
        {
            Target = target;
        }

        /// <summary>The focused component.</summary>
        public object? Target { get; }
    }
}

namespace org.zkoss.zk.fn
{
    /// <summary>Minimal stand-in for the ZK function helper <c>ZkFns</c>: <c>outLocaleJavaScript()</c>.</summary>
    public static class ZkFns
    {
        /// <summary>Java <c>ZkFns.outLocaleJavaScript()</c>: the client-side locale JavaScript (the ZK client is not
        /// ported; returns an empty script text and can be overridden by the host layer through
        /// <see cref="LocaleJavaScript"/>).</summary>
        public static string outLocaleJavaScript() => LocaleJavaScript ?? string.Empty;

        /// <summary>The locale JavaScript text returned by <see cref="outLocaleJavaScript"/> (host hook; default
        /// empty).</summary>
        public static string? LocaleJavaScript { get; set; }
    }
}

namespace org.zkoss.util
{
    /// <summary>Minimal stand-in for the ZK locale helper <c>Locales</c>: the thread-local locale.</summary>
    public static class Locales
    {
        private static readonly ThreadLocal<CultureInfo?> current = new();

        /// <summary>Java <c>Locales.setThreadLocal(Locale locale)</c>.</summary>
        public static void setThreadLocal(CultureInfo? locale) => current.Value = locale;

        /// <summary>Java <c>Locales.getCurrent()</c>: the thread-local locale (null when not set).</summary>
        public static CultureInfo? getCurrent() => current.Value;
    }
}

namespace org.zkoss.lang
{
    /// <summary>Minimal stand-in for the ZK string helper <c>Strings</c> (isEmpty/escape) used by the ported classes.
    /// </summary>
    public static class Strings
    {
        /// <summary>Java <c>Strings.isEmpty(String s)</c>: null or empty.</summary>
        public static bool isEmpty(string? s) => string.IsNullOrEmpty(s);

        /// <summary>Java <c>Strings.escape(String s, String chars)</c>: prefixes every character contained in
        /// <paramref name="chars"/> with a backslash.</summary>
        public static string escape(string? s, string? chars)
        {
            if (s is null)
            {
                return string.Empty;
            }

            if (string.IsNullOrEmpty(chars))
            {
                return s;
            }

            var sb = new System.Text.StringBuilder(s.Length);
            foreach (var ch in s)
            {
                if (chars!.IndexOf(ch) >= 0)
                {
                    sb.Append('\\');
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }
    }
}
