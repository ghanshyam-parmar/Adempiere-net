using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;

namespace Compiere.Util;

/// <summary>
/// Web User Info.
/// Assumes that Email is a direct match.
/// <c>UPDATE AD_User SET EMail=TRIM(EMail) WHERE Email&lt;&gt;TRIM(EMail)</c>
/// Port of <c>org.compiere.util.WebUser</c> (1,096 lines).
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?;
/// <c>PreparedStatement.setInt/setString</c> → the parameter array of
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/> (the port's statement binds when it is
/// created); <c>java.lang.StringBuffer</c> → <see cref="StringBuilder"/>; <c>System.currentTimeMillis()</c> →
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>; <c>NumberFormatException</c> → <see cref="FormatException"/>
/// (both are caught by the Java <c>catch (Exception)</c> blocks, which the port keeps).
/// <para>
/// Substitutions for the absent servlet/API classes (deliberately not invented):
/// <list type="bullet">
/// <item><c>get(HttpServletRequest)</c>: Java reads <c>request.getSession(false)</c> and the session attribute
/// <see cref="NAME"/>. The request is reduced to the caller-owned session map (the same substitution as
/// <c>WebEnv</c>/<c>WebSessionCtx</c>): a <see langword="null"/> map is Java's absent session and therefore yields
/// <see langword="null"/>; otherwise the attribute is read from the map.</item>
/// <item><c>Env.setContext(ctx, "#AD_User_ID", int)</c> → <see cref="SetContext"/>: the ported <see cref="Env"/> has no
/// <c>setContext</c>, so the Java overload body is reproduced at the end of this class (the same temporary pattern as
/// <c>Login</c>/<c>WebSessionCtx</c>).</item>
/// <item><c>MBPBankAccount</c>: not ported. <c>MBPartner.getBankAccounts</c> became
/// <see cref="MBPartner.GetBankAccounts(bool)"/>, which returns <see cref="PO"/> rows read from
/// <c>C_BP_BankAccount</c>. <see cref="GetBankAccount(bool)"/> therefore returns the generated
/// <see cref="X_C_BP_BankAccount"/> row: a found <see cref="PO"/> is reloaded as that row by ID, and a missing account is
/// created as that row with the exact column values of the Java <c>MBPBankAccount(ctx, bp, bpc, location)</c>
/// constructor (including <c>setIsACH(false)</c> and the A_* address fields). Nothing else of <c>MBPBankAccount</c> is
/// used by this class.</item>
/// <item><c>MBPartner.SOCREDITSTATUS_AD_Reference_ID</c> is declared by the Java generated <c>X_C_BPartner</c>, which the
/// C# generator does not emit (it emits no reference-list constants); the Java value (289) is declared here as
/// <see cref="SOCREDITSTATUS_AD_Reference_ID"/>. The ported <see cref="MBPartner"/> already declares the
/// <c>SOCREDITSTATUS_*</c> code constants, which are used here.</item>
/// <item>The Java instance logger <c>CLogger.getCLogger(getClass())</c> → the static <see cref="Log"/> of this class
/// (the port's <see cref="CLogger"/> is already per-name/type, and no behaviour depends on the instance identity).</item>
/// <item><c>isCustomer()/setIsCustomer(boolean)</c> and the other flag accessors: the generated C# row exposes the
/// <c>CHAR(1)</c> database columns as <see cref="string"/> ("Y"/"N"), so the Java boolean is replaced by the
/// <c>"Y"</c>/<c>"N"</c> flag text (the value Java's generated <c>X_C_BPartner</c> stores/reads) and reads compare with
/// <c>"Y"</c>.</item>
/// <item><c>MBPartner.getC_BPartner_ID()/getM_PriceList_ID()</c>: <c>getM_PriceList_ID</c> is an override of the
/// generated getter in Java and is ported as <see cref="MBPartner.GetM_PriceList_ID"/> (C# cannot override the
/// generated property); the C_BPartner_ID column is the generated row property.</item>
/// </list>
/// </para>
/// </remarks>
public class WebUser
{
    /// <summary>
    /// Value of the Java generated <c>X_C_BPartner.SOCREDITSTATUS_AD_Reference_ID</c> (the C# generator does not emit
    /// reference-list constants).
    /// </summary>
    private const int SOCREDITSTATUS_AD_Reference_ID = 289;

    /// <summary>Short term Cache for immediate re-query/post (hit rate 20%).</summary>
    private static WebUser? s_cache = null;

    /// <summary>Attribute Name - also in JSPs.</summary>
    public const string NAME = "webUser";

    /// <summary>Logging.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebUser));

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Business partner.</summary>
    private MBPartner m_bp = null!;

    /// <summary>Business partner contact (Java's <c>m_bpc</c>).</summary>
    private MUser m_bpc = null!;

    /// <summary>Business partner location.</summary>
    private MBPartnerLocation m_bpl = null!;

    /// <summary>Location.</summary>
    private MLocation m_loc = null!;

    /// <summary>Password OK.</summary>
    private bool m_passwordOK = false;

    /// <summary>Password message.</summary>
    private string? m_passwordMessage;

    /// <summary>Save error message.</summary>
    private string? m_saveErrorMessage;

    /// <summary>Client.</summary>
    private readonly int m_AD_Client_ID = 0;

    /// <summary>Logged in.</summary>
    private bool m_loggedIn = false;

    /// <summary>
    /// Get from request (Java <c>get(HttpServletRequest)</c>).
    /// </summary>
    /// <param name="session">Session map (Java's <c>request.getSession(false)</c>).</param>
    /// <returns>Web user if exists.</returns>
    public static WebUser? Get(IDictionary<string, object?>? session)
    {
        if (session is null)
        {
            return null;
        }

        return session.TryGetValue(NAME, out var value) ? value as WebUser : null;
    }   //	get

    /// <summary>
    /// Get user unconditional from cache.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="email">Email.</param>
    /// <returns>Web user.</returns>
    public static WebUser Get(IDictionary<string, object?> ctx, string? email)
    {
        return Get(ctx, email, null, true);
    }   //	get

    /// <summary>
    /// Get user.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="email">Email.</param>
    /// <param name="password">Optional password.</param>
    /// <param name="useCache">Use cache.</param>
    /// <returns>Web user.</returns>
    public static WebUser Get(IDictionary<string, object?> ctx, string? email, string? password, bool useCache)
    {
        if (!useCache)
        {
            s_cache = null;
        }

        if (s_cache is not null && email is not null && email.Equals(s_cache.GetEmail(), StringComparison.Ordinal))
        {
            //	if password is null, don't check it
            if (password is null || password.Equals(s_cache.GetPassword(), StringComparison.Ordinal))
            {
                return s_cache;
            }

            s_cache.SetPasswordOK(false, null);
            return s_cache;
        }

        s_cache = new WebUser(ctx, email, password);
        return s_cache;
    }   //	get

    /// <summary>
    /// Get user unconditional (from cache).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_User_ID">BP Contact.</param>
    /// <returns>Web user.</returns>
    public static WebUser Get(IDictionary<string, object?> ctx, int AD_User_ID)
    {
        if (s_cache is not null && s_cache.GetAD_User_ID() == AD_User_ID)
        {
            return s_cache;
        }

        s_cache = new WebUser(ctx, AD_User_ID, null);
        return s_cache;
    }   //	get

    /// <summary>
    /// Load User with password.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="email">Email.</param>
    /// <param name="password">Password.</param>
    private WebUser(IDictionary<string, object?> ctx, string? email, string? password)
    {
        m_ctx = ctx;
        m_AD_Client_ID = Env.GetAD_Client_ID(ctx);
        Load(email, password);
    }	//	WebUser

    /// <summary>
    /// Load User with password.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_User_ID">BP Contact.</param>
    /// <param name="trxName">Transaction (unused, exactly as in Java).</param>
    private WebUser(IDictionary<string, object?> ctx, int AD_User_ID, string? trxName)
    {
        m_ctx = ctx;
        m_AD_Client_ID = Env.GetAD_Client_ID(ctx);
        Load(AD_User_ID);
    }	//	WebUser

    /// <summary>
    /// Load Contact.
    /// </summary>
    /// <param name="email">Email.</param>
    /// <param name="password">Optional password.</param>
    private void Load(string? email, string? password)
    {
        Log.Info(email + " - AD_Client_ID=" + m_AD_Client_ID);
        var sql = "SELECT * "
            + "FROM AD_User "
            + "WHERE AD_Client_ID=?"
            + " AND TRIM(EMail)=?";
        email ??= "";

        try
        {
            using var statement = DB.PrepareStatement(sql, new List<object?> { m_AD_Client_ID, email.Trim() }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_bpc = new MUser(m_ctx, reader, null);
                Log.Fine("Found BPC=" + m_bpc);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //	Check Password
        m_passwordOK = false;
        /**	User has no password
        if (m_bpc != null && m_bpc.getPassword() == null)
        {
            if (password != null)
                m_bpc.setPassword(password);
            m_passwordOK = true;
        }	**/
        //	We have a password
        if (m_bpc is not null && password is not null && AuthenticateHash(password))
        {
            m_passwordOK = true;
        }

        if (m_passwordOK || m_bpc is null)
        {
            m_passwordMessage = null;
        }
        else
        {
            SetPasswordOK(false, password);
        }

        //	Load BPartner
        if (m_bpc is not null)
        {
            m_bp = new MBPartner(m_ctx, m_bpc.C_BPartner_ID, null);
            Log.Fine("Found BP=" + m_bp);
        }
        else
        {
            m_bp = null!;
        }

        //	Load Loacation
        if (m_bpc is not null)
        {
            if (m_bpc.C_BPartner_Location_ID != 0)
            {
                m_bpl = new MBPartnerLocation(m_ctx, m_bpc.C_BPartner_Location_ID, null);
                Log.Fine("Found BPL=" + m_bpl);
            }
            else
            {
                var bpls = m_bp.GetLocations(false);
                if (bpls is not null && bpls.Length > 0)
                {
                    m_bpl = bpls[0];
                    Log.Fine("Found BPL=" + m_bpl);
                }
            }

            if (m_bpl is not null)
            {
                m_loc = MLocation.Get(m_ctx, m_bpl.C_Location_ID, null)!;
                Log.Fine("Found LOC=" + m_loc);
            }
            else
            {
                m_loc = null!;
            }
        }
        else
        {
            m_bpl = null!;
            m_loc = null!;
        }

        //	Make sure that all entities exist
        if (m_bpc is null)
        {
            m_bpc = new MUser(m_ctx, 0, null);
            m_bpc.SetEMail(email);
            m_bpc.SetPassword(password);
        }

        if (m_bp is null)
        {
            m_bp = new MBPartner(m_ctx); //	template
            m_bp.IsCustomer = "Y";
        }

        if (m_bpl is null)
        {
            m_bpl = new MBPartnerLocation(m_bp);
        }

        if (m_loc is null)
        {
            m_loc = new MLocation(m_ctx, 0, null);
        }

        //
        Log.Config(m_bp + " - " + m_bpc);
    }	//	load

    /// <summary>
    /// Load Contact.
    /// </summary>
    /// <param name="AD_User_ID">BP Contact.</param>
    private void Load(int AD_User_ID)
    {
        Log.Info("ID=" + AD_User_ID + ", AD_Client_ID=" + m_AD_Client_ID);
        var sql = "SELECT * "
            + "FROM AD_User "
            + "WHERE AD_Client_ID=?"
            + " AND AD_User_ID=?";

        try
        {
            using var statement = DB.PrepareStatement(sql, new List<object?> { m_AD_Client_ID, AD_User_ID }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                m_bpc = new MUser(m_ctx, reader, null);
                Log.Fine("= found BPC=" + m_bpc);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //	Password not entered
        m_passwordOK = false;
        m_loggedIn = false;

        //	Load BPartner
        if (m_bpc is not null)
        {
            m_bp = new MBPartner(m_ctx, m_bpc.C_BPartner_ID, null);
            Log.Fine("= Found BP=" + m_bp);
        }
        else
        {
            m_bp = null!;
        }

        //	Load Loacation
        if (m_bpc is not null)
        {
            if (m_bpc.C_BPartner_Location_ID != 0)
            {
                m_bpl = new MBPartnerLocation(m_ctx, m_bpc.C_BPartner_Location_ID, null);
                Log.Fine("= Found BPL=" + m_bpl);
            }
            else
            {
                var bpls = m_bp.GetLocations(false);
                if (bpls is not null && bpls.Length > 0)
                {
                    m_bpl = bpls[0];
                    Log.Fine("= Found BPL=" + m_bpl);
                }
            }

            if (m_bpl is not null)
            {
                m_loc = MLocation.Get(m_ctx, m_bpl.C_Location_ID, null)!;
                Log.Fine("= Found LOC=" + m_loc);
            }
            else
            {
                m_loc = null!;
            }
        }
        else
        {
            m_bpl = null!;
            m_loc = null!;
        }

        //	Make sure that all entities exist
        if (m_bpc is null)
        {
            m_bpc = new MUser(m_ctx, 0, null);
            m_bpc.SetEMail("?");
            m_bpc.SetPassword("?");
        }

        if (m_bp is null)
        {
            m_bp = new MBPartner(m_ctx); //	template
            m_bp.IsCustomer = "Y";
        }

        if (m_bpl is null)
        {
            m_bpl = new MBPartnerLocation(m_bp);
        }

        if (m_loc is null)
        {
            m_loc = new MLocation(m_ctx, 0, null);
        }

        //
        Log.Info("= " + m_bp + " - " + m_bpc);
    }	//	load

    /// <summary>
    /// Return Valid.
    /// </summary>
    /// <returns>True if found.</returns>
    public bool IsValid()
    {
        if (m_bpc is null)
        {
            return false;
        }

        var ok = m_bpc.AD_User_ID != 0;
        return ok;
    }	//	isValid

    /// <summary>
    /// Return Email Validation.
    /// </summary>
    /// <returns>True if email is valid.</returns>
    public bool IsEMailValid()
    {
        if (m_bpc is null || !WebUtil.Exists(GetEmail()))
        {
            Log.Fine(GetEmail() + ", bpc=" + m_bpc);
            return false;
        }

        //
        var ok = m_bpc.AD_User_ID != 0
            && m_bpc.IsEMailValid();
        if (!ok)
        {
            Log.Fine(GetEmail()
                + ", ID=" + m_bpc.AD_User_ID
                + ", Online=" + m_bpc.IsOnline()
                + ", EMailValid=" + m_bpc.IsEMailValid());
        }

        return ok;
    }	//	isEMailValid

    /// <summary>
    /// Return Email Verification (reply).
    /// </summary>
    /// <returns>True if reply received.</returns>
    public bool IsEMailVerified()
    {
        return m_bpc is not null
            && m_bpc.IsEMailVerified();
    }	//	isEMailVerified

    /// <summary>
    /// Info.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("WebUser[");
        sb.Append(GetEmail())
            .Append(",LoggedIn=").Append(m_loggedIn)
            .Append(',').Append(m_bpc)
            .Append(",PasswordOK=").Append(m_passwordOK)
            .Append(",Valid=").Append(IsValid())
            .Append(" - ").Append(m_bp).Append("Customer=").Append(IsCustomer())
            .Append(']');
        return sb.ToString();
    }	//	toString

    /**************************************************************************
     * 	Save BPartner Objects
     ************************************************************************/

    /// <summary>
    /// Save BPartner Objects.
    /// </summary>
    /// <returns>True if saved.</returns>
    public bool Save()
    {
        m_saveErrorMessage = null;
        Log.Info("BP.Value=" + m_bp.Value + ", Name=" + m_bp.Name);
        try
        {
            //	check if BPartner exists	***********************************
            if (m_bp.C_BPartner_ID == 0)
            {
                var sql = "SELECT * FROM C_BPartner WHERE AD_Client_ID=? AND Value=?";
                try
                {
                    using var statement = DB.PrepareStatement(sql,
                        new List<object?> { m_AD_Client_ID, m_bp.Value }, null);
                    using var reader = statement.ExecuteReader();
                    if (reader.Read())
                    {
                        m_bp = new MBPartner(m_ctx, m_bpc.C_BPartner_ID, null);
                        Log.Fine("BP loaded =" + m_bp);
                    }
                }
                catch (Exception e)
                {
                    Log.Log(LogLevel.Severe, "save-check", e);
                }
            }

            //	save BPartner			***************************************
            if (m_bp.Name is null || m_bp.Name.Length == 0)
            {
                m_bp.Name = m_bpc.Name;
            }

            if (m_bp.Value is null || m_bp.Value.Length == 0)
            {
                m_bp.Value = m_bpc.EMail;
            }

            Log.Fine("BP=" + m_bp);
            if (!m_bp.Save())
            {
                m_saveErrorMessage = "Could not save Business Partner";
                return false;
            }

            //	save Location			***************************************
            Log.Fine("LOC=" + m_loc);
            m_loc.Save();

            //	save BP Location		***************************************
            if (m_bpl.C_BPartner_ID != m_bp.C_BPartner_ID)
            {
                //	Java: m_bpl.setC_BPartner_ID(...) — the generated C# column is getter-only, so the same
                //	unchecked value set is expressed with PO.Set_ValueOfColumn (see the type remarks).
                m_bpl.Set_ValueOfColumn(X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID, m_bp.C_BPartner_ID);
            }

            if (m_bpl.C_Location_ID != m_loc.C_Location_ID)
            {
                m_bpl.C_Location_ID = m_loc.C_Location_ID;
            }

            Log.Fine("BPL=" + m_bpl);
            if (!m_bpl.Save())
            {
                m_saveErrorMessage = "Could not save Location";
                return false;
            }

            //	save Contact			***************************************
            if (m_bpc.C_BPartner_ID != m_bp.C_BPartner_ID)
            {
                m_bpc.C_BPartner_ID = m_bp.C_BPartner_ID;
            }

            if (m_bpc.C_BPartner_Location_ID != m_bpl.C_BPartner_Location_ID)
            {
                m_bpc.C_BPartner_Location_ID = m_bpl.C_BPartner_Location_ID;
            }

            Log.Fine("BPC=" + m_bpc);
            if (!m_bpc.Save())
            {
                m_saveErrorMessage = "Could not save Contact";
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "save", ex);
            m_saveErrorMessage = ex.ToString();
            return false;
        }

        //
        return true;
    }	//	save

    /// <summary>
    /// Set Save Error Message.
    /// </summary>
    /// <param name="msg">Message.</param>
    public void SetSaveErrorMessage(string? msg)
    {
        m_saveErrorMessage = msg;
    }

    /// <summary>
    /// Get Save Error Message.
    /// </summary>
    /// <returns>Message.</returns>
    public string? GetSaveErrorMessage()
    {
        return m_saveErrorMessage;
    }

    /**************************************************************************
     * 	Get EMail address.
     * 	used as jsp parameter
     ************************************************************************/

    /// <summary>
    /// Get EMail address.
    /// </summary>
    /// <returns>Email address of contact.</returns>
    public string? GetEmail()
    {
        return m_bpc.EMail;
    }

    /// <summary>
    /// Set EMail address.
    /// </summary>
    /// <param name="email">Email.</param>
    public void SetEmail(string? email)
    {
        m_bpc.SetEMail(email);
    }

    /// <summary>
    /// Get Name.
    /// </summary>
    /// <returns>Name.</returns>
    public string? GetName()
    {
        return m_bpc.Name;
    }

    /// <summary>
    /// Set Name.
    /// </summary>
    /// <param name="name">Name.</param>
    public void SetName(string? name)
    {
        m_bpc.Name = name;
    }

    /// <summary>
    /// Set login Value.
    /// </summary>
    /// <param name="value">Value.</param>
    public void SetValue(string? value)
    {
        m_bp.Value = value;
    }

    /// <summary>
    /// Get Title.
    /// </summary>
    /// <returns>Title.</returns>
    public string? GetTitle()
    {
        return m_bpc.Title;
    }

    /// <summary>
    /// Set Title.
    /// </summary>
    /// <param name="title">Title.</param>
    public void SetTitle(string? title)
    {
        m_bpc.Title = title;
    }

    /// <summary>
    /// Get Password.
    /// </summary>
    /// <returns>Password.</returns>
    public string GetPassword()
    {
        var pwd = m_bpc.Password;
        if (pwd is null || pwd.Length == 0)	//	if no password use time
        {
            pwd = CurrentTimeMillis();
        }

        return pwd;
    }	//	getPassword

    /// <summary>
    /// Check &amp; Save Password.
    /// </summary>
    public void SetPassword()
    {
        var pwd = m_bpc.Password;
        if ((pwd is null || pwd.Length == 0)	//	no password set
            && m_bpc.C_BPartner_ID != 0 && m_bpc.AD_User_ID != 0)	//	existing BPartner
        {
            pwd = CurrentTimeMillis();
            m_bpc.SetPassword(pwd);
            m_bpc.SaveEx();
        }
    }	//	setPassword

    /// <summary>
    /// Set Password.
    /// </summary>
    /// <param name="password">New password.</param>
    public void SetPassword(string? password)
    {
        if (password is null || password.Length == 0)
        {
            m_passwordMessage = "Enter Password";
        }

        m_bpc.SetPassword(password);
    }	//	setPassword

    /// <summary>
    /// Set Password OK.
    /// </summary>
    /// <param name="ok">Password valid.</param>
    /// <param name="password">Password.</param>
    private void SetPasswordOK(bool ok, string? password)
    {
        m_passwordOK = ok;
        if (ok)
        {
            m_passwordMessage = null;
        }
        else if (password is null || password.Length == 0)
        {
            m_passwordMessage = "Enter Password";
        }
        else
        {
            m_passwordMessage = "Invalid Password";
        }
    }	//	setPasswordOK

    /// <summary>
    /// Is Password OK.
    /// </summary>
    /// <returns>True if OK.</returns>
    public bool IsPasswordOK()
    {
        if (m_bpc is null || !WebUtil.Exists(m_bpc.Password))
        {
            return false;
        }

        return m_passwordOK;
    }	//	isPasswordOK

    /// <summary>
    /// Set Password Message.
    /// </summary>
    /// <returns>Error message or null.</returns>
    public string? GetPasswordMessage()
    {
        return m_passwordMessage;
    }	//	getPasswordMessage

    /// <summary>
    /// Set Password Message.
    /// </summary>
    /// <param name="passwordMessage">Message.</param>
    public void SetPasswordMessage(string? passwordMessage)
    {
        m_passwordMessage = passwordMessage;
    }	//	setPasswordMessage

    /// <summary>
    /// Log in with password.
    /// </summary>
    /// <param name="password">Password.</param>
    /// <returns>True if the user is logged in.</returns>
    public bool Login(string? password)
    {
        m_loggedIn = IsValid() 			//	we have a contact
                     && WebUtil.Exists(password) 	//	we have a password
                     && AuthenticateHash(password);
        SetPasswordOK(m_loggedIn, password);
        Log.Fine("success=" + m_loggedIn);
        if (m_loggedIn)
        {
            SetContext(m_ctx, "#AD_User_ID", GetAD_User_ID());
        }

        return m_loggedIn;
    }	//	isLoggedIn

    /// <summary>
    /// Verify a password against the contact hash.
    /// </summary>
    /// <param name="password">Password.</param>
    /// <returns>True if the hash matches.</returns>
    public bool AuthenticateHash(string? password)
    {
        return m_bpc.AuthenticateHash(password);
    }

    /// <summary>
    /// Log out.
    /// </summary>
    public void Logout()
    {
        m_loggedIn = false;
    }	//	isLoggedIn

    /// <summary>
    /// Is User Logged in.
    /// </summary>
    /// <returns>Is the user logged in.</returns>
    public bool IsLoggedIn()
    {
        return m_loggedIn;
    }	//	isLoggedIn

    /// <summary>
    /// Get Phone.
    /// </summary>
    /// <returns>Phone.</returns>
    public string? GetPhone()
    {
        return m_bpc.Phone;
    }

    /// <summary>
    /// Set Phone.
    /// </summary>
    /// <param name="phone">Phone.</param>
    public void SetPhone(string? phone)
    {
        m_bpc.Phone = phone;
    }

    /// <summary>
    /// Get Phone2.
    /// </summary>
    /// <returns>Phone2.</returns>
    public string? GetPhone2()
    {
        return m_bpc.Phone2;
    }

    /// <summary>
    /// Set Phone2.
    /// </summary>
    /// <param name="phone2">Phone2.</param>
    public void SetPhone2(string? phone2)
    {
        m_bpc.Phone2 = phone2;
    }

    /// <summary>
    /// Get Fax.
    /// </summary>
    /// <returns>Fax.</returns>
    public string? GetFax()
    {
        return m_bpc.Fax;
    }

    /// <summary>
    /// Set Fax.
    /// </summary>
    /// <param name="fax">Fax.</param>
    public void SetFax(string? fax)
    {
        m_bpc.Fax = fax;
    }

    /// <summary>
    /// Get Birthday.
    /// </summary>
    /// <returns>Birthday.</returns>
    public DateTime? GetBirthday()
    {
        return m_bpc.Birthday;
    }

    /// <summary>
    /// Set Birthday.
    /// </summary>
    /// <param name="birthday">Birthday.</param>
    public void SetBirthday(DateTime? birthday)
    {
        m_bpc.Birthday = birthday;
    }

    /// <summary>
    /// Get Tax ID.
    /// </summary>
    /// <returns>Tax ID.</returns>
    public string? GetTaxID()
    {
        return m_bp.TaxID;
    }

    /// <summary>
    /// Set Tax ID.
    /// </summary>
    /// <param name="taxID">Tax ID.</param>
    public void SetTaxID(string? taxID)
    {
        m_bp.TaxID = taxID;
    }

    /// <summary>
    /// Get Client.
    /// </summary>
    /// <returns>Client.</returns>
    public int GetAD_Client_ID()
    {
        return m_bpc.AD_Client_ID;
    }

    /// <summary>
    /// Get User.
    /// </summary>
    /// <returns>User.</returns>
    public int GetAD_User_ID()
    {
        return m_bpc.AD_User_ID;
    }

    /// <summary>
    /// Get Contact ID.
    /// </summary>
    /// <returns>Contact ID.</returns>
    public int GetContactID()
    {
        return GetAD_User_ID();
    }

    /// <summary>
    /// Get the underlying contact row.
    /// </summary>
    /// <returns>The <see cref="MUser"/> row this web user wraps (Java's <c>m_bpc</c>).</returns>
    /// <remarks>
    /// Port-only accessor: the ported <c>WebInfo</c> replaces the unported <c>WebUser</c> by <see cref="MUser"/>, so the
    /// classes that build a <c>WebInfo</c> from a web user need the same contact row instead of a second query.
    /// </remarks>
    public MUser GetBPC()
    {
        return m_bpc;
    }

    /*************************************************************************/

    /// <summary>
    /// Get Company Name.
    /// </summary>
    /// <returns>Company name.</returns>
    public string? GetCompany()
    {
        return m_bp.Name;
    }

    /// <summary>
    /// Set Company Name.
    /// </summary>
    /// <param name="company">Company.</param>
    public void SetCompany(string? company)
    {
        if (company is null)
        {
            m_bp.Name = m_bpc.Name;
        }
        else
        {
            m_bp.Name = company;
        }
    }

    /// <summary>
    /// Get Business Partner.
    /// </summary>
    /// <returns>Business partner ID.</returns>
    public int GetC_BPartner_ID()
    {
        return m_bp.C_BPartner_ID;
    }

    /// <summary>
    /// Get Business Partner ID.
    /// </summary>
    /// <returns>Business partner ID.</returns>
    public int GetBpartnerID()
    {
        return m_bp.C_BPartner_ID;
    }

    /// <summary>
    /// Get Price List.
    /// </summary>
    /// <returns>Price list ID.</returns>
    public int GetM_PriceList_ID()
    {
        return m_bp.GetM_PriceList_ID();
    }

    /*************************************************************************/

    /// <summary>
    /// Get BP Location ID.
    /// </summary>
    /// <returns>BP Location.</returns>
    public int GetC_BPartner_Location_ID()
    {
        return m_bpl.C_BPartner_Location_ID;
    }

    /**************************************************************************
     * 	Get Location
     ************************************************************************/

    /// <summary>
    /// Get Location.
    /// </summary>
    /// <returns>Location address.</returns>
    public string? GetAddress()
    {
        return m_loc.Address1;
    }

    /// <summary>
    /// Set Location.
    /// </summary>
    /// <param name="address">Address.</param>
    public void SetAddress(string? address)
    {
        m_loc.Address1 = address;
    }

    /// <summary>
    /// Get Address2.
    /// </summary>
    /// <returns>Address2.</returns>
    public string? GetAddress2()
    {
        return m_loc.Address2;
    }

    /// <summary>
    /// Set Address2.
    /// </summary>
    /// <param name="address2">Address2.</param>
    public void SetAddress2(string? address2)
    {
        m_loc.Address2 = address2;
    }

    /// <summary>
    /// Get City.
    /// </summary>
    /// <returns>City.</returns>
    public string? GetCity()
    {
        return m_loc.City;
    }

    /// <summary>
    /// Set City.
    /// </summary>
    /// <param name="city">City.</param>
    public void SetCity(string? city)
    {
        m_loc.City = city;
    }

    /// <summary>
    /// Get Postal.
    /// </summary>
    /// <returns>Postal.</returns>
    public string? GetPostal()
    {
        return m_loc.Postal;
    }

    /// <summary>
    /// Set Postal.
    /// </summary>
    /// <param name="postal">Postal.</param>
    public void SetPostal(string? postal)
    {
        m_loc.Postal = postal;
    }

    /**************************************************************************
     * 	Get (additional) Region name
     ************************************************************************/

    /// <summary>
    /// Get (additional) Region name.
    /// </summary>
    /// <returns>Location region name.</returns>
    public string? GetRegionName()
    {
        return m_loc.GetRegionName(false);
    }

    /// <summary>
    /// Set Region name.
    /// </summary>
    /// <param name="region">Region.</param>
    public void SetRegionName(string? region)
    {
        //	Java: m_loc.setRegionName(region) — the generated C# column property carries the same plain value set.
        m_loc.RegionName = region;
    }

    /// <summary>
    /// Get Region.
    /// </summary>
    /// <returns>Region ID.</returns>
    public int GetC_Region_ID()
    {
        return m_loc.C_Region_ID;
    }

    /// <summary>
    /// Get Region ID.
    /// </summary>
    /// <returns>Region ID as text.</returns>
    public string GetRegionID()
    {
        return GetC_Region_ID().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Set Region.
    /// </summary>
    /// <param name="C_Region_ID">Region ID.</param>
    public void SetC_Region_ID(int C_Region_ID)
    {
        m_loc.SetC_Region_ID(C_Region_ID);
    }

    /// <summary>
    /// Set Region from text.
    /// </summary>
    /// <param name="C_Region_ID">Region ID as text.</param>
    public void SetC_Region_ID(string? C_Region_ID)
    {
        try
        {
            if (C_Region_ID is null || C_Region_ID.Length == 0)
            {
                SetC_Region_ID(0);
            }
            else
            {
                SetC_Region_ID(int.Parse(C_Region_ID, CultureInfo.InvariantCulture));
            }
        }
        catch (Exception e)
        {
            SetC_Region_ID(0);
            Log.Log(LogLevel.Warning, C_Region_ID ?? "", e);
        }
    }

    /// <summary>
    /// Get Country name.
    /// </summary>
    /// <returns>Country name.</returns>
    public string? GetCountryName()
    {
        return m_loc.GetCountryName();
    }

    /// <summary>
    /// Set Country name (ignored).
    /// </summary>
    /// <param name="country">Country.</param>
    public void SetCountryName(string? country)
    {
        Log.Warning(country + " Ignored - C_Country_ID=" + m_loc.C_Country_ID);
        //	m_loc.setCountryName(country);
    }

    /// <summary>
    /// Get Country.
    /// </summary>
    /// <returns>Country ID.</returns>
    public int GetC_Country_ID()
    {
        return m_loc.C_Country_ID;
    }

    /// <summary>
    /// Get Country ID.
    /// </summary>
    /// <returns>Country ID as text.</returns>
    public string GetCountryID()
    {
        return GetC_Country_ID().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Set Country.
    /// </summary>
    /// <param name="C_Country_ID">Country ID.</param>
    public void SetC_Country_ID(int C_Country_ID)
    {
        m_loc.SetC_Country_ID(C_Country_ID);
    }

    /// <summary>
    /// Set Country from text.
    /// </summary>
    /// <param name="C_Country_ID">Country ID as text.</param>
    public void SetC_Country_ID(string? C_Country_ID)
    {
        try
        {
            if (C_Country_ID is null || C_Country_ID.Length == 0)
            {
                SetC_Country_ID(0);
            }
            else
            {
                SetC_Country_ID(int.Parse(C_Country_ID, CultureInfo.InvariantCulture));
            }
        }
        catch (Exception e)
        {
            SetC_Country_ID(0);
            Log.Log(LogLevel.Warning, C_Country_ID ?? "", e);
        }
    }

    /// <summary>
    /// Set BP Group.
    /// </summary>
    /// <param name="C_BP_Group_ID">BP Group ID.</param>
    public void SetC_BP_Group_ID(int C_BP_Group_ID)
    {
        m_bp.C_BP_Group_ID = C_BP_Group_ID;
    }

    /// <summary>
    /// Set BP Group from text.
    /// </summary>
    /// <param name="C_BP_Group_ID">BP Group ID as text.</param>
    public void SetC_BP_Group_ID(string? C_BP_Group_ID)
    {
        try
        {
            if (C_BP_Group_ID is null || C_BP_Group_ID.Length == 0)
            {
                SetC_BP_Group_ID(0);
            }
            else
            {
                SetC_BP_Group_ID(int.Parse(C_BP_Group_ID, CultureInfo.InvariantCulture));
            }
        }
        catch (Exception e)
        {
            SetC_BP_Group_ID(0);
            Log.Log(LogLevel.Warning, C_BP_Group_ID ?? "", e);
        }
    }

    /// <summary>
    /// Is Employee.
    /// </summary>
    /// <returns>True if employee.</returns>
    public bool IsEmployee()
    {
        return string.Equals(m_bp.IsEmployee, "Y", StringComparison.Ordinal);
    }

    /// <summary>
    /// Is Sales Rep.
    /// </summary>
    /// <returns>True if sales representative.</returns>
    public bool IsSalesRep()
    {
        return string.Equals(m_bp.IsSalesRep, "Y", StringComparison.Ordinal);
    }

    /// <summary>
    /// Is Customer.
    /// </summary>
    /// <returns>True if customer.</returns>
    public bool IsCustomer()
    {
        return string.Equals(m_bp.IsCustomer, "Y", StringComparison.Ordinal);
    }

    /// <summary>
    /// Set Customer.
    /// </summary>
    /// <param name="isCustomer">Customer.</param>
    public void SetIsCustomer(bool isCustomer)
    {
        m_bp.IsCustomer = isCustomer ? "Y" : "N";
    }

    /// <summary>
    /// Is Vendor.
    /// </summary>
    /// <returns>True if vendor.</returns>
    public bool IsVendor()
    {
        return string.Equals(m_bp.IsVendor, "Y", StringComparison.Ordinal);
    }

    /// <summary>
    /// Get Sales Rep.
    /// </summary>
    /// <returns>Sales representative ID.</returns>
    public int GetSalesRep_ID()
    {
        return m_bp.SalesRep_ID;
    }

    /// <summary>
    /// Has BP Access.
    /// </summary>
    /// <param name="BPAccessType">BP access type.</param>
    /// <param name="parameters">Parameters.</param>
    /// <returns>True if access.</returns>
    public bool HasBPAccess(string? BPAccessType, object?[]? parameters)
    {
        return m_bpc.HasBPAccess(BPAccessType, parameters);
    }

    /// <summary>
    /// Credit Status is Stop or Hold.
    /// Used in Asset download.
    /// </summary>
    /// <returns>True if Stop/Hold.</returns>
    public bool IsCreditStopHold()
    {
        return m_bp.IsCreditStopHold();
    }	//	isCreditStopHold

    /// <summary>
    /// Credit Status is Critical.
    /// Used in Web UI.
    /// </summary>
    /// <returns>True if Stop/Hold/Watch.</returns>
    public bool IsCreditCritical()
    {
        var status = m_bp.SOCreditStatus;
        return MBPartner.SOCREDITSTATUS_CreditStop.Equals(status, StringComparison.Ordinal)
            || MBPartner.SOCREDITSTATUS_CreditHold.Equals(status, StringComparison.Ordinal)
            || MBPartner.SOCREDITSTATUS_CreditWatch.Equals(status, StringComparison.Ordinal);
    }

    /// <summary>
    /// Credit Status Clear Text.
    /// Used in Web UI.
    /// </summary>
    /// <returns>Clear Text Credit Status.</returns>
    public string GetSOCreditStatus()
    {
        return MRefList.GetListName(m_ctx, SOCREDITSTATUS_AD_Reference_ID, m_bp.SOCreditStatus);
    }	//	getSOCreditStatus

    /**************************************************************************
     * 	Get BP Bank Account (or create it)
     ************************************************************************/

    /// <summary>
    /// Get BP Bank Account (or create it).
    /// </summary>
    /// <returns>Bank Account.</returns>
    public X_C_BP_BankAccount GetBankAccount()
    {
        return GetBankAccount(false);
    }

    /// <summary>
    /// Get BP Bank Account (or create it).
    /// </summary>
    /// <param name="requery">Requery data.</param>
    /// <returns>Bank Account.</returns>
    /// <remarks>
    /// Java returns <c>MBPBankAccount</c>, which is not ported; see the type remarks for the
    /// <see cref="X_C_BP_BankAccount"/> substitution.
    /// </remarks>
    public X_C_BP_BankAccount GetBankAccount(bool requery)
    {
        X_C_BP_BankAccount? retValue = null;
        //	Find Bank Account for exact User
        var bas = m_bp.GetBankAccounts(requery);
        for (var i = 0; i < bas.Length; i++)
        {
            if (bas[i].Get_ValueAsInt(bas[i].GetColumnIndex("AD_User_ID")) == GetAD_User_ID()
                && string.Equals(bas[i].Get_ValueAsString(bas[i].GetColumnIndex("IsActive")), "Y",
                    StringComparison.Ordinal))
            {
                //	Java reuses the MBPBankAccount instance; the port reloads the same row as the generated class.
                retValue = new X_C_BP_BankAccount(m_ctx, bas[i].GetID(), bas[i].Get_TrxName());
            }
        }

        //	create new
        if (retValue is null)
        {
            retValue = CreateBankAccount();
            retValue.AD_User_ID = GetAD_User_ID();
            retValue.SaveEx();
        }

        return retValue;
    }	//	getBankAccount

    /// <summary>
    /// Get EMail Verification Code.
    /// </summary>
    /// <returns>Verification code.</returns>
    public string GetEMailVerifyCode()
    {
        return m_bpc.GetEMailVerifyCode();
    }

    /// <summary>
    /// Check &amp; Set EMail Validation Code.
    /// </summary>
    /// <param name="code">Code.</param>
    /// <param name="info">Info.</param>
    public void SetEMailVerifyCode(string? code, string? info)
    {
        if (m_bpc.SetEMailVerifyCode(code, info))
        {
            SetPasswordMessage(null);
        }
        else
        {
            SetPasswordMessage("Invalid Code");
        }

        m_bpc.SaveEx();
    }	//	setEMailVerifyCode

    /**************************************************************************
     * 	Reproductions of unported dependencies
     ************************************************************************/

    /// <summary>
    /// Reproduction of the Java <c>MBPBankAccount(ctx, bp, bpc, location)</c> constructor.
    /// </summary>
    /// <returns>The new (unsaved) bank account row.</returns>
    /// <remarks>
    /// Java's constructor is <c>this(ctx, 0, bp.get_TrxName())</c> (which sets <c>IsACH=false</c> and
    /// <c>BPBankAcctUse=Both</c> for a new row), then copies the partner/contact/location data:
    /// <c>C_BPartner_ID</c>, <c>A_Name</c>, <c>A_EMail</c>, <c>A_Street</c>, <c>A_City</c>, <c>A_Zip</c>,
    /// <c>A_State</c> (<c>location.getRegionName(true)</c>) and <c>A_Country</c>. The generated
    /// <see cref="X_C_BP_BankAccount"/> row exposes every one of those columns; the two Java defaults without a generated
    /// constant are kept with the Java model's values.
    /// </remarks>
    private X_C_BP_BankAccount CreateBankAccount()
    {
        var bankAccount = new X_C_BP_BankAccount(m_ctx, 0, m_bp.Get_TrxName());
        bankAccount.IsACH = "N";		//	setIsACH(false)
        bankAccount.BPBankAcctUse = "B";	//	MBPBankAccount.BPBANKACCTUSE_Both
        //
        //	Java: setC_BPartner_ID(bp.getC_BPartner_ID()) — the generated C# column is getter-only, so the same unchecked
        //	value set is expressed with PO.Set_ValueOfColumn.
        bankAccount.Set_ValueOfColumn(X_C_BP_BankAccount.COLUMNNAME_C_BPartner_ID, m_bp.C_BPartner_ID);
        //
        bankAccount.A_Name = m_bpc.Name;
        bankAccount.A_EMail = m_bpc.EMail;
        //
        bankAccount.A_Street = m_loc.Address1;
        bankAccount.A_City = m_loc.City;
        bankAccount.A_Zip = m_loc.Postal;
        bankAccount.A_State = m_loc.GetRegionName(true);
        bankAccount.A_Country = m_loc.GetCountryName();
        return bankAccount;
    }

    /// <summary>
    /// Java <c>System.currentTimeMillis()</c> as text (Java's <c>String.valueOf(long)</c>).
    /// </summary>
    /// <returns>Milliseconds since the epoch as decimal text.</returns>
    private static string CurrentTimeMillis()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reproduction of <c>Env.setContext(Properties ctx, String context, int value)</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    /// <remarks>
    /// The ported <see cref="Env"/> exposes no <c>setContext</c>; this is the same temporary reproduction used by
    /// <c>Login</c>/<c>WebSessionCtx</c> and should be deleted once <see cref="Env"/> gains the member.
    /// </remarks>
    private static void SetContext(IDictionary<string, object?>? ctx, string? context, int value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        ctx[context] = value.ToString(CultureInfo.InvariantCulture);
    }	//	setContext
}	//	WebUser
