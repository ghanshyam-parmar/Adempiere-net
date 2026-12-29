namespace Compiere.Util;

/// <summary>
/// The ADempiere context and the context/language helpers that <see cref="Language"/> and <see cref="Msg"/> need.
/// Partial port of <c>org.compiere.util.Env</c>.
/// </summary>
/// <remarks>
/// The remaining ~1,700 lines of the Java class resolve roles, clients, users, lookups and window/tab context and
/// therefore depend on <c>org.compiere.model</c>, which is a later slice.
/// <para>
/// Java keeps the context in a <c>java.util.Properties</c>; the port keeps an
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to <see cref="object"/>, stored per async flow
/// (<see cref="AsyncLocal{T}"/>) so that concurrent transactions cannot see each other's context.
/// </para>
/// <para>
/// Deviation: <see cref="GetLanguage"/> implements Java's AD_Language branch but not its
/// <c>getPreference(ctx, 0, "Language", false)</c> fallback, which needs an <c>AD_Preference</c> query. When no
/// AD_Language is set the method returns the base language, which is what Java returns when no preference exists.
/// </para>
/// </remarks>
public static class Env
{
    /// <summary>System line separator (Java's <c>Env.NL</c>).</summary>
    public static readonly string NL = Environment.NewLine;

    /// <summary>Context key of the language (Java's <c>Env.LANGUAGE</c>).</summary>
    public const string LANGUAGE = "#AD_Language";

    /// <summary>Context key of the user (Java's <c>Env.AD_USER_ID</c>).</summary>
    public const string AD_USER_ID = "#AD_User_ID";

    /// <summary>Context key of the organization (Java's <c>Env.AD_ORG_ID</c>).</summary>
    public const string AD_ORG_ID = "#AD_Org_ID";

    /// <summary>Context key of the client (Java's <c>Env.AD_CLIENT_ID</c>).</summary>
    public const string AD_CLIENT_ID = "#AD_Client_ID";

    private static readonly AsyncLocal<IDictionary<string, object?>?> Current = new();

    /// <summary>Logger (Java <c>static CLogger s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(Env));

    /// <summary>Returns the context of the current async flow, creating it on first use.</summary>
    public static IDictionary<string, object?> GetCtx()
        => Current.Value ??= new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Replaces the context of the current async flow.</summary>
    public static void SetCtx(IDictionary<string, object?>? context) => Current.Value = context;

    /// <summary>Discards the context of the current async flow (used between tests).</summary>
    public static void ResetCtx() => Current.Value = null;

