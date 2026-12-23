namespace Compiere.Util;

/// <summary>
/// WebLogin provides a standard interface to login from Webapps like WStore or CM.
/// Port of <c>org.compiere.util.WebLogin</c> (687 lines).
/// </summary>
/// <remarks>
/// Line-for-line port of the login/registration/password-recovery state machine. Language mappings:
/// <c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/> (where Java used one).
/// <para>
/// Substitutions for the absent servlet API (the same approach as <c>WebEnv</c>/<c>WebSessionCtx</c>/<c>WebUtil</c>):
/// <list type="bullet">
/// <item><c>javax.servlet.http.HttpSession</c> → the caller-owned session map passed to the constructor. Java's
/// <c>request.getSession(true)</c> (create a session in <see cref="Init"/>) has no C# counterpart: a dictionary cannot
/// create itself, so the caller creates/owns the map exactly as the servlet container did, and the port uses it
/// directly. <c>setAttribute/getAttribute/removeAttribute</c> become direct map operations; <c>invalidate()</c> becomes
/// <see cref="IDictionary{TKey,TValue}.Clear"/>; <c>setMaxInactiveInterval(1)</c> has no counterpart (a dictionary has no
/// container timeout) and is documented, not emulated.</item>
/// <item><c>javax.servlet.http.HttpServletRequest</c> → <see cref="IDictionary{TKey,TValue}"/> of name/raw parameter
/// (read through <see cref="WebUtil.GetParameter(IDictionary{string,string}, string, string)"/> and
/// <see cref="WebUtil.GetParamOrNull(IDictionary{string,string}, string, string)"/>) plus the request properties the class
/// actually reads, collected in <see cref="RequestInfo"/>: <c>getScheme()/getServerName()/getServerPort()/
/// getContextPath()/getRemoteAddr()/getRemoteHost()</c>. <c>session.getId()</c> is not part of the surface: it is only
/// read by the <c>MSession</c> calls that are documented gaps below.</item>
/// <item><c>javax.servlet.http.HttpServletResponse</c> → <see cref="GetSetCookieHeaders"/>. Java calls
/// <c>response.addCookie(cookie)</c>; the port records the equivalent <c>Set-Cookie</c> header value
/// (<see cref="WebUtil.AddCookieWebUser"/>/<see cref="WebUtil.DeleteCookieWebUser"/> already return exactly that text) for
/// the caller to add to its response. The response writer of <c>WebUtil.createForwardPage</c> has no counterpart, so the
/// logout forward is exposed as <see cref="GetForwardPageURL"/>/<see cref="GetForwardPageTitle"/>/
/// <see cref="GetForwardPageDelaySec"/> and the page rendering is the documented gap (see below).</item>
/// <item><c>WebSessionCtx.HDR_MESSAGE</c>/<c>WebInfo.NAME</c> remain the same session keys; the ported
/// <see cref="WebInfo"/> replaces the Java <c>WebUser</c> by the <see cref="MUser"/> row it wraps, so a <c>WebInfo</c> is
/// built from <see cref="WebUser.GetBPC"/> and read back through <c>WebInfo.GetWebUser()</c> +
/// <see cref="WebUser.Get(IDictionary{string,object}, int)"/> (the same "load user by ID" factory Java has).</item>
/// <item><c>MSession</c> is not ported (the model lives outside this batch and depends on <c>CCache</c>, the local
/// session cache and <c>Env.setContext</c>): the <c>MSession.get(ctx, false).logout()</c> call in the logout branch and the
/// <c>MSession.get(ctx, remoteAddr, remoteHost, sessionId).setWebStoreSession(true)</c> calls in the Login/Submit/password
/// branches are therefore documented gaps. The rest of those branches (the WebUser re-query, login, session map update and
/// forward handling) is ported unchanged.</item>
/// <item><c>WebUtil.sendEMail</c> is not ported (see its type remarks: it needs <c>MStore</c>, <c>MUserMail</c> and the
/// store mail-message footer/order e-mail assembly). <see cref="SendEMail"/> keeps the caller-side data gathering (the
/// message type and the exact parameter array Java passes, including the URL built from the request properties) and
/// returns a documented gap text instead of a send result; the password-recovery/verification messages therefore report
/// "Problem sending EMail: ..." with that text, exactly the Java branch for a failed send.</item>
/// <item><c>WebUtil.updateFields</c> and <c>WebUtil.resendCode</c> are not ported either (WebUtil documents them). Their
/// Java bodies are reproduced here line for line as <see cref="UpdateFields"/> and <see cref="ResendCode"/> — the
/// address/company write-through to the business partner/location rows, the mandatory-field checks and the
/// e-mail-verification code resend are therefore intact; they should delegate to <see cref="WebUtil"/> once it gains those
/// members.</item>
/// <item><c>WebUtil.createForwardPage</c> is not ported (it writes <c>WebDoc</c> to the response writer). The logout URL
/// is built exactly as Java builds it.</item>
/// <item>Java's <c>throws IOException, ServletException</c> on <see cref="Action"/> is omitted: C# has no checked
/// exceptions and none of the ported paths throws.</item>
/// <item>The branches that Java reaches only with a web user already loaded/validated keep dereferencing it; the port
/// marks those places with the null-forgiving operator (<c>m_wu!</c>), which is the Java non-null guarantee, not a
/// behaviour change.</item>
/// </list>
/// </para>
/// </remarks>
public class WebLogin
{
    /// <summary>Value of the Java generated <c>X_W_MailMsg.MAILMSGTYPE_UserPassword</c> (the C# generator does not emit
    /// reference-list constants).</summary>
    private const string MAILMSGTYPE_UserPassword = "UP";

