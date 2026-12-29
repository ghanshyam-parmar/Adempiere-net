using System.Globalization;
using Adempiere.Spin.Util;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.theme;
using org.adempiere.webui.util;
using org.adempiere.webui.window;
using org.zkoss.zk.au.@out;
using org.zkoss.zk.fn;
using org.zkoss.zk.ui;
using org.zkoss.zk.ui.util;
using org.zkoss.util;
using org.zkoss.lang;
using org.zkoss.zhtml;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.NewPassPanel</c> (Java 361 lines): the new-password panel shown after a
/// password-reset token link. It builds the login-style ZK box (header "Login", a zhtml table with the large logo, an
/// optional "Token Not Valid" message row when the URL token is missing/invalid — disabling OK —, the new/repeat
/// password rows and the footer confirm panel with the OK button), and on OK validates the two passwords, saves the
/// user's password, resolves the token case (BrowserToken session validation), checks the roles through
/// <see cref="Login.GetRoles"/>, switches the language (findLanguage: VerifyLanguage, Env language/locale context,
/// Locales thread-local, locale JS client response and the session-timeout script), marks the login window pass-reset,
/// calls <c>loginOk(userName, userPassword)</c> and stores the Check_AD_User_ID session attribute.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK <c>org.zkoss.zhtml.Table/Tr/Td</c>, <c>org.zkoss.zul.Image</c>, <c>Div</c>, <c>Label</c>, <c>Textbox</c>,
/// <c>ConfirmPanel</c>, <c>Window</c> → the ported components/stand-ins.</item>
/// <item><c>Executions.getCurrent().getParameter("token"/"userId")</c> /
/// <c>getCurrent().getDesktop().getSession().setAttribute(...)</c> → the added ZK stand-ins
/// <see cref="org.zkoss.zk.ui.Executions"/>/<see cref="Execution"/>/<see cref="Desktop"/>/<see cref="Session"/> (the
/// host request layer populates the current execution's parameters and session attributes).</item>
/// <item><c>TokenGeneratorHandler.getInstance().validateToken(MADTokenDefinition.TOKENTYPE_URLTokenUsedAsURL, token, userId)</c>
/// → <see cref="TokenGeneratorHandler.GetInstance"/> / <see cref="TokenGeneratorHandler.ValidateToken"/> with the URL
/// token type value "URL" (the ported generated token-definition model declares no TOKENTYPE_* constants; the same
/// substitution as the ported GeneratePassword).</item>
/// <item><c>Clients.response(key, new AuScript(...))</c> / <c>AuFocus</c> / <c>ZkFns.outLocaleJavaScript()</c> →
/// the ported <see cref="Clients.response(string?, object?)"/> recording, the <see cref="AuScript"/>/<see cref="AuFocus"/>
/// stand-ins and <see cref="ZkFns.outLocaleJavaScript"/> (the locale JavaScript is supplied by the host through
/// <see cref="ZkFns.LocaleJavaScript"/>; the ZK client dispatch is not ported).</item>
/// <item><c>Locales.setThreadLocal(locale)</c> → the added <see cref="org.zkoss.util.Locales.setThreadLocal"/>
/// thread-local stand-in.</item>
/// <item><c>Strings.empty/escape</c> → the added <see cref="org.zkoss.lang.Strings.isEmpty"/>/<see cref="Strings.escape"/>.
/// </item>
/// <item><c>MUser.getValue()</c>/<c>getPassword()</c> → the generated <c>Value</c>/<c>Password</c> properties;
/// <c>user.get_ID()</c>/<c>session.get_ID()</c> → <see cref="PO.GetID"/>; <c>MUser.save()</c> →
/// <see cref="PO.Save()"/>; <c>MSession</c> → the ported <see cref="MSession"/> constructor.</item>
/// <item><c>WrongValueException</c> ("User Id or Password invalid!!!") → the ported internal stand-in declared with
/// <see cref="LoginPanel"/> in this namespace.</item>
/// <item><c>Language.getLanguage(...)</c> copy constructor → <see cref="Language(string,string,CultureInfo,bool?,string?,MediaSize?)"/>
/// with <c>IsDecimalPoint()</c>/<c>GetDateFormat().ToPattern()</c>/<c>GetMediaSize()</c>.</item>
/// <item><c>ThemeManager.getLargeLogo()</c> → the ported <see cref="ThemeManager.getLargeLogo"/>; <c>ITheme</c> login
/// CSS classes → the ported <see cref="ITheme"/> constants; <c>LayoutUtils.addSclass</c> →
/// <see cref="LayoutUtils.addSclass"/>.</item>
/// <item>The port keeps the constructor's <see cref="loginWindow"/> typed <see cref="LoginWindow"/> and a read/write
/// <see cref="typedPassword"/> property backed by <see cref="getTypedPassword"/>/<see cref="setTypedPassword"/>.</item>
/// </list>
/// </remarks>
public class NewPassPanel : Component.Window
{
    private const string TOKENTYPE_URLTokenUsedAsURL = "URL";