    /// <summary>Returns the global context value, or <c>""</c> (Java's <c>getContext(ctx, context)</c>).</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, string? context)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        return ctx.TryGetValue(context, out var value) ? value?.ToString() ?? "" : "";
    }

    /// <summary>Returns a window context value, falling back to the <c>#</c>-prefixed global value.</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, bool onlyWindow)
    {
        if (ctx is null)
        {
            throw new ArgumentException("No Ctx");
        }

        if (context is null)
        {
            throw new ArgumentException("Require Context");
        }

        if (ctx.TryGetValue(windowNo + "|" + context, out var value) && value is not null)
        {
            return value.ToString() ?? "";
        }

        // Explicit base values.
        if (context.StartsWith('#') || context.StartsWith('$'))
        {
            return GetContext(ctx, context);
        }

        if (onlyWindow)
        {
            return "";
        }

        return GetContext(ctx, "#" + context);
    }

    /// <summary>Returns a window context value.</summary>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, string? context)
        => GetContext(ctx, windowNo, context, onlyWindow: false);

    /// <summary>Tab number used for the information window (Java <c>Env.TAB_INFO</c>).</summary>
    public const int TAB_INFO = 1113;

    /// <summary>
    /// Returns a window/tab context value, falling back to the window and then the global value (Java
    /// <c>getContext(ctx, WindowNo, TabNo, context)</c>).
    /// </summary>
    /// <remarks>
    /// Java reads <c>WindowNo|TabNo|context</c>, and for <see cref="TAB_INFO"/> returns only that tab value (BF [ 2017987 ]);
    /// otherwise a missing tab value falls through to the window context with the global fallback enabled. The three
    /// overloads below reproduce that chain.
    /// </remarks>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tabNo">the tab number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or an empty string.</returns>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context)
        => GetContext(ctx, windowNo, tabNo, context, onlyTab: false);

    /// <summary>Window/tab context value, optionally without the window fallback (Java's <c>onlyTab</c> overload).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tabNo">the tab number.</param>
    /// <param name="context">the context key.</param>
    /// <param name="onlyTab">whether the window value is skipped.</param>
    /// <returns>the value, or an empty string.</returns>
    public static string GetContext(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context, bool onlyTab)
        => GetContext(ctx, windowNo, tabNo, context, onlyTab, onlyWindow: onlyTab);

    /// <summary>Window/tab context value with explicit tab and global fallbacks (Java's three-flag overload).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tabNo">the tab number.</param>
    /// <param name="context">the context key.</param>
    /// <param name="onlyTab">whether the window value is skipped.</param>
    /// <param name="onlyWindow">whether the global value is skipped.</param>
    /// <returns>the value, or an empty string.</returns>
    public static string GetContext(
        IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context, bool onlyTab, bool onlyWindow)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        var key = windowNo + "|" + tabNo + "|" + context;
        ctx.TryGetValue(key, out var value);
        var s = value?.ToString();

        //	If TAB_INFO, do not check window and global context - teo_sarca BF [ 2017987 ].
        if (TAB_INFO == tabNo)
        {
            return s ?? string.Empty;
        }

        if (s is null && !onlyTab)
        {
            return GetContext(ctx, windowNo, context, onlyWindow);
        }

        return s ?? string.Empty;
    }

    /// <summary>Returns the AD_Language of <paramref name="ctx"/>, or the base language.</summary>
    public static string GetAD_Language(IDictionary<string, object?>? ctx)
    {
        if (ctx is not null)
        {
            var lang = GetContext(ctx, LANGUAGE);
            if (!string.IsNullOrEmpty(lang))
            {
                return lang;
            }
        }

        return Language.GetBaseAD_Language();
    }

    /// <summary>Returns the language of <paramref name="ctx"/>, or the base language.</summary>
    public static Language GetLanguage(IDictionary<string, object?>? ctx)
    {
        if (ctx is not null)
        {
            var lang = GetAD_Language(ctx);
            if (!string.IsNullOrEmpty(lang))
            {
                return Language.GetLanguage(lang);
            }
        }

        return Language.GetBaseLanguage();
    }

    /// <summary>Returns whether the context is a sales-order transaction (default <see langword="true"/>).</summary>
    public static bool IsSOTrx(IDictionary<string, object?>? ctx)
    {
        var value = GetContext(ctx, "IsSOTrx");
        return value != "N";
    }

    /// <summary>Returns whether the window context is a sales-order transaction (Java
    /// <c>isSOTrx(Properties ctx, int windowNo)</c>: "Y" equals the window's IsSOTrx).</summary>
    public static bool IsSOTrx(IDictionary<string, object?>? ctx, int windowNo)
    {
        var value = GetContext(ctx, windowNo, "IsSOTrx");
        return value == "Y";
    }

    /// <summary>Returns whether <paramref name="adLanguage"/> is the base language.</summary>
    /// <remarks>
    /// The Java table-name parameter is ignored, exactly as in the Java implementation, whose body is commented out
    /// and simply delegates to <c>Language.isBaseLanguage</c>.
    /// </remarks>
    public static bool IsBaseLanguage(string? adLanguage, string? tableName)
        => Language.IsBaseLanguage(adLanguage);

    /// <summary>Returns whether <paramref name="language"/> is the base language.</summary>
    public static bool IsBaseLanguage(Language language, string? tableName)
    {
        ArgumentNullException.ThrowIfNull(language);
        return language.IsBaseLanguage();
    }

    /// <summary>Returns whether <paramref name="ctx"/> uses the base language for <paramref name="tableName"/>.</summary>
    public static bool IsBaseLanguage(IDictionary<string, object?>? ctx, string? tableName)
        => Language.IsBaseLanguage(GetAD_Language(ctx));

    /// <summary>
    /// Verifies that the selected language is supported by the system and replaces it with a supported one when it is not
    /// (Java <c>verifyLanguage(Properties, Language)</c>).
    /// </summary>
    /// <remarks>
    /// Java's body is reproduced in order: the base language and a disconnected database return immediately, the
    /// system/base languages are read from <c>AD_Language</c>, an exact match is accepted, an empty list falls back to
    /// the base language, a two-letter prefix match selects that variant, and anything else falls back to the base
    /// language. The <paramref name="language"/> object is mutated (Java <c>language.setAD_Language</c>), so the caller
    /// must put the resulting AD_Language into the context afterwards — <c>ALogin.connectionOK</c> does exactly that.
    /// This is what makes a login in an untranslated language fall back to the base language instead of opening windows
    /// that have no <c>_vt</c> row (the <c>AD_Window_vt</c> query only returns translated rows).
    /// </remarks>
    /// <param name="ctx">the login context (Java passes it; the body does not read it).</param>
    /// <param name="language">the language to verify; it is updated when unsupported.</param>
    public static void VerifyLanguage(IDictionary<string, object?>? ctx, Language language)
    {
        ArgumentNullException.ThrowIfNull(language);
        if (language.IsBaseLanguage())
        {
            return;
        }

        if (!DB.IsConnected())
        {
            return;
        }

        var isSystemLanguage = false;
        var adLanguages = new List<string>();
        const string sql = "SELECT AD_Language FROM AD_Language WHERE (isBaseLanguage = 'Y' OR isSystemLanguage = 'Y' ) AND (IsActive = 'Y')";
        try
        {
            using var pstmt = DB.PrepareStatement(sql);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var adLanguage = rs.GetString(0);
                if (string.Equals(adLanguage, language.GetAD_Language(), StringComparison.Ordinal))
                {
                    isSystemLanguage = true;
                    break;
                }

                adLanguages.Add(adLanguage);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //	Found it
        if (isSystemLanguage)
        {
            return;
        }

        //	No Language - set to System
        if (adLanguages.Count == 0)
        {
            s_log.Warning("NO System Language - Set to Base " + Language.GetBaseAD_Language());
            language.SetAD_Language(Language.GetBaseAD_Language());
            return;
        }

        var langCompare = language.GetAD_Language()[..2];
        foreach (var adLanguage in adLanguages)
        {
            //	Java compares the first two characters (en_US -> en).
            if (adLanguage[..2] == langCompare)
            {
                s_log.Fine("Found similar Language " + adLanguage);
                language.SetAD_Language(adLanguage);
                return;
            }
        }

        s_log.Warning("Not System Language=" + language + " - Set to Base Language " + Language.GetBaseAD_Language());
        language.SetAD_Language(Language.GetBaseAD_Language());
    }

    /// <summary>Returns the global context value as an integer, or 0.</summary>
    public static int GetContextAsInt(IDictionary<string, object?>? ctx, string? context)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        var s = GetContext(ctx, context);
        if (s.Length == 0)
        {
            s = GetContext(ctx, 0, context, onlyWindow: false); // search 0 and defaults
        }

        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException ex)
        {
            CLogger.GetCLogger("Compiere.Util.Env").Log(
                LogLevel.Severe, "(" + context + ") = " + s, ex);
        }

        return 0;
    }

    /// <summary>
    /// Returns a window context value as an integer, or 0 (Java <c>getContextAsInt(ctx, WindowNo, context)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when it is absent or not a number.</returns>
    public static int GetContextAsInt(IDictionary<string, object?>? ctx, int windowNo, string? context)
        => GetContextAsInt(ctx, windowNo, context, onlyWindow: false);

    /// <summary>
    /// Returns a window context value as an integer, or 0 (Java
    /// <c>getContextAsInt(ctx, WindowNo, context, onlyWindow)</c>).
    /// </summary>
    /// <remarks>
    /// Java reads through <c>getContext(ctx, WindowNo, context, onlyWindow)</c>, returns 0 for an empty value and logs a
    /// severe error (returning 0) when the value is not a number; the port keeps that order and log.
    /// </remarks>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <param name="onlyWindow">whether only the window value is used (no defaults).</param>
    /// <returns>the value, or 0 when it is absent or not a number.</returns>
    public static int GetContextAsInt(IDictionary<string, object?>? ctx, int windowNo, string? context, bool onlyWindow)
    {
        var s = GetContext(ctx, windowNo, context, onlyWindow);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            s_log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

    /// <summary>
    /// Returns a window/tab context value as an integer, or 0 (Java <c>getContextAsInt(ctx, WindowNo, TabNo, context)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="tabNo">the tab number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0 when it is absent or not a number.</returns>
    public static int GetContextAsInt(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context)
    {
        var s = GetContext(ctx, windowNo, tabNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            s_log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

    /// <summary>
    /// Returns a context value as a date, or today when the value is missing (Java <c>getContextAsDate(ctx, context)</c>).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the parsed date, today when the value is empty, or <see langword="null"/> when it cannot be parsed.</returns>
    public static DateTime? GetContextAsDate(IDictionary<string, object?>? ctx, string? context)
        => GetContextAsDate(ctx, 0, context);

    /// <summary>
    /// Returns a window context value as a date (Java <c>getContextAsDate(ctx, WindowNo, context)</c>).
    /// </summary>
    /// <remarks>
    /// Java reads the context value, logs a severe error and returns today's timestamp when it is empty, parses it with
    /// <c>DisplayType.getTimestampFormat_Default()</c>, and prints the parse exception and returns <c>null</c> when the
    /// text does not match (the KTU/BUG:3075946 Thai-date branch is kept as the default-format parse).
    /// </remarks>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the parsed date, today when the value is empty, or <see langword="null"/> when it cannot be parsed.</returns>
    public static DateTime? GetContextAsDate(IDictionary<string, object?>? ctx, int windowNo, string? context)
    {
        if (ctx is null || context is null)
        {
            throw new ArgumentException("Require Context");
        }

        var s = GetContext(ctx, windowNo, context, onlyWindow: false);
        //	JDBC format YYYY-MM-DD example 2000-09-11 00:00:00.0
        if (string.IsNullOrEmpty(s))
        {
            s_log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        try
        {
            return DisplayType.GetTimestampFormat_Default().Parse(s);
        }
        catch (FormatException e)
        {
            Console.Error.WriteLine(e);
            return null;
        }
    }

    /// <summary>Returns the login client ID.</summary>
    public static int GetAD_Client_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_CLIENT_ID);

    /// <summary>Returns the login organization ID.</summary>
    public static int GetAD_Org_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_ORG_ID);

    /// <summary>Returns the login user ID.</summary>
    public static int GetAD_User_ID(IDictionary<string, object?>? ctx) => GetContextAsInt(ctx, AD_USER_ID);

    /// <summary>The current role id from the context (Java's <c>Env.getAD_Role_ID(ctx)</c>).</summary>
    public static int GetAD_Role_ID(IDictionary<string, object?> ctx) => GetContextAsInt(ctx, "#AD_Role_ID");

    /// <summary>
    /// Window numbers handed out to frames/containers (Java <c>Env.s_windows</c>).
    /// </summary>
    /// <remarks>
    /// Java kept this list in a static field, which is safe for one desktop process but wrong for a multi-user host: a web
    /// server (Blazor circuit, ASP.NET request) runs many concurrent sessions in one process, so a shared list would hand the
    /// same window numbers to different users and grow without bound. The list is therefore kept per async flow
    /// (<see cref="AsyncLocal{T}"/>), exactly like <see cref="GetCtx"/> — a desktop process has one flow and therefore the Java
    /// behaviour, while a web host gets one registry per session/request.
    /// </remarks>
    private static readonly AsyncLocal<List<object?>?> Windows = new();

    /// <summary>The window-number registry of the current async flow (created on first use).</summary>
    private static List<object?> WindowsForFlow => Windows.Value ??= [];

    /// <summary>
    /// Creates and registers a window number for a container (Java <c>Env.createWindowNo(Container)</c>): the new number is
    /// the current count, so numbers are never reused while the application lives.
    /// </summary>
    /// <param name="owner">the window/container that owns the number.</param>
    /// <returns>the window number used for context keys.</returns>
    public static int CreateWindowNo(object? owner)
    {
        var windows = WindowsForFlow;
        var retValue = windows.Count;
        windows.Add(owner);
        return retValue;
    }

    /// <summary>Returns the window number registered for a container, or 0 (Java <c>Env.getWindowNo</c>).</summary>
    /// <param name="owner">the container.</param>
    /// <returns>the window number.</returns>
    public static int GetWindowNo(object? owner)
    {
        if (owner is null)
        {
            return 0;
        }

        var index = WindowsForFlow.IndexOf(owner);
        return index < 0 ? 0 : index;
    }

    /// <summary>
    /// Removes the window-number entry of a container (Java <c>Env.clearWinContext</c> drops the reference so the slot can be
    /// set to null).
    /// </summary>
    /// <param name="owner">the container.</param>
    public static void ClearWinContext(object? owner)
    {
        var index = owner is null ? -1 : WindowsForFlow.IndexOf(owner);
        if (index >= 0)
        {
            WindowsForFlow[index] = null;
        }
    }

    /// <summary>Sets a global context value (Java <c>Env.setContext(ctx, context, value)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="context">key.</param>
    /// <param name="value">value; an empty value removes the key, as in Java.</param>
    public static void SetContext(IDictionary<string, object?>? ctx, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(context);
        }
        else
        {
            ctx[context] = value;
        }
    }

    /// <summary>Sets a global context value from an integer (Java <c>Env.setContext(ctx, context, int)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="context">key.</param>
    /// <param name="value">value.</param>
    public static void SetContext(IDictionary<string, object?>? ctx, string? context, int value)
        => SetContext(ctx, context, value == 0 ? "0" : value.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Sets a window context value (Java <c>Env.setContext(ctx, WindowNo, context, value)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="context">key.</param>
    /// <param name="value">value.</param>
    public static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
        => SetContext(ctx, windowNo + "|" + context, value);

    /// <summary>Sets a window context value from an integer.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="context">key.</param>
    /// <param name="value">value.</param>
    public static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, int value)
        => SetContext(ctx, windowNo + "|" + context, value);

    /// <summary>Sets a window/tab context value (Java <c>Env.setContext(ctx, WindowNo, TabNo, Context, Value)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tabNo">tab number.</param>
    /// <param name="context">key.</param>
    /// <param name="value">value.</param>
    public static void SetContext(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context,
        string? value) => SetContext(ctx, windowNo + "|" + tabNo + "|" + context, value);

    /// <summary>
    /// Builds the window header line (Java <c>Env.getHeader(ctx, windowNo)</c>):
    /// "WindowName  DocumentNo  Value  Name  User (Role) @ Client.Org [connection]".
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    /// <returns>the header text.</returns>
    public static string GetHeader(IDictionary<string, object?> ctx, int windowNo)
    {
        var builder = new System.Text.StringBuilder();
        if (windowNo > 0)
        {
            builder.Append(GetContext(ctx, windowNo, "WindowName", false)).Append("  ");
            var documentNo = GetContext(ctx, windowNo, "DocumentNo", false);
            var value = GetContext(ctx, windowNo, "Value", false);
            var name = GetContext(ctx, windowNo, "Name", false);
            if (!string.IsNullOrEmpty(documentNo))
            {
                builder.Append(documentNo).Append("  ");
            }

            if (!string.IsNullOrEmpty(value))
            {
                builder.Append(value).Append("  ");
            }

            if (!string.IsNullOrEmpty(name))
            {
                builder.Append(name).Append("  ");
            }
        }

        builder.Append(GetContext(ctx, "#AD_User_Name")).Append(" (")
            .Append(GetContext(ctx, "#AD_Role_Name")).Append(") @ ")
            .Append(GetContext(ctx, "#AD_Client_Name")).Append('.')
            .Append(GetContext(ctx, "#AD_Org_Name"));
        return builder.ToString();
    }

    /// <summary>Clears every context entry of a window (Java <c>Env.clearWinContext(ctx, WindowNo)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowNo">window number.</param>
    public static void ClearWinContext(IDictionary<string, object?> ctx, int windowNo)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        foreach (var key in ctx.Keys.ToArray())
        {
            if (key is string tag && tag.StartsWith(windowNo + "|", StringComparison.Ordinal))
            {
                ctx.Remove(key);
            }
        }
    }

    /// <summary>Whether the current client is multi-lingual (Java's <c>Env.isMultiLingualDocument</c>).</summary>
    public static bool IsMultiLingualDocument(IDictionary<string, object?>? ctx)
        => Compiere.Model.MClient.Get(ctx ?? GetCtx()).Get_ValueAsString("IsMultiLingualDocument") == "Y";

    /// <summary>Java <c>setAutoCommit(Properties ctx, boolean)</c>: context "AutoCommit" = Y/N.</summary>
    public static void SetAutoCommit(IDictionary<string, object?>? ctx, bool autoCommit)
        => SetContext(ctx, "AutoCommit", Convert(autoCommit));

    /// <summary>Java <c>setAutoNew(Properties ctx, boolean)</c>: context "AutoNew" = Y/N.</summary>
    public static void SetAutoNew(IDictionary<string, object?>? ctx, bool autoNew)
        => SetContext(ctx, "AutoNew", Convert(autoNew));

    /// <summary>Java <c>isAutoCommit(Properties ctx)</c>.</summary>
    public static bool IsAutoCommit(IDictionary<string, object?>? ctx)
        => GetContext(ctx, "AutoCommit") == "Y";

    /// <summary>Java <c>isAutoNew(Properties ctx)</c>.</summary>
    public static bool IsAutoNew(IDictionary<string, object?>? ctx)
        => GetContext(ctx, "AutoNew") == "Y";

    /// <summary>Java <c>convert(boolean)</c>.</summary>
    private static string Convert(bool value) => value ? "Y" : "N";

    /// <summary>
    /// Java <c>parseContext(Properties ctx, int WindowNo, String value, boolean onlyWindow, boolean
    /// ignoreUnparsable)</c>: replaces global or window context <c>@tag@</c> with the actual value. An odd number of
    /// tags is treated as an email-like literal; when <paramref name="ignoreUnparsable"/> is false an unresolved token
    /// returns "".
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="value">the text to parse.</param>
    /// <param name="onlyWindow">when true, no defaults are used.</param>
    /// <param name="ignoreUnparsable">when true, unresolved tokens are dropped instead of failing.</param>
    /// <returns>the parsed text.</returns>
    public static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value,
        bool onlyWindow, bool ignoreUnparsable)
    {
        if (value is null || value.Length == 0)
        {
            return string.Empty;
        }

        //  Odd number of tags - could be an email address.
        var instances = value.Length - value.Replace("@", string.Empty, StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        {
            return value;
        }

        var inStr = value;
        var outStr = new System.Text.StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            _ = outStr.Append(inStr[..i]);          //  up to @
            inStr = inStr[(i + 1)..];               //  from first @

            var j = inStr.IndexOf('@');             //  next @
            if (j < 0)
            {
                GetCLogger().Severe("No second tag: " + inStr);
                return string.Empty;                //  no second tag
            }

            var token = inStr[..j];
            var ctxInfo = GetContext(ctx, windowNo, token, onlyWindow);
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = GetContext(ctx, token);   //  global context
            }

            if (ctxInfo.Length == 0)
            {
                GetCLogger().Config("No Context Win=" + windowNo + " for: " + token);
                if (!ignoreUnparsable)
                {
                    return string.Empty;            //  token not found
                }
            }
            else
            {
                _ = outStr.Append(ctxInfo);         //  replace context with the context value
            }

            inStr = inStr[(j + 1)..];               //  from second @
            i = inStr.IndexOf('@');
        }

        _ = outStr.Append(inStr);                   //  add the rest of the string
        return outStr.ToString();
    }

    /// <summary>Java <c>parseContext(Properties ctx, int WindowNo, String value, boolean onlyWindow)</c>.</summary>
    public static string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value, bool onlyWindow)
        => ParseContext(ctx, windowNo, value, onlyWindow, false);

    /// <summary>The logger used by the parsing helpers.</summary>
    private static CLogger GetCLogger() => CLogger.GetCLogger(typeof(Env));
}