    /// <summary>Value of the Java generated <c>X_W_MailMsg.MAILMSGTYPE_UserVerification</c>.</summary>
    private const string MAILMSGTYPE_UserVerification = "UV";

    /// <summary>Logging.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebLogin));

    /// <summary>Cookie name.</summary>
    private const string COOKIE_NAME = "CompiereWebUser";

    /// <summary>Text returned by <see cref="SendEMail"/> while the e-mail sending is not ported.</summary>
    private const string SEND_EMAIL_NOT_PORTED = "sendEMail is not ported (WebUtil.sendEMail/MStore/MUserMail)";

    /// <summary>Forward Parameter.</summary>
    private string m_P_ForwardTo = "ForwardTo";

    /// <summary>SalesRep Parameter.</summary>
    private string m_P_SalesRep_ID = "SalesRep_ID";

    /// <summary>EMail Parameter.</summary>
    private string m_P_EMail = "EMail";

    /// <summary>Password Parameter.</summary>
    private string m_P_Password = "Password";

    /// <summary>Mode/Action Parameter.</summary>
    private string m_P_Action = "Mode";

    /// <summary>Login Page.</summary>
    private string m_login_page = "/login.jsp";

    /// <summary>Update Page.</summary>
    private string m_update_page = "/update.jsp";