    private readonly IDictionary<string, object?> ctx;

    private Component.Label? lblPassword;

    private Component.Label? lblRepeatPassword;

    private Component.Label? lblMsgToken;

    private Component.Textbox? txtNewPassword;

    private Component.Textbox? txtRepeatPassword;

    private readonly LoginWindow? wndLogin;

    private int userId;

    /// <summary>The typed password (Java <c>getTypedPassword</c>/<c>setTypedPassword</c>).</summary>
    public string? typedPassword
    {
        get => getTypedPassword();
        set => setTypedPassword(value);
    }

    /// <summary>Java <c>NewPassPanel(Properties ctx, LoginWindow loginWindow)</c>: stores the context/login window, builds
    /// the components and layout, sets the panel id, focuses the new-password box and loads the browser token.</summary>
    public NewPassPanel(IDictionary<string, object?> ctx, LoginWindow? loginWindow)
    {
        this.ctx = ctx;
        this.wndLogin = loginWindow;
        initComponents();
        init();
        this.setId("NewPassPanel");

        Clients.response(new AuFocus(txtNewPassword));

        _ = BrowserToken.load(this.getUuid());
    }

    /// <summary>
    /// Java private <c>init()</c>: header Div ("Login" label), ConfirmPanel (no Cancel), the "grdLogin" zhtml table with
    /// the logo row, the token validation (token/userId request parameters; invalid -> "Token Not Valid" message row and
    /// OK disabled), the password/repeat rows, two empty rows and the footer Div with the footer-classed confirm panel
    /// and the OK button class.
    /// </summary>
    private void init()
    {
        var div = new Component.Div();
        div.setSclass(ITheme.LOGIN_BOX_HEADER_CLASS);
        var label = new Component.Label("Login");
        label.setSclass(ITheme.LOGIN_BOX_HEADER_TXT_CLASS);
        div.appendChild(label);
        this.appendChild(div);

        var pnlButtons = new Component.ConfirmPanel(false);

        var table = new Table();
        table.setId("grdLogin");
        table.setDynamicProperty("cellpadding", "0");
        table.setDynamicProperty("cellspacing", "5");
        table.setSclass(ITheme.LOGIN_BOX_BODY_CLASS);

        this.appendChild(table);

        var tr = new Tr();
        table.appendChild(tr);
        var td = new Td();
        td.setSclass(ITheme.LOGIN_BOX_HEADER_LOGO_CLASS);
        tr.appendChild(td);
        td.setDynamicProperty("colspan", "2");
        var image = new Component.Image();
        image.setSrc(ThemeManager.getLargeLogo());
        td.appendChild(image);

        try
        {
            lblMsgToken = new Component.Label();
            lblMsgToken.setId("lblMsgToken");
            lblMsgToken.setStyle("Color:red; text-align:center;");
            lblMsgToken.setValue("Token Not Valid");
            var token = Executions.getCurrent().getParameter("token");
            var userIdParam = Executions.getCurrent().getParameter("userId");
            if (userIdParam != null)
            {
                this.userId = int.Parse(userIdParam, CultureInfo.InvariantCulture);
            }

            if (token == null
                || !TokenGeneratorHandler.GetInstance().ValidateToken(TOKENTYPE_URLTokenUsedAsURL, token, this.userId))
            {
                tr = new Tr();
                tr.setId("Message");
                table.appendChild(tr);
                td = new Td();
                td.setDynamicProperty("colspan", "2");
                tr.appendChild(td);
                td.appendChild(lblMsgToken);
                pnlButtons.getButton(Component.ConfirmPanel.A_OK)!.setEnabled(false);
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
        }

        tr = new Tr();
        tr.setId("rowPassword");
        table.appendChild(tr);
        td = new Td();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblPassword);
        td = new Td();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(txtNewPassword);

        tr = new Tr();
        tr.setId("rowRepeatPassword");
        table.appendChild(tr);
        td = new Td();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblRepeatPassword);
        td = new Td();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(txtRepeatPassword);

