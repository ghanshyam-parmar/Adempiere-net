using System.Globalization;
using System.Threading;
using Adempiere.Spin.Authentication.Services;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.adempiere.webui.@event;
using org.adempiere.webui.session;
using org.adempiere.webui.theme;
using org.adempiere.webui.util;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;
using ApplicationException = org.adempiere.webui.exception.ApplicationException;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.LoginPanel</c> (574 Java lines): the ZK login panel with the user-id, password
/// and language fields, the remember-me checkbox and forgot-password button, the OpenID authentication links and the
/// remember-me browser-token listener, plus the login validation (<c>validateLogin</c>, database-version check, token
/// password, role lookup, language selection and the "remember me" context flag).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps.</b></para>
/// <list type="bullet">
/// <item>The ZK zhtml widgets (<c>Div</c>, <c>Table</c>, <c>Tr</c>, <c>Td</c>, <c>Image</c>), the zul
/// <c>Toolbarbutton</c> and the resource bundle have no ported counterparts in this assembly:
/// <c>Div</c> is a <see cref="Component.Panel"/>, the table/row/cell/image/toolbarbutton are the
/// <c>LoginTable</c>/<c>LoginTr</c>/<c>LoginTd</c>/<c>LoginImage</c>/<c>LoginToolbarbutton</c> stand-ins below and the
/// bundle is <see cref="LoginPanelRes"/> (the base English ALoginRes strings; translated subclasses are not carried over,
/// so <c>ResourceBundle.getBundle(RESOURCE, loc)</c> re-creates the base bundle as in the Swing <c>ALogin</c> port).</item>
/// <item>ZK client-side calls are not executed. <c>AuFocus</c>/<c>Clients.response</c> becomes the component focus flag
/// (<see cref="Component.Textbox.setFocus"/>) and the Java-script texts returned by <c>BrowserToken.load</c> and
/// <c>getUpdateTimeoutTextScript</c> are collected in <see cref="ClientScripts"/> for the host to evaluate;
/// <c>ZkFns.outLocaleJavaScript()</c> has no counterpart and is omitted.</item>
/// <item>ZK events are passed to <see cref="onEvent"/> as a <see cref="ZkEvent"/> (or directly as the target component /
/// action id string); <c>Window.addEventListener(TokenEvent.ON_USER_TOKEN, ...)</c> is dispatched through the same
/// <see cref="onEvent"/> entry when the event name is <see cref="TokenEvent.ON_USER_TOKEN"/>.</item>
/// <item><c>Executions.getCurrent().getDesktop().getSession().setAttribute("Check_AD_User_ID", ...)</c> is stored in
/// <see cref="SessionAttributes"/> (the ZK session is not ported).</item>
/// <item><c>DB.validateSupportedUUIDFromDB()</c> is a no-op in the ported <see cref="DB"/> and therefore not called;
/// the AD_System version check, the <c>ApplicationException</c> and the <c>WrongValueException</c> flow are kept (the
/// ZK exception is the local stand-in <see cref="WrongValueException"/>).</item>
/// <item><c>Locale.setDefault(loc)</c> / <c>Locales.setThreadLocal(loc)</c> become the default/current thread cultures.
/// <c>Env.getSupportedLanguages()</c> is not on the ported <see cref="Env"/>; the same AD_Language query is reproduced in
/// <see cref="getSupportedLanguages"/>.</item>
/// <item><c>chkRememberMe</c>/<c>btnForgotPass</c> are built with their label setters because the ported Checkbox and
/// ToolBarButton constructors carry a name, not a label. The <c>Combobox</c> stand-in has no autocomplete/autodrop flags
/// (the derived AutoComplete owns those names), so they are recorded as component attributes; its select/change
/// listeners are not registered on the widget, <see cref="onEvent"/> is the dispatch entry.</item>
/// <item><c>lblOpenIDErrorMessage.setClass(...)</c> uses the ported Label's <c>setSclass</c> (the ported Label has no
/// <c>setClass</c>). <c>wndLogin</c> is typed <see cref="LoginWindow"/>; null is tolerated (Java assumes non-null).</item>
/// </list>
/// </remarks>
public class LoginPanel : Component.Window
{
    private const string RESOURCE = "org.compiere.apps.ALoginRes";
    private LoginPanelRes res = new();
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(LoginPanel));

    private readonly IDictionary<string, object?> ctx;
    private Component.Label lblUserId = null!;
    private Component.Label lblPassword = null!;
    private Component.Label lblLanguage = null!;
    private Component.Label lblOpenIDErrorMessage = null!;
    private Component.Textbox txtUserId = null!;
    private Component.Textbox txtPassword = null!;
    private Component.Combobox lstLanguage = null!;
    private LoginWindow? wndLogin;
    private Component.Checkbox chkRememberMe = null!;
    private Component.ToolBarButton btnForgotPass = null!;

    /// <summary>The client-side scripts the ZK <c>Clients.response</c> calls would send (browser-token load and
    /// update-timeout text), collected for the host to evaluate (see the type remarks).</summary>
    public List<string> ClientScripts { get; } = [];

    /// <summary>The ZK session attributes set by the panel (Java <c>session.setAttribute</c>): "Check_AD_User_ID".</summary>
    public Dictionary<string, object?> SessionAttributes { get; } = new(StringComparer.Ordinal);

    /// <summary>The typed password (stub-compatible property alias of Java <c>getTypedPassword</c>/<c>setTypedPassword</c>).</summary>
    public string? typedPassword
    {
        get => getTypedPassword();
        set => setTypedPassword(value);
    }

    /// <summary>Java <c>LoginPanel(Properties ctx, LoginWindow loginWindow)</c>: builds the panel, focuses the user-id
    /// field, loads the browser token script and, when the context already has a user, loads that user's language
    /// preference.</summary>
    public LoginPanel(IDictionary<string, object?> ctx, LoginWindow? loginWindow)
    {
        this.ctx = ctx;
        wndLogin = loginWindow;
        initComponents();
        init();
        setId("loginPanel");

        //	Java: AuFocus auf = new AuFocus(txtUserId); Clients.response(auf);
        txtUserId.setFocus(true);

        //	Java: BrowserToken.load(this.getUuid()); the ported BrowserToken returns the script for the host.
        var tokenScript = BrowserToken.load(getUuid());
        if (!string.IsNullOrEmpty(tokenScript))
        {
            ClientScripts.Add(tokenScript);
        }

        //	Load Preferences From User in Context
        var userId = Env.GetAD_User_ID(ctx);
        if (userId > 0)
        {
            loadLanguageUserPreferences(userId);
        }
    }

    private void init()
    {
        var div = new Component.Panel();
        div.setSclass(ITheme.LOGIN_BOX_HEADER_CLASS);
        var label = new Component.Label("Login");
        label.setSclass(ITheme.LOGIN_BOX_HEADER_TXT_CLASS);
        div.appendChild(label);
        appendChild(div);

        var table = new LoginTable();
        table.setId("grdLogin");
        table.setDynamicProperty("cellpadding", "0");
        table.setDynamicProperty("cellspacing", "5");
        table.setSclass(ITheme.LOGIN_BOX_BODY_CLASS);
        appendChild(table);

        var tr = new LoginTr();
        table.appendChild(tr);
        var td = new LoginTd();
        td.setSclass(ITheme.LOGIN_BOX_HEADER_LOGO_CLASS);
        tr.appendChild(td);
        td.setDynamicProperty("colspan", "2");
        var image = new LoginImage();
        image.setSrc(ThemeManager.getLargeLogo());
        td.appendChild(image);

        tr = new LoginTr();
        tr.setId("rowUser");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblUserId);
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(txtUserId);

        tr = new LoginTr();
        tr.setId("rowPassword");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblPassword);
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(txtPassword);

        tr = new LoginTr();
        tr.setId("rowLanguage");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblLanguage);
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(lstLanguage);

        var maybeOAuthServices = OpenIDUtil.GetAuthenticationServices();
        if (maybeOAuthServices is not null && maybeOAuthServices.Count > 0)
        {
            foreach (var authenticationService in maybeOAuthServices)
            {
                var row = new LoginTr();
                row.setId("rowOpenId_" + authenticationService.Key.ToString(CultureInfo.InvariantCulture));
                table.appendChild(row);
                var cell = new LoginTd();
                row.appendChild(cell);
                cell.setSclass(ITheme.LOGIN_LABEL_CLASS);

                var displayName = authenticationService.Value.TryGetValue(OpenIDUtil.DISPLAYNAME, out var value) ? value : null;
                var tb = new LoginToolbarbutton(displayName);
                var authorizationUri = authenticationService.Value.TryGetValue(OpenIDUtil.ENDPOINT_Authorization_URI, out var uri) ? uri : null;
                tb.setHref(authorizationUri);

                cell = new LoginTd();
                cell.setSclass(ITheme.LOGIN_FIELD_CLASS);
                row.appendChild(cell);
                cell.appendChild(tb);
            }
        }

        var maybeOpenIDErrorMessage = OpenIDUtil.GetErrorMessage(ctx);
        if (!string.IsNullOrEmpty(maybeOpenIDErrorMessage))
        {
            lblOpenIDErrorMessage.setValue(maybeOpenIDErrorMessage);
            //	Java: setClass(ITheme.LOGIN_ERROR_CLASS); the ported Label exposes the CSS class through setSclass.
            lblOpenIDErrorMessage.setSclass(ITheme.LOGIN_ERROR_CLASS);
            var row = new LoginTr();
            row.setId("rowOpenIdError");
            table.appendChild(row);
            var cell = new LoginTd();
            row.appendChild(cell);

            cell = new LoginTd();
            cell.setSclass(ITheme.LOGIN_ERROR_CLASS);
            row.appendChild(cell);
            cell.appendChild(lblOpenIDErrorMessage);
        }

        if (MSystem.IsZKRememberUserAllowed())
        {
            tr = new LoginTr();
            tr.setId("rowRememberMe");
            table.appendChild(tr);
            td = new LoginTd();
            tr.appendChild(td);
            td.setSclass(ITheme.LOGIN_LABEL_CLASS);
            td.appendChild(new Component.Label(""));
            td = new LoginTd();
            td.setSclass(ITheme.LOGIN_FIELD_CLASS);
            tr.appendChild(td);
            td.appendChild(chkRememberMe);
        }

        tr = new LoginTr();
        tr.setId("rowPasswordReset");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(new Component.Label(""));
        td = new LoginTd();
        tr.appendChild(td);
        td.setDynamicProperty("colspan", "2");
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.setStyle("text-align:left");
        td.appendChild(btnForgotPass);
        btnForgotPass.addEventListener("onClick", this);

        div = new Component.Panel();
        div.setSclass(ITheme.LOGIN_BOX_FOOTER_CLASS);
        var pnlButtons = new Component.ConfirmPanel(false);
        pnlButtons.addActionListener(this);
        LayoutUtils.addSclass(ITheme.LOGIN_BOX_FOOTER_PANEL_CLASS, pnlButtons);
        pnlButtons.setWidth(null);
        pnlButtons.getButton(Component.ConfirmPanel.A_OK)?.setSclass(ITheme.LOGIN_BUTTON_CLASS);
        div.appendChild(pnlButtons);
        appendChild(div);

        //	Java registers an anonymous listener on TokenEvent.ON_USER_TOKEN here; the ported Window has no
        //	addEventListener, so the same body runs from onEvent when the event name is ON_USER_TOKEN (onUserToken).
    }

    private void initComponents()
    {
        lblUserId = new Component.Label();
        lblUserId.setId("lblUserId");
        lblUserId.setValue("User ID");

        lblPassword = new Component.Label();
        lblPassword.setId("lblPassword");
        lblPassword.setValue("Password");

        lblLanguage = new Component.Label();
        lblLanguage.setId("lblLanguage");
        lblLanguage.setValue("Language");

        lblOpenIDErrorMessage = new Component.Label();
        lblOpenIDErrorMessage.setId("lblOpenIDErrorMessage");
        lblOpenIDErrorMessage.setValue("");

        txtUserId = new Component.Textbox();
        txtUserId.setId("txtUserId");
        txtUserId.setCols(25);
        txtUserId.setMaxlength(40);
        txtUserId.setWidth("220px");
        txtUserId.addEventListener("onChange", this); // Elaine 2009/02/06

        txtPassword = new Component.Textbox();
        txtPassword.setId("txtPassword");
        txtPassword.setType("password");
        txtPassword.setCols(25);
//        txtPassword.setMaxlength(40);
        txtPassword.setWidth("220px");

        lstLanguage = new Component.Combobox();
        //	Java ZK setAutocomplete(true)/setAutodrop(true): the ported Combobox stand-in has no such flags (the
        //	derived AutoComplete owns those names); recorded as component attributes.
        lstLanguage.setAttribute("autocomplete", true);
        lstLanguage.setAttribute("autodrop", true);
        lstLanguage.setId("lstLanguage");
        lstLanguage.setWidth("220px");

        // Update Language List
        lstLanguage.getItems().Clear();
        var supported = getSupportedLanguages();
        var availableLanguages = Language.GetNames();
        foreach (var langName in availableLanguages)
        {
            var language = Language.GetLanguage(langName);
            if (!language.IsBaseLanguage())
            {
                if (!supported.Contains(language.GetAD_Language()))
                {
                    continue;
                }
            }

            lstLanguage.appendItem(langName, language.GetAD_Language());
        }

        chkRememberMe = new Component.Checkbox();
        chkRememberMe.setLabel(Msg.GetMsg(Language.GetBaseAD_Language(), "RememberMe"));

        btnForgotPass = new Component.ToolBarButton();
        btnForgotPass.setLabel(Msg.GetMsg(Language.GetBaseAD_Language(), "ForgotPassword"));

        // Make the default language the language of client System
        var defaultLanguage = MClient.Get(ctx, 0).GetAD_Language();
        for (var i = 0; i < lstLanguage.getItemCount(); i++)
        {
            var li = lstLanguage.getItemAtIndex(i);
            if (li is not null && string.Equals(li.Value?.ToString(), defaultLanguage, StringComparison.Ordinal))
            {
                lstLanguage.setSelectedIndex(i);
                languageChanged(li.Label);
                break;
            }
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: forgot-password resets through the window, OK validates the login,
    /// <c>onSelect</c> on the language box changes the language and <c>onChange</c> on the user-id box loads that user's
    /// language preference.</summary>
    public void onEvent(object? e)
    {
        var eventName = getEventName(e);
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;

        if (eventName == TokenEvent.ON_USER_TOKEN)
        {
            if (e is ZkEvent tokenEvent && tokenEvent.getData() is string[] tokenData)
            {
                onUserToken(tokenData);
            }

            return;
        }

        var targetId = getEventTargetId(target);

        if (ReferenceEquals(target, btnForgotPass))
        {
            wndLogin?.resetPassword();
        }
        else if (targetId == Component.ConfirmPanel.A_OK)
        {
            validateLogin();
        }

        if (eventName == "onSelect" || (eventName is null && ReferenceEquals(target, lstLanguage)))
        {
            if (targetId is not null && targetId == lstLanguage.getId())
            {
                var selected = lstLanguage.getSelectedItem();
                if (selected?.getLabel() is string langName)
                {
                    languageChanged(langName);
                }
            }
        }

        // Elaine 2009/02/06 - initial language
        if (eventName == "onChange" || (eventName is null && ReferenceEquals(target, txtUserId)))
        {
            if (targetId is not null && targetId == txtUserId.getId())
            {
                onUserIdChange();
            }
        }
    }

    private static string? getEventName(object? e)
    {
        if (e is ZkEvent zkEvent)
        {
            return zkEvent.getName();
        }

        if (e is string text && text is "onSelect" or "onChange" or "onClick" or "onCheck" or TokenEvent.ON_USER_TOKEN)
        {
            return text;
        }

        return null;
    }

    private static string? getEventTargetId(object? target) => target switch
    {
        Component.ConfirmPanel panel => panel.getId(),
        Component.Button button => button.getId() ?? button.getName(),
        Component.Combobox combobox => combobox.getId(),
        Component.Textbox textbox => textbox.getId(),
        Component.Label label => label.getId(),
        string text => text,
        _ => null,
    };

    private void onUserIdChange()
    {
        var userId = txtUserId.getValue();
        if (userId is not null && userId.Length > 0)
        {
            var adUserId = DB.GetSQLValue(null, "SELECT AD_User_ID FROM AD_User WHERE Name = ?", userId);
            loadLanguageUserPreferences(adUserId);
        }
    }

    /// <summary>Load Language User Preferences (Java <c>loadLanguageUserPreferences(int)</c>).</summary>
    private void loadLanguageUserPreferences(int userId)
    {
        if (userId > 0)
        {
            // Elaine 2009/02/06 Load preference from AD_Preference
            SessionManager.loadUserPreference(userId);
            var userPreference = SessionManager.getUserPreference();
            if (userPreference is null)
            {
                //	Java dereferences the preference unconditionally; the ported SessionManager returns null when the
                //	context has no servlet session id, so there is nothing to load in that case.
                return;
            }

            var initDefault = userPreference.getProperty(UserPreference.P_LANGUAGE);
            for (var i = 0; i < lstLanguage.getItemCount(); i++)
            {
                var li = lstLanguage.getItemAtIndex(i);
                if (li is not null && string.Equals(li.Label, initDefault, StringComparison.Ordinal))
                {
                    lstLanguage.setSelectedIndex(i);
                    languageChanged(li.Label); // Elaine 2009/04/17 language changed
                    break;
                }
            }
        }
    }

    private void languageChanged(string? langName)
    {
        var language = findLanguage(langName);

        //	Locales
        var loc = language.GetLocale();
        //	Java: Locale.setDefault(loc)
        CultureInfo.DefaultThreadCurrentCulture = loc;
        CultureInfo.DefaultThreadCurrentUICulture = loc;
        Thread.CurrentThread.CurrentCulture = loc;
        Thread.CurrentThread.CurrentUICulture = loc;
        //	Java: res = ResourceBundle.getBundle(RESOURCE, loc) — only the base bundle is ported, so the bundle is
        //	re-created without the locale (translated ALoginRes subclasses are a declared gap).
        res = new LoginPanelRes();

        lblUserId.setValue(res.getString("User"));
        lblPassword.setValue(res.getString("Password"));
        lblLanguage.setValue(res.getString("Language"));
        chkRememberMe.setLabel(Msg.GetMsg(language, "RememberMe"));
        var forgotPassword = Msg.GetMsg(language, "ForgotPassword");
        if (forgotPassword is not null)
        {
            btnForgotPass.setLabel(forgotPassword);
        }
    }

    private Language findLanguage(string? langName)
    {
        var tmp = Language.GetLanguage(langName);
        var language = new Language(tmp.GetName(), tmp.GetAD_Language(), tmp.GetLocale(), tmp.IsDecimalPoint(),
                tmp.GetDateFormat().ToPattern(), tmp.GetMediaSize());
        Env.VerifyLanguage(ctx, language);
        Env.SetContext(ctx, Env.LANGUAGE, language.GetAD_Language());
        //	Java: AEnv.LOCALE with language.getLocale().toString() (language_COUNTRY); .NET culture names use '-'.
        Env.SetContext(ctx, AEnv.LOCALE, language.GetLocale().Name.Replace('-', '_'));
        return language;
    }

    /// <summary>Validates user name and password when logging in (Java <c>validateLogin()</c>).</summary>
    public void validateLogin()
    {
        //	Validate UUID supported (Java DB.validateSupportedUUIDFromDB(): a no-op in the ported DB).
        /* Check DB version */
        string? version;
        try
        {
            version = DB.GetSQLValueStringEx(null, "SELECT Version FROM AD_System");
        }
        catch (Exception e)
        {
            logger.Log(Compiere.Util.LogLevel.Severe, "SELECT Version FROM AD_System", e);
            version = null;
        }
        //  Identical DB version
        if (!string.Equals(global::Compiere.Adempiere.DB_VERSION, version, StringComparison.Ordinal))
        {
            const string AD_Message = "DatabaseVersionError";
            //  Code assumes Database version {0}, but Database has Version {1}.
            var msg = Msg.GetMsg(ctx, AD_Message);   //  complete message
            msg = string.Format(CultureInfo.InvariantCulture, msg, global::Compiere.Adempiere.DB_VERSION, version);
            throw new ApplicationException(msg);
        }

        var login = new Login(ctx);
        var userId = txtUserId.getValue();
        var userPassword = txtPassword.getValue();

        //	check is token
        var token = txtPassword.getAttribute("user.token.hash") as string;
        if (token is not null && string.Equals(token, userPassword, StringComparison.Ordinal))
        {
            userPassword = "";
            var sessionAttribute = txtPassword.getAttribute("user.token.sid");
            var adSessionId = sessionAttribute switch
            {
                int id => id,
                string text when int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) => parsed,
                _ => (int?)null,
            };
            if (adSessionId is int sessionId)
            {
                var session = new MSession(Env.GetCtx(), sessionId, null);
                if (session.AD_Session_ID == sessionId)
                {
                    var user = MUser.Get(Env.GetCtx(), session.CreatedBy);
                    if (user is not null && BrowserToken.validateToken(session, user, token))
                    {
                        userPassword = user.Password;
                    }
                }
            }
        }

        var rolesKNPairs = login.GetRoles(userId, userPassword);
        if (rolesKNPairs is null || rolesKNPairs.Length == 0)
        {
            throw new WrongValueException("User Id or Password invalid!!!");
        }
        else
        {
            var selected = lstLanguage.getSelectedItem();
            var langName = selected is not null
                ? selected.getLabel()
                : Language.GetBaseLanguage().GetName();
            var language = findLanguage(langName);
            wndLogin?.loginOk(userId, userPassword);

            Env.SetContext(ctx, UserPreference.LANGUAGE_NAME, language.GetName()); // Elaine 2009/02/06

            //	Java: Locales.setThreadLocal(language.getLocale())
            var loc = language.GetLocale();
            Thread.CurrentThread.CurrentCulture = loc;
            Thread.CurrentThread.CurrentUICulture = loc;

            //	Java: Clients.response("zkLocaleJavaScript", new AuScript(null, ZkFns.outLocaleJavaScript()));
            //	ZK's locale JavaScript generator is not ported (client-side script omitted).
            var timeoutText = getUpdateTimeoutTextScript();
            if (!string.IsNullOrEmpty(timeoutText))
            {
                //	Java: Clients.response("zkLocaleJavaScript2", new AuScript(null, timeoutText));
                ClientScripts.Add(timeoutText!);
            }
        }

        // This temporary validation code is added to check the reported bug
        // [ adempiere-ZK Web Client-2832968 ] User context lost?
        // https://sourceforge.net/tracker/?func=detail&atid=955896&aid=2832968&group_id=176962
        // it's harmless, if there is no bug then this must never fail
        //	Java: Executions.getCurrent().getDesktop().getSession().setAttribute("Check_AD_User_ID", ...)
        SessionAttributes["Check_AD_User_ID"] = Env.GetAD_User_ID(ctx);
        // End of temporary code for [ adempiere-ZK Web Client-2832968 ] User context lost?

        //	Java passes the boolean; the ported Env has the string overload only, so the same Y/N value is stored.
        Env.SetContext(ctx, BrowserToken.REMEMBER_ME, chkRememberMe.isChecked() ? "Y" : "N");
    }

    private string? getUpdateTimeoutTextScript()
    {
        var msg = Msg.GetMsg(Env.GetCtx(), "SessionTimeoutText");
        if (msg is null || msg == "SessionTimeoutText")
        {
            return null;
        }

        msg = msg.Replace("\"", "\\\"");
        var s = "adempiere.store.set(\"zkTimeoutText\", \"" + msg + "\")";
        return s;
    }

    /// <summary>Java <c>getTypedPassword()</c>.</summary>
    public string? getTypedPassword()
    {
        if (txtPassword is not null)
        {
            return txtPassword.getValue();
        }

        return null;
    }

    /// <summary>Java <c>setTypedPassword(String)</c>.</summary>
    public void setTypedPassword(string? passwod)
    {
        if (txtPassword is not null)
        {
            txtPassword.setValue(passwod);
        }
    }

    /// <summary>The body of the Java anonymous <c>TokenEvent.ON_USER_TOKEN</c> listener: validates the remembered
    /// browser token against the AD_Session row and restores the user id, remember-me flag and (when allowed) the token
    /// password with its <c>user.token.hash</c>/<c>user.token.sid</c> attributes. Any failure is logged at INFO and
    /// ignored, as in Java.</summary>
    private void onUserToken(string[] data)
    {
        try
        {
            var adSessionId = int.Parse(data[0], NumberStyles.Integer, CultureInfo.InvariantCulture);
            var session = new MSession(Env.GetCtx(), adSessionId, null);
            if (session.AD_Session_ID == adSessionId)
            {
                var adUserId = session.CreatedBy;
                var user = MUser.Get(Env.GetCtx(), adUserId);
                if (user is not null && user.GetID() == adUserId)
                {
                    var token = data[1];
                    if (BrowserToken.validateToken(session, user, token))
                    {
                        if (MSystem.IsZKRememberUserAllowed())
                        {
                            txtUserId.setValue(user.Name);
                            onUserIdChange();
                            chkRememberMe.setChecked(true);
                        }

                        if (MSystem.IsZKRememberPasswordAllowed())
                        {
                            txtPassword.setValue(token);
                            txtPassword.setAttribute("user.token.hash", token);
                            txtPassword.setAttribute("user.token.sid", adSessionId);
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            //	safe to ignore
            logger.Log(Compiere.Util.LogLevel.Info, e.Message, e);
        }
    }

    /// <summary>Java <c>Env.getSupportedLanguages()</c> (not on the ported Env): the base/system active AD_Language codes.</summary>
    private static List<string> getSupportedLanguages()
    {
        var adLanguages = new List<string>();
        const string sql = "SELECT AD_Language FROM AD_Language WHERE (isBaseLanguage = 'Y' OR isSystemLanguage = 'Y') AND (IsActive = 'Y')";
        try
        {
            using var statement = DB.PrepareStatement(sql);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                var adLanguage = JdbcRead.GetString(reader, 0);
                if (adLanguage is not null)
                {
                    adLanguages.Add(adLanguage);
                }
            }
        }
        catch (Exception e)
        {
            logger.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        return adLanguages;
    }
}

/// <summary>Stand-in for <c>org.zkoss.zk.ui.WrongValueException</c> (not ported): the message plus the offending
/// component (Java <c>getComponent()</c>).</summary>
internal sealed class WrongValueException : Exception
{
    /// <summary>The component the error belongs to, when one was supplied.</summary>
    public object? Component { get; }

    /// <summary>Java <c>WrongValueException(String message)</c>.</summary>
    public WrongValueException(string? message) : base(message)
    {
    }

    /// <summary>Java <c>WrongValueException(Component comp, String message)</c>.</summary>
    public WrongValueException(object? component, string? message) : base(message)
    {
        Component = component;
    }
}

/// <summary>Stand-in for the base English <c>org.compiere.apps.ALoginRes</c> resource bundle (the translated subclasses
/// are not carried into the Server assembly; same substitution as the Swing ALogin port).</summary>
internal sealed class LoginPanelRes
{
    private static readonly (string Key, string Value)[] Contents =
    [
        ("Connection", "Connection"),
        ("Defaults", "Defaults"),
        ("Login", "ADempiere Login"),
        ("File", "&File"),
        ("Exit", "Exit"),
        ("Help", "&Help"),
        ("About", "About"),
        ("Host", "&Server"),
        ("Database", "Database"),
        ("User", "&User ID"),
        ("EnterUser", "Enter Application User ID"),
        ("Password", "&Password"),
        ("EnterPassword", "Enter Application Password"),
        ("Language", "&Language"),
        ("SelectLanguage", "Select your language"),
        ("Role", "&Role"),
        ("Client", "&Client"),
        ("Organization", "&Organization"),
        ("Date", "&Date"),
        ("Warehouse", "&Warehouse"),
        ("Printer", "Prin&ter"),
        ("Connected", "Connected"),
        ("NotConnected", "Not Connected"),
        ("DatabaseNotFound", "Database not found"),
        ("UserPwdError", "User does not match password"),
        ("RoleNotFound", "Role not found/complete"),
        ("Authorized", "Authorized"),
        ("Ok", "&Ok"),
        ("Cancel", "&Cancel"),
        ("VersionConflict", "Version Conflict:"),
        ("VersionInfo", "Server <> Client"),
        ("PleaseUpgrade", "Please download new Version from Server"),
    ];

    private readonly Dictionary<string, string> map = new(StringComparer.Ordinal);

    /// <summary>Java <c>ResourceBundle.getBundle(RESOURCE, locale)</c> (base bundle).</summary>
    public LoginPanelRes()
    {
        foreach (var entry in Contents)
        {
            map[entry.Key] = entry.Value;
        }
    }

    /// <summary>Java <c>ResourceBundle.getString(String)</c>.</summary>
    public string getString(string key) => map.TryGetValue(key, out var value) ? value : string.Empty;
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Table</c>: id, CSS class, dynamic properties and child rows.</summary>
internal sealed class LoginTable
{
    private readonly Dictionary<string, object?> dynamicProperties = new(StringComparer.Ordinal);

    /// <summary>Java ZK <c>getId()</c>/<c>setId(String)</c>.</summary>
    public string? Id { get; set; }

    /// <summary>Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>.</summary>
    public string? Sclass { get; private set; }

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => Sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? sclass) => Sclass = sclass;

    /// <summary>Java <c>setDynamicProperty(String, Object)</c>.</summary>
    public void setDynamicProperty(string name, object? value) => dynamicProperties[name] = value;

    /// <summary>Java <c>getDynamicProperty(String)</c>.</summary>
    public object? getDynamicProperty(string name) => dynamicProperties.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Tr</c>: id and child cells.</summary>
internal sealed class LoginTr
{
    /// <summary>Java ZK <c>getId()</c>/<c>setId(String)</c>.</summary>
    public string? Id { get; set; }

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}

/// <summary>Stand-in for <c>org.zkoss.zhtml.Td</c>: CSS class, style, dynamic properties and child components.</summary>
internal sealed class LoginTd
{
    private readonly Dictionary<string, object?> dynamicProperties = new(StringComparer.Ordinal);

    /// <summary>Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>.</summary>
    public string? Sclass { get; private set; }

    /// <summary>Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>.</summary>
    public string? Style { get; private set; }

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public List<object?> Children { get; } = [];

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => Sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? sclass) => Sclass = sclass;

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Java <c>setDynamicProperty(String, Object)</c>.</summary>
    public void setDynamicProperty(string name, object? value) => dynamicProperties[name] = value;

    /// <summary>Java <c>getDynamicProperty(String)</c>.</summary>
    public object? getDynamicProperty(string name) => dynamicProperties.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java <c>appendChild(Component)</c>.</summary>
    public void appendChild(object? child)
    {
        if (child is not null)
        {
            Children.Add(child);
        }
    }

    /// <summary>Java ZK <c>getChildren()</c>.</summary>
    public List<object?> getChildren() => Children;
}

/// <summary>Stand-in for <c>org.zkoss.zul.Image</c>: the source URL of the login logo.</summary>
internal sealed class LoginImage
{
    /// <summary>Java ZK <c>getSrc()</c>/<c>setSrc(String)</c>.</summary>
    public string? Src { get; private set; }

    /// <summary>Java ZK <c>getSrc()</c>.</summary>
    public string? getSrc() => Src;

    /// <summary>Java ZK <c>setSrc(String)</c>.</summary>
    public void setSrc(string? src) => Src = src;
}

/// <summary>Stand-in for <c>org.zkoss.zul.Toolbarbutton</c> (OpenID authentication links): label and href.</summary>
internal sealed class LoginToolbarbutton
{
    /// <summary>Java <c>Toolbarbutton(String label)</c>.</summary>
    public LoginToolbarbutton(string? label) => Label = label;

    /// <summary>Java ZK <c>getLabel()</c>/<c>setLabel(String)</c>.</summary>
    public string? Label { get; private set; }

    /// <summary>Java ZK <c>getHref()</c>/<c>setHref(String)</c>.</summary>
    public string? Href { get; private set; }

    /// <summary>Java ZK <c>getLabel()</c>.</summary>
    public string? getLabel() => Label;

    /// <summary>Java ZK <c>setLabel(String)</c>.</summary>
    public void setLabel(string? label) => Label = label;

    /// <summary>Java ZK <c>getHref()</c>.</summary>
    public string? getHref() => Href;

    /// <summary>Java ZK <c>setHref(String)</c>.</summary>
    public void setHref(string? href) => Href = href;
}