    /// <summary>Message.</summary>
    private string? m_message = null;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Request parameter map (Java's <c>HttpServletRequest</c>).</summary>
    private readonly IDictionary<string, string?> m_request;

    /// <summary>Session map (Java's <c>HttpSession</c>).</summary>
    private readonly IDictionary<string, object?> m_session;

    /// <summary>Request properties (Java's <c>HttpServletRequest</c> properties).</summary>
    private readonly RequestInfo m_info;

    /// <summary>Set-Cookie header values (Java's <c>response.addCookie</c>).</summary>
    private readonly List<string> m_setCookieHeaders = new();

    /// <summary>Logout forward page URL (Java wrote it through <c>WebUtil.createForwardPage</c>).</summary>
    private string? m_forwardPageURL = null;

    /// <summary>Logout forward page title.</summary>
    private string? m_forwardPageTitle = null;

    /// <summary>Logout forward page delay in seconds.</summary>
    private int m_forwardPageDelaySec = 0;

    /// <summary>adressConfirm.</summary>
    private bool m_addressConfirm;

    /// <summary>forward.</summary>
    private string? m_forward;

    /// <summary>SalesRep.</summary>
    private string? m_salesRep;

    /// <summary>EMail.</summary>
    private string? m_email;

    /// <summary>Password.</summary>
    private string? m_password;

    /// <summary>WebUser.</summary>
    private WebUser? m_wu;

    /// <summary>Mode.</summary>
    private string? m_mode;

    /// <summary>
    /// Request properties the Java class reads from the <c>HttpServletRequest</c> (absent servlet API).
    /// </summary>
    /// <remarks>
    /// The values a live servlet request always has are given the servlet-container defaults (http, port 80, empty
    /// context path/host/session id); the caller fills them in from its actual request.
    /// </remarks>
    public sealed class RequestInfo
    {
        /// <summary>Request scheme (<c>getScheme()</c>).</summary>
        public string? Scheme { get; init; }

        /// <summary>Server name (<c>getServerName()</c>).</summary>
        public string? ServerName { get; init; }

        /// <summary>Server port (<c>getServerPort()</c>).</summary>
        public int ServerPort { get; init; }

        /// <summary>Context path (<c>getContextPath()</c>).</summary>
        public string? ContextPath { get; init; }

        /// <summary>Remote address (<c>getRemoteAddr()</c>).</summary>
        public string? RemoteAddr { get; init; }

        /// <summary>Remote host (<c>getRemoteHost()</c>).</summary>
        public string? RemoteHost { get; init; }
    }

    /// <summary>
    /// WebLogin.
    /// </summary>
    /// <param name="request">Request parameter map (Java's <c>HttpServletRequest</c>).</param>
    /// <param name="session">Session map (Java's <c>HttpSession</c>; the caller creates/owns it).</param>
    /// <param name="ctx">Context.</param>
    /// <param name="info">Request properties (Java's request getters); <see langword="null"/> uses the container defaults.
    /// </param>
    public WebLogin(IDictionary<string, string?> request, IDictionary<string, object?> session,
        IDictionary<string, object?> ctx, RequestInfo? info = null)
    {
        m_request = request;
        m_session = session;
        m_ctx = ctx;
        m_info = info ?? new RequestInfo
        {
            Scheme = "http",
            ServerName = "",
            ServerPort = 80,
            ContextPath = "",
            RemoteAddr = "",
            RemoteHost = "",
        };
        // We will check the Request to see whether Parameters are overwritten
        if (GetRequestParameter("P_ForwardTo") is not null)
        {
            SetP_ForwardTo(GetRequestParameter("P_ForwardTo"));
        }

        if (GetRequestParameter("SalesRep_ID") is not null)
        {
            SetP_SalesRep_ID(GetRequestParameter("SalesRep_ID"));
        }

        if (GetRequestParameter("P_EMail") is not null)
        {
            SetP_EMail(GetRequestParameter("P_EMail"));
        }

        if (GetRequestParameter("P_Password") is not null)
        {
            SetP_Password(GetRequestParameter("P_Password"));
        }

        if (GetRequestParameter("P_Action") is not null)
        {
            SetP_Action(GetRequestParameter("P_Action"));
        }

        if (GetRequestParameter("LOGIN_RelURL") is not null)
        {
            SetLogin_RelURL(GetRequestParameter("LOGIN_RelURL"));
        }

        if (GetRequestParameter("update_page") is not null)
        {
            //	Java bug kept line-for-line: it overwrites the login page, not the update page.
            SetLogin_RelURL(GetRequestParameter("update_page"));
        }
    }

    /// <summary>
    /// init will initialize the WebLogin Object for further use.
    /// </summary>
    /// <returns>True if init was successful.</returns>
    public bool Init()
    {
        //	Java: m_session = m_request.getSession(true) — the caller supplied the session map (see the type remarks).
        m_forward = WebUtil.GetParameter(m_request, m_P_ForwardTo);			//	get forward from request
        if (m_forward is not null)
        {
            SetSessionAttribute(m_P_ForwardTo, m_forward);
        }
        else
        {
            m_forward = "";
        }

        m_salesRep = WebUtil.GetParameter(m_request, m_P_SalesRep_ID);		//	get SalesRep from request
        if (m_salesRep is not null)
        {
            SetSessionAttribute(m_P_SalesRep_ID, m_salesRep);
        }

        //	Get Base Info
        var email = WebUtil.GetParameter(m_request, m_P_EMail);
        if (email is null)
        {
            email = "";
        }

        email = email.Trim();
        m_email = email;
        SetSessionAttribute(m_P_EMail, m_email);

        var password = WebUtil.GetParameter(m_request, m_P_Password);
        if (password is null)
        {
            password = "";	//	null loads w/o check
        }

        m_password = password.Trim();
        if (GetSessionAttribute(WebInfo.NAME) is not null)
        {
            var wi = (WebInfo)GetSessionAttribute(WebInfo.NAME)!;
            //	Java: m_wu = wi.getWebUser();
            m_wu = wi.GetWebUser();
        }

        return true;
    }

    /// <summary>
    /// Action run functions against the Login process.
    /// </summary>
    /// <returns>True if successful.</returns>
    public bool Action()
    {
        //	Mode
        if (GetMode() is null)
        {
            var s = WebUtil.GetParameter(m_request, m_P_Action);
            SetMode(s);
        }

        var deleteCookie = "deleteCookie".Equals(m_mode, StringComparison.Ordinal);
        if (deleteCookie)
        {
            Log.Fine("** deleteCookie");
            AddSetCookieHeader(WebUtil.DeleteCookieWebUser(m_info.ContextPath, COOKIE_NAME));
        }

        //
        var logout = "logout".Equals(m_mode, StringComparison.Ordinal);
        if (logout || deleteCookie)
        {
            Log.Fine("** logout");
            if (m_session is not null)
            {
                //	GAP: MSession.get(m_ctx, false).logout() — MSession is not ported (see the type remarks).
                //
                m_wu = (WebUser?)GetSessionAttribute(WebUser.NAME);
                if (m_wu is not null)
                {
                    m_wu.Logout();
                }

                RemoveSessionAttribute(WebUser.NAME);
                //	Java: m_session.setMaxInactiveInterval(1) — a dictionary has no container timeout (see the remarks).
                m_session.Clear();	//	m_session.invalidate()
            }

            //	Forward to unsecure /
            var url = (m_info.Scheme ?? "") + "://" + (m_info.ServerName ?? "") + ":" + m_info.ServerPort
                + (m_info.ContextPath ?? ""); //@Trifon
            //	Java: WebUtil.createForwardPage(m_response, "Logout", url, 2) — the page writer is not ported (remarks).
            m_forwardPageTitle = "Logout";
            m_forwardPageDelaySec = 2;
            m_forwardPageURL = url;
            Log.Fine("Forward page: Logout - " + url + " (" + m_forwardPageDelaySec + "s)");
        }
        //	Send EMail				***	Send Password EMail Request
        else if ("SendEMail".Equals(m_mode, StringComparison.Ordinal))
        {
            Log.Info("** send mail");
            var wu = WebUser.Get(m_ctx, m_email);			//	find it
            m_wu = wu;
            if (!wu.IsEMailValid())
            {
                wu.SetPasswordMessage("EMail not found in system");
            }
            else
            {
                wu.SetPassword();		//	set password to current
                //
                var msg = SendEMail(MAILMSGTYPE_UserPassword, new object?[]{
                    (m_info.Scheme ?? "") + "://" + (m_info.ServerName ?? "") + ":" + m_info.ServerPort
                        + (m_info.ContextPath ?? ""), // @Trifon
                    wu.GetName(),
                    WebUtil.GetFrom(m_info.RemoteHost, m_info.RemoteAddr),
                    wu.GetPassword()});
                if (EMail.SENT_OK.Equals(msg, StringComparison.Ordinal))
                {
                    wu.SetPasswordMessage("EMail sent");
                }
                else
                {
                    wu.SetPasswordMessage("Problem sending EMail: " + msg);
                }
            }

            m_forward = GetLogin_RelURL();
        }	//	SendEMail
        //	Login
        else if ("Login".Equals(m_mode, StringComparison.Ordinal))
        {
            Log.Info("** login " + m_email + "/" + m_password);
            //	add Cookie
            AddSetCookieHeader(WebUtil.AddCookieWebUser(m_info.ContextPath, m_email, COOKIE_NAME));

            //	Always re-query
            var wu = WebUser.Get(m_ctx, m_email, m_password, false);
            m_wu = wu;
            wu.Login(m_password);
            //	Password valid
            if (wu.IsLoggedIn())
            {
                if (m_forward is null || m_forward.Equals(GetLogin_RelURL(), StringComparison.Ordinal))
                {
                    m_forward = "/index.jsp";
                }

                //	GAP: MSession.get(m_ctx, remoteAddr, remoteHost, m_session.getId())
                //		.setWebStoreSession(true) — MSession is not ported (see the type remarks).
            }
            else
            {
                m_forward = GetLogin_RelURL();
                Log.Fine("- PasswordMessage=" + wu.GetPasswordMessage());
            }

            //	Java: if (m_session == null) m_session = m_request.getSession(true) — the caller supplied the map.
            SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, wu));
        }	//	Login

