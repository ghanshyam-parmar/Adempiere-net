using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Web Session Context Value Object.
/// Port of <c>org.compiere.util.WebSessionCtx</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>SimpleDateFormat</c>/<c>DecimalFormat</c> → the ported
/// <see cref="Compiere.Util.SimpleDateFormat"/>/<see cref="Compiere.Util.DecimalFormat"/>; <c>IllegalStateException</c>
/// → <see cref="InvalidOperationException"/>.
/// <para>
/// Substitutions for the absent servlet API (deliberately not invented):
/// <list type="bullet">
/// <item><c>javax.servlet.http.HttpSession</c> → the <see cref="IDictionary{TKey,TValue}"/> session map that the caller
/// owns. The <c>Get</c> factories store the context under <see cref="NAME"/> and the JSP view under <c>"ctx"</c>, exactly
/// as Java calls <c>session.setAttribute(...)</c>. Java can also create a session
/// (<c>request.getSession(true)</c>); a dictionary cannot, so a null session map yields <see langword="null"/> — the same
/// result as Java's <c>if (session == null) return null;</c>.</item>
/// <item><c>javax.servlet.http.HttpServletRequest</c> → the data the class actually reads, passed as parameters:
/// <c>getContextPath()</c> → <paramref name="contextPath"/>, <c>getServerName()</c> → <paramref name="serverName"/>,
/// <c>getLocale()</c> → <see cref="CultureInfo"/>, <c>WebUtil.getParameter(request, Env.LANGUAGE)</c> →
/// <paramref name="adLanguageParameter"/>, <c>WebUtil.getCookieProprties(request)</c> →
/// <paramref name="cookieProperties"/>, and the servlet-context init parameters (<c>getServletContext()</c> +
/// <c>getInitParameterNames()</c>) → <paramref name="initParameters"/>.</item>
/// <item><c>getRemoteAddr()</c> only appears in the constructor's log line and is omitted (it is a request property,
/// not session state).</item>
/// <item><c>MStore</c> → <see cref="X_W_Store"/>, loaded through <see cref="Query"/>: <c>MStore.get(ctx, W_Store_ID)</c>
/// and <c>MStore.get(ctx, contextPath)</c> are reproduced by <see cref="GetWStore(IDictionary{string,object}, int)"/> and
/// <see cref="GetWStore(IDictionary{string,object}, string)"/> with the same <c>W_Store_ID</c>/<c>WebContext</c> lookups
/// (no cache, because the cache lived in <c>MStore</c>). All columns read by Java are generated properties of
/// <see cref="X_W_Store"/>.</item>
/// <item><c>Env.verifyLanguage(ctx, language)</c> is not ported (it only validates the language against
/// <c>AD_Language</c>, the same gap <c>MClient.GetLanguage</c> documents); the language is still written to the context
/// and to the cookie properties as Java does after that call.</item>
/// <item>The ported <see cref="Env"/> has no <c>setContext</c>; <see cref="SetContext"/> reproduces the Java overloads at
/// the end of this class (the same temporary pattern as <c>LayoutEngine</c>).</item>
/// <item><c>implements Serializable</c>/<c>serialVersionUID</c> are omitted: binary serialization is not used and the
/// session map is the serialization boundary.</item>
/// </list>
/// </para>
/// </remarks>
public class WebSessionCtx
{
    /// <summary>Sessition Attribute Name.</summary>
    public const string NAME = "WebSessionCtx";

    /// <summary>Context.</summary>
    public const string CTX_SERVER_CONTEXT = "context";

    /// <summary>Dodument Directory.</summary>
    public const string CTX_DOCUMENT_DIR = "documentDir";

    /// <summary>Header (Error) Message.</summary>
    public const string HDR_MESSAGE = "hdrMessage";