        tr = new Tr();
        table.appendChild(tr);
        td = new Td();
        tr.appendChild(td);
        td.appendChild(new Component.Label(""));
        td = new Td();
        tr.appendChild(td);
        td.appendChild(new Component.Label(""));

        tr = new Tr();
        table.appendChild(tr);
        td = new Td();
        tr.appendChild(td);
        td.appendChild(new Component.Label(""));
        td = new Td();
        tr.appendChild(td);
        td.appendChild(new Component.Label(""));

        div = new Component.Div();
        div.setSclass(ITheme.LOGIN_BOX_FOOTER_CLASS);

        pnlButtons.addActionListener(this);
        LayoutUtils.addSclass(ITheme.LOGIN_BOX_FOOTER_PANEL_CLASS, pnlButtons);
        pnlButtons.setWidth(null);
        pnlButtons.getButton(Component.ConfirmPanel.A_OK)!.setSclass(ITheme.LOGIN_BUTTON_CLASS);
        div.appendChild(pnlButtons);
        this.appendChild(div);
    }

    /// <summary>Java private <c>initComponents()</c>: the new/repeat password labels and password-type textboxes (ids,
    /// 25 columns, 200px width).</summary>
    private void initComponents()
    {
        lblPassword = new Component.Label();
        lblPassword.setId("lblPassword");
        lblPassword.setValue("New Password");

        lblRepeatPassword = new Component.Label();
        lblRepeatPassword.setId("lblRepeatPassword");
        lblRepeatPassword.setValue("Repeat New Password");

        txtNewPassword = new Component.Textbox();
        txtNewPassword.setId("txtPassword");
        txtNewPassword.setType("password");
        txtNewPassword.setCols(25);
        txtNewPassword.setWidth("200px");

        txtRepeatPassword = new Component.Textbox();
        txtRepeatPassword.setId("txtRepeatPassword");
        txtRepeatPassword.setType("password");
        txtRepeatPassword.setCols(25);
        txtRepeatPassword.setWidth("200px");
    }

    /// <summary>Java <c>onEvent(Event event)</c>: the OK button calls <see cref="validateLogin"/>.</summary>
    public void onEvent(object? eventArg)
    {
        var target = eventArg is ZkEvent zk ? zk.getTarget() : eventArg;
        var targetId = target as string ?? (target as Component.Button)?.getId();
        if (targetId == Component.ConfirmPanel.A_OK)
        {
            validateLogin();
        }
    }

    /// <summary>Java private <c>findLanguage(String langName)</c>: copies the language (name, AD_Language, locale,
    /// decimal point, date pattern, media size), verifies it in the context, sets Env.LANGUAGE and AEnv.LOCALE and
    /// returns it.</summary>
    private Language findLanguage(string? langName)
    {
        var tmp = Language.GetLanguage(langName);
        var language = new Language(tmp.GetName(), tmp.GetAD_Language(), tmp.GetLocale(), tmp.IsDecimalPoint(),
            tmp.GetDateFormat().ToPattern(), tmp.GetMediaSize());
        Env.VerifyLanguage(ctx, language);
        Env.SetContext(ctx, Env.LANGUAGE, language.GetAD_Language());
        Env.SetContext(ctx, AEnv.LOCALE, language.GetLocale().ToString());
        return language;
    }

    /// <summary>
    /// Java <c>validateLogin()</c>: compares the two passwords (sets the message label on mismatch and returns), loads
    /// the user (returns when missing), saves the new password, handles the token case (a matching user.token.hash
    /// attribute and the validated session token use the user's password), gets the roles (empty -> WrongValueException
    /// "User Id or Password invalid!!!"), finds the base language, marks the login window pass-reset, logs in, stores the
    /// language context/thread-local, sends the locale/timeout client scripts and records Check_AD_User_ID in the session.
    /// </summary>
    public void validateLogin()
    {
        if (txtNewPassword!.getValue() != null && !txtNewPassword.getValue()!.Equals(txtRepeatPassword!.getValue()))
        {
            lblMsgToken!.setValue("Password not are equals");
            return;
        }

        var login = new Login(ctx);
        string? userName;
        MUser? user;
        user = MUser.Get(Env.GetCtx(), userId);
        if (user == null)
        {
            return;
        }

        userName = user.Value;
        user.SetPassword(txtNewPassword.getValue());
        user.Save();
        var userPassword = txtNewPassword.getValue();

        //  check is token
        var token = txtNewPassword.getAttribute("user.token.hash") as string;
        if (token != null && token.Equals(userPassword))
        {
            userPassword = "";
            var adSessionIdAttr = txtNewPassword.getAttribute("user.token.sid");
            var AD_Session_ID = adSessionIdAttr is int sid ? sid : 0;
            var session = new MSession(Env.GetCtx(), AD_Session_ID, null);
            if (session.GetID() == AD_Session_ID)
            {
                if (BrowserToken.validateToken(session, user, token))
                {
                    userPassword = user.Password;
                }
            }
        }

        var rolesKNPairs = login.GetRoles(userName, userPassword);
        if (rolesKNPairs == null || rolesKNPairs.Length == 0)
        {
            throw new WrongValueException("User Id or Password invalid!!!");
        }
        else
        {
            string? langName = null;
            langName = Language.GetBaseLanguage().GetName();
            var language = findLanguage(langName);

            wndLogin?.setPassReset(true);
            wndLogin?.loginOk(userName, userPassword);
            Env.SetContext(ctx, UserPreference.LANGUAGE_NAME, language.GetName());  //  Elaine 2009/02/06

            Locales.setThreadLocal(language.GetLocale());

            Clients.response("zkLocaleJavaScript", new AuScript(null, ZkFns.outLocaleJavaScript()));
            var timeoutText = getUpdateTimeoutTextScript();
            if (!Strings.isEmpty(timeoutText))
            {
                Clients.response("zkLocaleJavaScript2", new AuScript(null, timeoutText));
            }
        }

        //  This temporary validation code is added to check the reported bug
        //  [ adempiere-ZK Web Client-2832968 ] User context lost?
        //  https://sourceforge.net/tracker/?func=detail&atid=955896&aid=2832968&group_id=176962
        //  it's harmless, if there is no bug then this must never fail
        var currSess = Executions.getCurrent().getDesktop().getSession();
        currSess.setAttribute("Check_AD_User_ID", Env.GetAD_User_ID(ctx));
        //  End of temporary code for [ adempiere-ZK Web Client-2832968 ] User context lost?
    }

    /// <summary>Java private <c>getUpdateTimeoutTextScript()</c>: the "adempiere.store.set('zkTimeoutText', ...)"
    /// script with the escaped SessionTimeoutText message, or null when the message is absent/untranslated.</summary>
    private string? getUpdateTimeoutTextScript()
    {
        var msg = Msg.GetMsg(Env.GetCtx(), "SessionTimeoutText");
        if (msg == null || msg.Equals("SessionTimeoutText"))
        {
            return null;
        }

        msg = Strings.escape(msg, "\"");
        var s = "adempiere.store.set(\"zkTimeoutText\", \"" + msg + "\")";
        return s;
    }

    /// <summary>Java <c>getTypedPassword()</c>: the new-password textbox value (null when absent).</summary>
    public string? getTypedPassword()
    {
        if (txtNewPassword != null)
        {
            return txtNewPassword.getValue();
        }

        return null;
    }

    /// <summary>Java <c>setTypedPassword(String passwod)</c>: sets the new-password textbox value when present.</summary>
    public void setTypedPassword(string? passwod)
    {
        if (txtNewPassword != null)
        {
            txtNewPassword.setValue(passwod);
        }
    }
}