        //	Login New
        else if ("LoginNew".Equals(m_mode, StringComparison.Ordinal))
        {
            Log.Info("** loginNew");
            AddSetCookieHeader(WebUtil.AddCookieWebUser(m_info.ContextPath, "", COOKIE_NAME));
            m_wu = WebUser.Get(m_ctx, "");
            m_forward = GetLogin_RelURL();
        }

        //	Submit - update/new Contact
        else if ("Submit".Equals(m_mode, StringComparison.Ordinal))
        {
            Log.Info("** submit " + m_email + "/" + m_password + " - AddrConf=" + m_addressConfirm);
            //	we have a record for address update
            if (m_wu is not null && m_wu.IsLoggedIn() && m_addressConfirm)	//	address update
            {
                //	Java has an empty statement here: keep the existing m_wu.
            }
            else	//	Submit - always re-load user record
            {
                m_wu = WebUser.Get(m_ctx, m_email, null, false); //	load w/o password check direct
            }

            //	Java keeps reading the field; the port keeps the same value in a local so the null-flow is explicit.
            var wu = m_wu!;
            //
            if (wu.GetAD_User_ID() != 0)		//	existing BPC
            {
                var passwordNew = WebUtil.GetParameter(m_request, "PasswordNew");
                if (passwordNew is null)
                {
                    passwordNew = "";
                }

                var passwordChange = passwordNew.Length > 0
                    && !passwordNew.Equals(m_password, StringComparison.Ordinal);
                if (m_addressConfirm || wu.Login(m_password))
                {
                    //	Create / set session
                    if (wu.IsLoggedIn())
                    {
                        //	GAP: MSession.get(m_ctx, remoteAddr, remoteHost, m_session.getId())
                        //		.setWebStoreSession(true) — MSession is not ported (see the type remarks).
                    }

                    //
                    if (passwordChange)
                    {
                        Log.Fine("- update Pwd " + m_email + ", Old=" + m_password + ", DB=" + wu.GetPassword()
                            + ", New=" + passwordNew);
                    }

                    if (UpdateFields(passwordChange))
                    {
                        if (passwordChange)
                        {
                            SetSessionAttribute(WebSessionCtx.HDR_MESSAGE, "Password changed");
                        }
                    }
                    else
                    {
                        m_forward = GetLogin_RelURL();
                        Log.Warning(" - update not done");
                    }
                }
                else
                {
                    m_forward = GetLogin_RelURL();
                    SetSessionAttribute(WebSessionCtx.HDR_MESSAGE, "Email/Password not correct");
                    Log.Warning(" - update not confirmed");
                }
            }
            else	//	new
            {
                Log.Fine("** new " + m_email + "/" + m_password);
                wu.SetEmail(m_email);
                wu.SetPassword(m_password);
                if (UpdateFields(true))
                {
                    if (wu.Login(m_password))
                    {
                        SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, wu));
                        //	Create / set session
                        //	GAP: MSession.get(m_ctx, remoteAddr, remoteHost, m_session.getId())
                        //		.setWebStoreSession(true) — MSession is not ported (see the type remarks).
                        ResendCode(wu);
                    }
                    else
                    {
                        m_forward = GetLogin_RelURL();
                    }
                }
                else
                {
                    Log.Fine("- failed - " + wu.GetSaveErrorMessage() + " - " + wu.GetPasswordMessage());
                    m_forward = GetLogin_RelURL();
                }
            }	//	new

            if (m_wu is not null)
            {
                SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, m_wu));
            }
        }	//	Submit

        else if ("email".Equals(m_mode, StringComparison.Ordinal))
        {
            var email = WebUtil.GetParameter(m_request, "EMail");
            if (email is null)
            {
                email = "";
            }

            email = email.Trim();

            var emailNew = WebUtil.GetParameter(m_request, "EMailNew");
            if (emailNew is null)
            {
                emailNew = "";
            }

            email = email.Trim();
            if ((emailNew.Length == 0) || (emailNew.Equals(email, StringComparison.Ordinal)))
            {
                SetMessage("New EMail invalid.");
                return false;
            }

            if (!WebUtil.IsEmailValid(emailNew))
            {
                SetMessage("New EMail invalid.");
                return false;
            }

            m_wu!.SetEmail(emailNew);
            m_wu!.Save();
            SetSessionAttribute(WebSessionCtx.HDR_MESSAGE, "EMail Address Changed");
            SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, m_wu));
        }

        else if ("password".Equals(m_mode, StringComparison.Ordinal))
        {
            if (m_wu is null)
            {
                Log.Warning("No web user");
                return false;
            }

            var wu = m_wu!;
            var password = WebUtil.GetParameter(m_request, "Password");
            if (password is null)
            {
                password = "";	//	null loads w/o check
            }

            password = password.Trim();

            if (!wu.Login(password))
            {
                SetMessage("Email/Password not correct");
                return false;
            }

            //	GAP: MSession.get(m_ctx, remoteAddr, remoteHost, m_session.getId()).setWebStoreSession(true)
            //		— MSession is not ported (see the type remarks).

            var passwordNew = WebUtil.GetParameter(m_request, "PasswordNew");
            if (passwordNew is null)
            {
                passwordNew = "";
            }

            password = password.Trim();
            if ((passwordNew.Length == 0) || (passwordNew.Equals(password, StringComparison.Ordinal)))
            {
                SetMessage("New Password invalid.");
                return false;
            }

            wu.SetPasswordMessage(null);
            wu.SetPassword(passwordNew);
            if (wu.GetPasswordMessage() is not null)
            {
                SetMessage("New Password invalid.");
                return false;
            }

            wu.Save();
            if (m_forward is null || m_forward.Equals(GetLogin_RelURL(), StringComparison.Ordinal))
            {
                m_forward = "/index.jsp";
            }

            SetSessionAttribute(WebSessionCtx.HDR_MESSAGE, "Password Changed");
            SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, wu));
        }

        else if ("address".Equals(m_mode, StringComparison.Ordinal))
        {
            m_wu!.SetC_Country_ID(WebUtil.GetParamOrNull(m_request, "C_Country_ID"));
            m_wu!.SetC_Region_ID(WebUtil.GetParamOrNull(m_request, "C_Region_ID"));
            m_wu!.SetRegionName(WebUtil.GetParamOrNull(m_request, "RegionName"));
            m_wu!.SetName(WebUtil.GetParamOrNull(m_request, "Name"));
            m_wu!.SetCompany(WebUtil.GetParamOrNull(m_request, "Company"));
            m_wu!.SetTitle(WebUtil.GetParamOrNull(m_request, "Title"));
            m_wu!.SetAddress(WebUtil.GetParamOrNull(m_request, "Address"));
            m_wu!.SetAddress2(WebUtil.GetParamOrNull(m_request, "Address2"));
            m_wu!.SetCity(WebUtil.GetParamOrNull(m_request, "City"));
            m_wu!.SetPostal(WebUtil.GetParamOrNull(m_request, "Postal"));
            m_wu!.SetPhone(WebUtil.GetParamOrNull(m_request, "Phone"));
            m_wu!.SetFax(WebUtil.GetParamOrNull(m_request, "Fax"));
            m_wu!.Save();
            SetSessionAttribute(WebSessionCtx.HDR_MESSAGE, "Contact Information Changed");
            SetSessionAttribute(WebInfo.NAME, new WebInfo(m_ctx, m_wu));
        }

        else if ("EMailVerify".Equals(m_mode, StringComparison.Ordinal))
        {
            if (m_wu is null)
            {
                Log.Warning("No web user");
                return false;
            }

            var wu = m_wu!;
            Log.Info(m_forward + " - " + wu);

            var cmd = WebUtil.GetParameter(m_request, "ReSend");
            if (cmd is not null && cmd.Length > 1)
            {
                ResendCode(wu);
            }
            else
            {
                wu.SetEMailVerifyCode(WebUtil.GetParameter(m_request, "VerifyCode"), m_info.RemoteAddr);
            }
        }

        else if ("bankaccountach".Equals(m_mode, StringComparison.Ordinal))
        {
            if (m_wu is null)
            {
                Log.Warning("No web user");
                return false;
            }

            var wu = m_wu!;
            Log.Info(m_forward + " - " + wu);

            var thisBPBankAccount = wu.GetBankAccount(true);
            //	As this sets bankaccountach
            thisBPBankAccount.IsACH = "Y";
            thisBPBankAccount.A_City = WebUtil.GetParamOrNull(m_request, "A_City");
            thisBPBankAccount.A_Name = WebUtil.GetParamOrNull(m_request, "A_Name");
            thisBPBankAccount.AccountNo = WebUtil.GetParamOrNull(m_request, "AccountNo");
            thisBPBankAccount.RoutingNo = WebUtil.GetParamOrNull(m_request, "RoutingNo");
            thisBPBankAccount.Save();
        }
        else
        {
            Log.Log(LogLevel.Warning, "Unknown request='" + m_mode + "'");
        }

        return true;
    }	//	action

    /// <summary>
    /// Set Message.
    /// </summary>
    /// <param name="newVal">New value.</param>
    public void SetMessage(string? newVal)
    {
        if (newVal is not null)
        {
            m_message = newVal;
        }
    }

    /// <summary>
    /// Get Message.
    /// </summary>
    /// <returns>Message.</returns>
    public string? GetMessage()
    {
        return m_message;
    }

    /// <summary>
    /// Set ForwardTo Parameter name.
    /// </summary>
    /// <param name="newVal">New value to look for.</param>
    public void SetP_ForwardTo(string? newVal)
    {
        if (newVal is not null)
        {
            m_P_ForwardTo = newVal;
        }
    }

    /// <summary>
    /// Get ForwardTo Parameter name.
    /// </summary>
    /// <returns>ForwardTo request parameter.</returns>
    public string GetP_ForwardTo()
    {
        return m_P_ForwardTo;
    }

    /// <summary>
    /// Set EMail Parameter name.
    /// </summary>
    /// <param name="newVal">New value to look for.</param>
    public void SetP_EMail(string? newVal)
    {
        if (newVal is not null)
        {
            m_P_EMail = newVal;
        }
    }

    /// <summary>
    /// Get EMail Parameter name.
    /// </summary>
    /// <returns>EMail request parameter.</returns>
    public string GetP_EMail()
    {
        return m_P_EMail;
    }

    /// <summary>
    /// Set Password Parameter name.
    /// </summary>
    /// <param name="newVal">New value to look for.</param>
    public void SetP_Password(string? newVal)
    {
        if (newVal is not null)
        {
            m_P_Password = newVal;
        }
    }

    /// <summary>
    /// Get Password Parameter name.
    /// </summary>
    /// <returns>Password request parameter.</returns>
    public string GetP_Password()
    {
        return m_P_Password;
    }

    /// <summary>
    /// Set SalesRep Parameter name.
    /// </summary>
    /// <param name="newVal">New value to look for.</param>
    public void SetP_SalesRep_ID(string? newVal)
    {
        if (newVal is not null)
        {
            m_P_SalesRep_ID = newVal;
        }
    }

    /// <summary>
    /// Get SalesRep Parameter name.
    /// </summary>
    /// <returns>SalesRep_ID request parameter.</returns>
    public string GetP_SalesRep_ID()
    {
        return m_P_SalesRep_ID;
    }

    /// <summary>
    /// Set Action/Mode Parameter name.
    /// </summary>
    /// <param name="newVal">New value to look for.</param>
    public void SetP_Action(string? newVal)
    {
        if (newVal is not null)
        {
            m_P_Action = newVal;
        }
    }

    /// <summary>
    /// Get Action/Mode Parameter name.
    /// </summary>
    /// <returns>Action/Mode request parameter.</returns>
    public string GetP_Action()
    {
        return m_P_Action;
    }

    /// <summary>
    /// Set Login Relative URL.
    /// </summary>
    /// <param name="newVal">New relative URL inside Domain to goto.</param>
    public void SetLogin_RelURL(string? newVal)
    {
        if (newVal is not null)
        {
            m_login_page = newVal;
        }
    }

    /// <summary>
    /// Get Login Relative URL.
    /// </summary>
    /// <returns>Login_RelURL request parameter.</returns>
    public string GetLogin_RelURL()
    {
        return m_login_page;
    }

    /// <summary>
    /// Set Update Page.
    /// </summary>
    /// <param name="newVal">New relative URL inside Domain to goto.</param>
    public void SetUpdate_page(string? newVal)
    {
        if (newVal is not null)
        {
            m_update_page = newVal;
        }
    }

    /// <summary>
    /// Get Update Page.
    /// </summary>
    /// <returns>Update page.</returns>
    public string GetUpdate_page()
    {
        return m_update_page;
    }

    /// <summary>
    /// Set Forward URL.
    /// </summary>
    /// <param name="newVal">New value.</param>
    public void SetForward(string? newVal)
    {
        if (newVal is not null)
        {
            m_forward = newVal;
        }
    }

    /// <summary>
    /// Get Forward.
    /// </summary>
    /// <returns>URL to forward request on to.</returns>
    public string? GetForward()
    {
        return m_forward;
    }

    /// <summary>
    /// Get SalesRep ID.
    /// </summary>
    /// <returns>SalesRep_ID of the SalesRep_ID in the Request.</returns>
    public string? GetSalesRep_ID()
    {
        return m_salesRep;
    }

    /// <summary>
    /// Set AddressConfirm.
    /// </summary>
    /// <param name="newVal">New addressConfirm.</param>
    public void SetAddressConfirm(bool newVal)
    {
        m_addressConfirm = newVal;
    }

    /// <summary>
    /// Get AddressConfirm.
    /// </summary>
    /// <returns>AddressConfirm.</returns>
    public bool GetAddressConfirm()
    {
        return m_addressConfirm;
    }

    /// <summary>
    /// Get WebUser.
    /// </summary>
    /// <returns>Web user.</returns>
    public WebUser? GetWebUser()
    {
        return m_wu;
    }

    /// <summary>
    /// Set Mode.
    /// </summary>
    /// <param name="t_mode">Mode.</param>
    public void SetMode(string? t_mode)
    {
        m_mode = t_mode;
    }

    /// <summary>
    /// Get Mode.
    /// </summary>
    /// <returns>Mode.</returns>
    public string? GetMode()
    {
        return m_mode;
    }

    /// <summary>
    /// Get the <c>Set-Cookie</c> header values collected for the caller's response (Java's <c>response.addCookie</c>).
    /// </summary>
    /// <returns>The cookie headers in call order.</returns>
    public IList<string> GetSetCookieHeaders()
    {
        return m_setCookieHeaders;
    }

    /// <summary>
    /// Get the logout forward page URL (Java passed it to <c>WebUtil.createForwardPage</c>).
    /// </summary>
    /// <returns>Forward URL, or <see langword="null"/> when no forward page was requested.</returns>
    public string? GetForwardPageURL()
    {
        return m_forwardPageURL;
    }

    /// <summary>
    /// Get the logout forward page title.
    /// </summary>
    /// <returns>Forward page title, or <see langword="null"/>.</returns>
    public string? GetForwardPageTitle()
    {
        return m_forwardPageTitle;
    }

    /// <summary>
    /// Get the logout forward page delay in seconds.
    /// </summary>
    /// <returns>Forward page delay in seconds (0 when no forward page was requested).</returns>
    public int GetForwardPageDelaySec()
    {
        return m_forwardPageDelaySec;
    }

    /**************************************************************************
     * 	Reproductions of the unported WebUtil members
     *************************************************************************/

    /// <summary>
    /// Reproduction of <c>WebUtil.updateFields(request, wu, updateEMailPwd)</c>.
    /// </summary>
    /// <param name="updateEMailPwd">If true, change email/password.</param>
    /// <returns>True if saved.</returns>
    /// <remarks>
    /// The ported <see cref="WebUtil"/> documents this member as out of scope while <c>WebUser</c> was not ported; the
    /// Java body is reproduced here verbatim (using <see cref="WebUtil.GetParameter(IDictionary{string,string}, string,
    /// string)"/> and <see cref="WebUtil.IsEmailValid"/>) so the registration/address/company write-through is intact.
    /// It should delegate to <see cref="WebUtil"/> once it gains the member.
    /// </remarks>
    private bool UpdateFields(bool updateEMailPwd)
    {
        //	Java dereferences the web user without a null check here (NullPointerException); the port keeps one alias so
        //	the null flow of the field is explicit.
        var wu = m_wu!;
        if (updateEMailPwd)
        {
            var s = WebUtil.GetParameter(m_request, "PasswordNew");
            wu.SetPasswordMessage(null);
            wu.SetPassword(s);
            if (wu.GetPasswordMessage() is not null)
            {
                return false;
            }

            //
            s = WebUtil.GetParameter(m_request, "EMail");
            if (s is null || !WebUtil.IsEmailValid(s))
            {
                wu.SetPasswordMessage("EMail Invalid");
                return false;
            }

            wu.SetEmail(s.Trim());
        }

        //
        var mandatory = new System.Text.StringBuilder();
        var field = WebUtil.GetParameter(m_request, "Name");
        if (field is not null && field.Length != 0)
        {
            wu.SetName(field.Trim());
        }
        else
        {
            mandatory.Append(" - Name");
        }

        field = WebUtil.GetParameter(m_request, "Company");
        if (field is not null && field.Length != 0)
        {
            wu.SetCompany(field);
        }

        field = WebUtil.GetParameter(m_request, "Title");
        if (field is not null && field.Length != 0)
        {
            wu.SetTitle(field);
        }

        //
        field = WebUtil.GetParameter(m_request, "Address");
        if (field is not null && field.Length != 0)
        {
            wu.SetAddress(field);
        }
        else
        {
            mandatory.Append(" - Address");
        }

        field = WebUtil.GetParameter(m_request, "Address2");
        if (field is not null && field.Length != 0)
        {
            wu.SetAddress2(field);
        }

        //
        field = WebUtil.GetParameter(m_request, "City");
        if (field is not null && field.Length != 0)
        {
            wu.SetCity(field);
        }
        else
        {
            mandatory.Append(" - City");
        }

        field = WebUtil.GetParameter(m_request, "Postal");
        if (field is not null && field.Length != 0)
        {
            wu.SetPostal(field);
        }
        else
        {
            mandatory.Append(" - Postal");
        }

        //	Set Country before Region for validation
        field = WebUtil.GetParameter(m_request, "C_Country_ID");
        if (field is not null && field.Length != 0)
        {
            wu.SetC_Country_ID(field);
        }

        field = WebUtil.GetParameter(m_request, "C_Region_ID");
        if (field is not null && field.Length != 0)
        {
            wu.SetC_Region_ID(field);
        }

        field = WebUtil.GetParameter(m_request, "RegionName");
        if (field is not null && field.Length != 0)
        {
            wu.SetRegionName(field);
        }

        //
        field = WebUtil.GetParameter(m_request, "Phone");
        if (field is not null && field.Length != 0)
        {
            wu.SetPhone(field);
        }

        field = WebUtil.GetParameter(m_request, "Phone2");
        if (field is not null && field.Length != 0)
        {
            wu.SetPhone2(field);
        }

        field = WebUtil.GetParameter(m_request, "C_BP_Group_ID");
        if (field is not null && field.Length != 0)
        {
            wu.SetC_BP_Group_ID(field);
        }

        field = WebUtil.GetParameter(m_request, "Fax");
        if (field is not null && field.Length != 0)
        {
            wu.SetFax(field);
        }

        //
        if (mandatory.Length > 0)
        {
            mandatory.Insert(0, "Enter Mandatory");
            wu.SetSaveErrorMessage(mandatory.ToString());
            return false;
        }

        return wu.Save();
    }	//	updateFields

    /// <summary>
    /// Reproduction of <c>WebUtil.resendCode(request, wu)</c>.
    /// </summary>
    /// <param name="wu">User.</param>
    /// <remarks>
    /// The Java body is kept; the sending itself is <see cref="SendEMail"/>, whose gap is documented there.
    /// </remarks>
    private void ResendCode(WebUser wu)
    {
        var msg = SendEMail(MAILMSGTYPE_UserVerification,
            new object?[]
            {
                m_info.ServerName,
                wu.GetName(),
                wu.GetEMailVerifyCode(),
            });
        if (EMail.SENT_OK.Equals(msg, StringComparison.Ordinal))
        {
            wu.SetPasswordMessage("EMail sent");
        }
        else
        {
            wu.SetPasswordMessage("Problem sending EMail: " + msg);
        }
    }	//	resendCode

    /// <summary>
    /// Reproduction of the <c>WebUtil.sendEMail</c> call: the caller-side data gathering of the Java code is kept and the
    /// send itself is the documented gap.
    /// </summary>
    /// <param name="msgType">Mail message type (see Java <c>MMailMsg.MAILMSGTYPE_*</c>).</param>
    /// <param name="parameter">Parameter array Java passes to <c>WebUtil.sendEMail</c>.</param>
    /// <returns>The send result (<see cref="EMail.SENT_OK"/>) or the error/gap text.</returns>
    /// <remarks>
    /// <c>WebUtil.sendEMail</c> is not ported: it reads the <c>W_Store</c> mail message and footer through
    /// <c>MStore</c>, assembles subject/message, calls <c>MStore.createEMail</c> and saves the <c>MUserMail</c> record
    /// (<c>MStore</c>/<c>MUserMail</c> are not ported; <see cref="WebUtil"/> documents the same gap). The Java parameter
    /// array is still built by the callers above, so the data flow is unchanged; this method only reports the gap instead
    /// of claiming a delivery.
    /// </remarks>
    private string SendEMail(string msgType, object?[] parameter)
    {
        Log.Warning("sendEMail: msgType=" + msgType + ", parameters=" + parameter.Length
            + " - " + SEND_EMAIL_NOT_PORTED);
        return SEND_EMAIL_NOT_PORTED;
    }

    /**************************************************************************
     * 	Servlet substitution helpers
     *************************************************************************/

    /// <summary>Reads a request parameter (Java <c>request.getParameter</c>).</summary>
    /// <param name="parameter">Parameter name.</param>
    /// <returns>Parameter value or <see langword="null"/>.</returns>
    private string? GetRequestParameter(string parameter)
    {
        return WebUtil.GetParameter(m_request, parameter);
    }

    /// <summary>Sets a session attribute (Java <c>session.setAttribute</c>).</summary>
    /// <param name="name">Attribute name.</param>
    /// <param name="value">Value.</param>
    private void SetSessionAttribute(string name, object? value)
    {
        m_session[name] = value;
    }

    /// <summary>Reads a session attribute (Java <c>session.getAttribute</c>).</summary>
    /// <param name="name">Attribute name.</param>
    /// <returns>Value or <see langword="null"/>.</returns>
    private object? GetSessionAttribute(string name)
    {
        return m_session.TryGetValue(name, out var value) ? value : null;
    }

    /// <summary>Removes a session attribute (Java <c>session.removeAttribute</c>).</summary>
    /// <param name="name">Attribute name.</param>
    private void RemoveSessionAttribute(string name)
    {
        m_session.Remove(name);
    }

    /// <summary>Records a <c>Set-Cookie</c> header value (Java <c>response.addCookie</c>).</summary>
    /// <param name="header">Header value.</param>
    private void AddSetCookieHeader(string header)
    {
        m_setCookieHeaders.Add(header);
    }
}