    /// <summary>Header Info Message.</summary>
    public const string HDR_INFO = "hdrInfo";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebSessionCtx));

    /// <summary>Cache 60 minutes.</summary>
    private static readonly CCache<int, IDictionary<string, object?>> s_cacheCtx = new("WebSessionCtx", 30, 60);

    /// <summary>Static counter.</summary>
    public static int s_counter = 0;

    /// <summary>Instance Counter.</summary>
    public int counter = ++s_counter;

    /// <summary>Session Context.</summary>
    public IDictionary<string, object?> ctx;

    /// <summary>Session Language.</summary>
    public Language? language = null;

    /// <summary>Localized Date format.</summary>
    public SimpleDateFormat? dateFormat = null;

    /// <summary>Localized Timestamp format.</summary>
    public SimpleDateFormat? dateTimeFormat = null;

    /// <summary>Localized Amount format.</summary>
    public DecimalFormat? amountFormat = null;

    /// <summary>Localized Integer format.</summary>
    public DecimalFormat? integerFormat = null;

    /// <summary>Localized Number format.</summary>
    public DecimalFormat? numberFormat = null;

    /// <summary>Localized Quantity format.</summary>
    public DecimalFormat? quantityFormat = null;

    /// <summary>Login Info.</summary>
    public string loginInfo = "";

    /// <summary>Web Store (Java's <c>MStore</c>, substituted by the generated <see cref="X_W_Store"/>).</summary>
    public X_W_Store? wstore = null;

    /// <summary>
    /// Get/create Web Session Context.
    /// </summary>
    /// <param name="session">Session map (Java's <c>HttpSession</c>).</param>
    /// <param name="wStoreId">Web Store ID.</param>
    /// <param name="contextPath">Request context path.</param>
    /// <param name="serverName">Request server name.</param>
    /// <param name="initParameters">Servlet context init parameters.</param>
    /// <param name="locale">Request locale.</param>
    /// <param name="cookieProperties">Cookie properties (Java's <c>WebUtil.getCookieProprties(request)</c>).</param>
    /// <param name="adLanguageParameter">The AD_Language request parameter.</param>
    /// <returns>Context or <see langword="null"/> when the session map is null.</returns>
    public static WebSessionCtx? Get(IDictionary<string, object?>? session, int wStoreId,
        string? contextPath = null, string? serverName = null, IDictionary<string, string>? initParameters = null,
        CultureInfo? locale = null, IDictionary<string, string>? cookieProperties = null,
        string? adLanguageParameter = null)
    {
        if (session is null)
        {
            return null;
        }

        var existing = (WebSessionCtx?)null;
        if (session.TryGetValue(NAME, out var attribute))
        {
            existing = attribute as WebSessionCtx;
        }

        //	Create New
        if (existing is null)
        {
            existing = new WebSessionCtx(session, contextPath, serverName, initParameters, locale, cookieProperties,
                adLanguageParameter, wStoreId);
            session[NAME] = existing;
        }

        return existing;
    }	//	get

    /// <summary>
    /// Get/create Web Session Context.
    /// </summary>
    /// <param name="session">Session map (Java's <c>HttpSession</c>).</param>
    /// <param name="contextPath">Request context path.</param>
    /// <param name="serverName">Request server name.</param>
    /// <param name="initParameters">Servlet context init parameters.</param>
    /// <param name="locale">Request locale.</param>
    /// <param name="cookieProperties">Cookie properties (Java's <c>WebUtil.getCookieProprties(request)</c>).</param>
    /// <param name="adLanguageParameter">The AD_Language request parameter.</param>
    /// <returns>Context or <see langword="null"/> when the session map is null.</returns>
    public static WebSessionCtx? Get(IDictionary<string, object?>? session,
        string? contextPath = null, string? serverName = null, IDictionary<string, string>? initParameters = null,
        CultureInfo? locale = null, IDictionary<string, string>? cookieProperties = null,
        string? adLanguageParameter = null)
    {
        if (session is null)
        {
            return null;
        }

        var existing = (WebSessionCtx?)null;
        if (session.TryGetValue(NAME, out var attribute))
        {
            existing = attribute as WebSessionCtx;
        }

        //	Create New
        if (existing is null)
        {
            existing = new WebSessionCtx(session, contextPath, serverName, initParameters, locale, cookieProperties,
                adLanguageParameter, wStoreId: null);
            session[NAME] = existing;
        }

        existing.SetLanguage(adLanguageParameter, cookieProperties, locale);
        return existing;
    }	//	get

    /// <summary>
    /// Web Session Context.
    /// </summary>
    /// <param name="session">Session map (Java's <c>HttpSession</c>).</param>
    /// <param name="contextPath">Request context path.</param>
    /// <param name="serverName">Request server name.</param>
    /// <param name="initParameters">Servlet context init parameters.</param>
    /// <param name="locale">Request locale.</param>
    /// <param name="cookieProperties">Cookie properties.</param>
    /// <param name="adLanguageParameter">The AD_Language request parameter.</param>
    /// <param name="wStoreId">Web Store ID, or <see langword="null"/> to resolve the store from the context path.</param>
    private WebSessionCtx(IDictionary<string, object?> session, string? contextPath, string? serverName,
        IDictionary<string, string>? initParameters, CultureInfo? locale, IDictionary<string, string>? cookieProperties,
        string? adLanguageParameter, int? wStoreId)
    {
        //	Java logs request.getContextPath() + " (" + request.getRemoteAddr() + " - " + request.getLocale() + ") #" +
        //	counter; the remote address is a request property and is omitted (see the type remarks).
        Log.Info(contextPath + " (" + locale + ") #" + counter);
        ctx = new Dictionary<string, object?>(StringComparer.Ordinal);
        SetLanguage(adLanguageParameter, cookieProperties, locale);

        //	Add Servlet Init Parameters (webStore/src/web/WEB-INF/web.xml)
        if (initParameters is not null)
        {
            foreach (var (key, value) in initParameters)
            {
                //	Java: ctx.setProperty(key, value)
                if (string.IsNullOrEmpty(value))
                {
                    ctx.Remove(key);
                }
                else
                {
                    ctx[key] = value;
                }

                Log.Config(key + "=" + value);
            }
        }

        if (wStoreId is int storeId)
        {
            SetWStore(storeId);
        }
        else
        {
            SetWStore(contextPath);
        }

        ctx = GetDefaults();

        //	ServerContext	- dev2/wstore
        ctx[CTX_SERVER_CONTEXT] = serverName + contextPath;
        //	Make Context directly availabe to jsp's
        session["ctx"] = ctx;
        //
        Log.Fine("#" + ctx.Count);
    }	//	WebSessionCtx

    /// <summary>
    /// Set Web Store.
    /// </summary>
    /// <param name="contextPath">Web server context path.</param>
    private void SetWStore(string? contextPath)
    {
        //	get from context
        var wStoreId = Env.GetContextAsInt(ctx, "W_Store_ID");
        if (wStoreId != 0)
        {
            wstore = GetWStore(ctx, wStoreId);
            if (wstore is not null && wstore.W_Store_ID != 0)
            {
                Log.Info("From web.xml - " + wstore);
                return;
            }
        }

        if (string.Equals("/adempiere", contextPath, StringComparison.Ordinal))	//	HTML UI
        {
            return;
        }

        // Modifications for POSterita
        if (wstore is null)
        {
            wstore = GetWStore(ctx, contextPath);
        }
        // End Modifications for Posterita 

        if (wstore is null)
        {
            throw new InvalidOperationException("No Web Store found - " + contextPath);
        }
    }	//	setWStore

    /// <summary>
    /// Set Web Store.
    /// </summary>
    /// <param name="wStoreId">Web Store ID.</param>
    public void SetWStore(int wStoreId)
    {
        //	get from context
        if (wStoreId != 0)
        {
            wstore = GetWStore(ctx, wStoreId);
            if (wstore is not null && wstore.W_Store_ID != 0)
            {
                Log.Info("From web.xml - " + wstore);
                return;
            }
        }

        if (wstore is null)
        {
            throw new InvalidOperationException("No Web Store found - ID: " + wStoreId);
        }
    }	//	setWStore

    /// <summary>
    /// Get Web Store Defaults.
    /// </summary>
    /// <returns>Context.</returns>
    private IDictionary<string, object?> GetDefaults()
    {
        //	No Web Store
        if (wstore is null)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        //
        var key = wstore.W_Store_ID;
        var newCtx = s_cacheCtx.Get(key);

        /**	Create New Context		*/
        if (newCtx is null)
        {
            Log.Info(wstore.WebContext ?? "");
            newCtx = new Dictionary<string, object?>(StringComparer.Ordinal);
            //	copy explicitly
            foreach (var (pKey, value) in ctx)
            {
                newCtx[pKey] = value;
            }

            SetContext(newCtx, "#AD_Client_ID", wstore.AD_Client_ID);
            SetContext(newCtx, "#AD_Org_ID", wstore.AD_Org_ID);
            //
            SetContext(newCtx, "#SalesRep_ID", wstore.SalesRep_ID);
            SetContext(newCtx, "#M_PriceList_ID", wstore.M_PriceList_ID);
            SetContext(newCtx, "#M_Warehouse_ID", wstore.M_Warehouse_ID);
            //
            var s = wstore.WebParam1;
            SetContext(newCtx, "webParam1", s ?? "");
            s = wstore.WebParam2;
            SetContext(newCtx, "webParam2", s ?? "");
            s = wstore.WebParam3;
            SetContext(newCtx, "webParam3", s ?? "");
            s = wstore.WebParam4;
            SetContext(newCtx, "webParam4", s ?? "");
            s = wstore.WebParam5;
            SetContext(newCtx, "webParam5", s ?? "");
            s = wstore.WebParam6;
            SetContext(newCtx, "webParam6", s ?? "");
            s = wstore.Stylesheet;
            if (s is null)
            {
                s = "standard";
            }
            else
            {
                var index = s.LastIndexOf('.');
                if (index != -1)
                {
                    s = s[..index];
                }
            }

            SetContext(newCtx, "Stylesheet", s);
            //
            s = wstore.WebInfo;
            if (s is not null && s.Length > 0)
            {
                SetContext(newCtx, HDR_INFO, s);
            }

            //	Payment Term
            SetContext(newCtx, "#M_PriceList_ID", wstore.M_PriceList_ID);

            //	Default User - SalesRep
            if (Env.GetContextAsInt(newCtx, "#AD_User_ID") == 0)
            {
                SetContext(newCtx, "#AD_User_ID", wstore.SalesRep_ID);
            }

            //	Default Role for access
            if (Env.GetContextAsInt(newCtx, "#AD_Role_ID") == 0)
            {
                //	HARDCODED - System
                SetContext(newCtx, "#AD_Role_ID", 0);
            }

            //	Client
            var client = MClient.Get(newCtx, wstore.AD_Client_ID);
            //	Name,Description, SMTPHost,RequestEMail,RequestUser, RequestUserPw
            SetContext(newCtx, "name", client.Name);
            SetContext(newCtx, "description", client.Description);

            //	AD_Language
            if (!newCtx.ContainsKey("#AD_Language") && client.GetAD_Language() is not null)
            {
                SetContext(newCtx, "#AD_Language", client.GetAD_Language());
            }

            //	DocumentDir
            var docDir = client.DocumentDir;
            SetContext(newCtx, CTX_DOCUMENT_DIR, docDir ?? "");

            //	Default Language
            if (!newCtx.ContainsKey("#AD_Language"))
            {
                SetContext(newCtx, "#AD_Language", "en_US");
            }

            //	Save Context - Key is AD_Client_ID
            s_cacheCtx.Put(key, newCtx);
        }

        //	return new Properties (pp);	seems not to work with JSP
        foreach (var (pKey, value) in newCtx)
        {
            ctx[pKey] = value;
        }

        return ctx;
    }	//	getDefaults

    /// <summary>
    /// Set Language from request or session in.
    /// <para>
    /// - Properties - Cookie - Session
    /// </para>
    /// </summary>
    /// <param name="adLanguageParameter">The AD_Language request parameter (Java: <c>WebUtil.getParameter</c>).</param>
    /// <param name="cookieProperties">Cookie properties (Java: <c>WebUtil.getCookieProprties(request)</c>).</param>
    /// <param name="locale">Request locale.</param>
    private void SetLanguage(string? adLanguageParameter, IDictionary<string, string>? cookieProperties, CultureInfo? locale)
    {
        //  Get Cookie
        var cProp = cookieProperties;

        //  Get/set Parameter:      Language
        var adLanguage = adLanguageParameter;
        if (adLanguage is null)
        {
            //  Check Cookie
            if (cProp is not null && cProp.TryGetValue(Env.LANGUAGE, out var cookieLanguage))
            {
                adLanguage = cookieLanguage;
            }

            if (adLanguage is null)
            {
                //  Check Request Locale
                adLanguage = Language.GetAD_Language(locale);
            }
        }

        if (adLanguage is not null)
        {
            var lang = Language.GetLanguage(adLanguage);
            //	GAP: Env.verifyLanguage(ctx, lang) is not ported (see the type remarks).
            SetContext(ctx, Env.LANGUAGE, lang.GetAD_Language());
            Msg.GetMsg(ctx, "0");
            if (cProp is not null)
            {
                cProp[Env.LANGUAGE] = lang.GetAD_Language();
            }

            SetLanguage(lang);
        }
        else if (language is null)	//	set base language
        {
            SetLanguage(Language.GetBaseLanguage());
        }
    }	//	setLanguage

    /// <summary>
    /// Set Language and init formats.
    /// </summary>
    /// <param name="lang">Language.</param>
    private void SetLanguage(Language lang)
    {
        language = lang;
        //
        dateFormat = DisplayType.GetDateFormat(DisplayType.Date, language);
        dateTimeFormat = DisplayType.GetDateFormat(DisplayType.DateTime, language);
        //
        amountFormat = DisplayType.GetNumberFormat(DisplayType.Amount, language);
        integerFormat = DisplayType.GetNumberFormat(DisplayType.Integer, language);
        numberFormat = DisplayType.GetNumberFormat(DisplayType.Number, language);
        quantityFormat = DisplayType.GetNumberFormat(DisplayType.Quantity, language);
    }	//	setLanguage

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Session + count.</returns>
    public override string ToString()
    {
        return "WSessionCtx#" + counter;
    }	//	toString

    /**************************************************************************
     * 	Helper reproductions of the unported Env.setContext and MStore.get
     *************************************************************************/

    /// <summary>Set a context value (Java <c>Env.setContext(Properties, String, String)</c>).</summary>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, string? value)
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
    }   //	setContext

    /// <summary>Set a context value from an <see cref="int"/> (Java <c>Env.setContext(Properties, String, int)</c>).</summary>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, int value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        ctx[context] = value.ToString(CultureInfo.InvariantCulture);
    }   //	setContext

    /// <summary>
    /// Reproduction of <c>MStore.get(ctx, W_Store_ID)</c> (the <c>MStore</c> model is not ported).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="wStoreId">Web Store ID.</param>
    /// <returns>The store row, or <see langword="null"/> when it does not exist.</returns>
    private static X_W_Store? GetWStore(IDictionary<string, object?> ctx, int wStoreId)
    {
        return new Query(ctx, X_W_Store.Table_Name, "W_Store_ID = ?", null)
            .SetParameters(wStoreId)
            .First<X_W_Store>();
    }	//	get

    /// <summary>
    /// Reproduction of <c>MStore.get(ctx, contextPath)</c> (the <c>MStore</c> model is not ported).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="contextPath">Web server context path.</param>
    /// <returns>The store row, or <see langword="null"/> when it does not exist.</returns>
    private static X_W_Store? GetWStore(IDictionary<string, object?> ctx, string? contextPath)
    {
        if (contextPath is null)
        {
            return null;
        }

        return new Query(ctx, X_W_Store.Table_Name, "WebContext=?", null)
            .SetParameters(contextPath)
            .First<X_W_Store>();
    }	//	get
}	//	WSessionCtx
