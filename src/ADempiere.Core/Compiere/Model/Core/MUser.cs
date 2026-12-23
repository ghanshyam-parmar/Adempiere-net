using System.Security.Cryptography;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model.Core;

/// <summary>
/// Business-partner user (contact and login).
/// Port of <c>org.compiere.model.MUser</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>javax.mail.internet.InternetAddress</c> → <see cref="EMailAddress"/> (validation happens in its constructor,
/// because Java's separate <c>validate()</c> has no counterpart).</item>
/// <item><c>java.security.SecureRandom</c> (SHA1PRNG) → <see cref="RandomNumberGenerator"/> for the 64-bit salt.</item>
/// <item>Java overrides the generated <c>setValue</c>/<c>setPassword</c> setters; C# properties cannot be overridden, so
/// the port exposes <see cref="SetValue"/> and <see cref="SetPassword"/> methods with the same logic, and
/// <c>beforeSave</c> uses them.</item>
/// <item>The notification-type constants live in <c>X_AD_User</c> in Java (not emitted by the generator), so they are
/// declared here with the Java values.</item>
/// </list>
/// </remarks>
public class MUser : X_AD_User
{
    private static readonly CCache<int, MUser> s_cache = new("AD_User", 30, 60);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MUser));

    /// <summary>Notification type: e-mail.</summary>
    public const string NOTIFICATIONTYPE_EMail = "E";

    /// <summary>Notification type: notice.</summary>
    public const string NOTIFICATIONTYPE_Notice = "N";

    /// <summary>Notification type: none.</summary>
    public const string NOTIFICATIONTYPE_None = "X";

    /// <summary>Notification type: e-mail plus notice.</summary>
    public const string NOTIFICATIONTYPE_EMailPlusNotice = "B";

    /// <summary>Notification type: social media.</summary>
    public const string NOTIFICATIONTYPE_SocialMedia = "S";

    /// <summary>Notification type: notice plus social media.</summary>
    public const string NOTIFICATIONTYPE_NoticePlusSocialMedia = "M";

    /// <summary>Notification type: e-mail plus social media.</summary>
    public const string NOTIFICATIONTYPE_EMailPlusSocialMedia = "F";

    /// <summary>Notification type: all possible means.</summary>
    public const string NOTIFICATIONTYPE_AllPossibleMeans = "A";

    private MRole[]? m_roles;
    private int m_rolesAD_Org_ID = -1;
    private bool? m_isAdministrator;
    private X_AD_UserBPAccess[]? m_bpAccess;
    private bool hashed;

    /// <summary>The users of a business partner.</summary>
    public static MUser[] GetOfBPartner(IDictionary<string, object?> ctx, int cBPartnerId)
        => GetOfBPartner(ctx, cBPartnerId, null);

    /// <summary>The users of a business partner, in a transaction.</summary>
    public static MUser[] GetOfBPartner(IDictionary<string, object?> ctx, int cBPartnerId, string? trxName)
        => [.. new Query(ctx, I_AD_User.Table_Name, "C_BPartner_ID=?", trxName)
            .SetParameters(cBPartnerId)
            .SetOnlyActiveRecords(true)
            .List<MUser>()];

    /// <summary>The users having a role.</summary>
    public static MUser[] GetWithRole(MRole role)
    {
        var list = new List<MUser>();
        const string Sql = "SELECT * FROM AD_User u "
                           + "WHERE u.IsActive='Y'"
                           + " AND EXISTS (SELECT * FROM AD_User_Roles ur "
                           + "WHERE ur.AD_User_ID=u.AD_User_ID AND ur.AD_Role_ID=? AND ur.IsActive='Y')";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID"))]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MUser(role.GetCtx(), reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return [.. list];
    }

    /// <summary>The cached user (0 loads the System record).</summary>
    public static MUser Get(IDictionary<string, object?> ctx, int adUserId)
    {
        var cached = s_cache.Get(adUserId);
        if (cached is null)
        {
            cached = new MUser(ctx, adUserId, null);
            if (adUserId == 0)
            {
                string? trxName = null;
                cached.Load(trxName); // load System record
            }

            s_cache.Put(adUserId, cached);
        }

        return cached;
    }

    /// <summary>The users matching a login name (Value or Name depending on the dictionary).</summary>
    public static List<MUser> GetUsers(IDictionary<string, object?> ctx, string? userName)
    {
        // Java checks M_Element for the IsLoginUser element; the port checks the dictionary column directly.
        var loginWithValue = MColumn.GetColumn_ID("AD_User", I_AD_User.COLUMNNAME_IsLoginUser) > 0;
        var userLogin = "Name";
        if (loginWithValue)
        {
            userLogin = "Value";
        }

        return new Query(ctx, Table_Name, userLogin + " = ?", null)
            .SetParameters(userName)
            .SetOnlyActiveRecords(true)
            .List<MUser>();
    }

    /// <summary>The current user.</summary>
    public static MUser Get(IDictionary<string, object?> ctx) => Get(ctx, Env.GetAD_User_ID(ctx));

    /// <summary>The name of a user, or "?".</summary>
    public static string GetNameOfUser(int adUserId)
    {
        var name = "?";
        const string Sql = "SELECT Name FROM AD_User WHERE AD_User_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, [adUserId]);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                name = reader.IsDBNull(0) ? "?" : reader.GetString(0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        return name;
    }

    /// <summary>Whether the user is a sales representative.</summary>
    public static bool IsSalesRep(int adUserId)
    {
        if (adUserId == 0)
        {
            return false;
        }

        const string Sql = "SELECT MAX(AD_User_ID) FROM AD_User u"
                           + " INNER JOIN C_BPartner bp ON (u.C_BPartner_ID=bp.C_BPartner_ID) "
                           + "WHERE bp.IsSalesRep='Y' AND AD_User_ID=?";
        var no = DB.GetSQLValue(null, Sql, adUserId);
        return no == adUserId;
    }

    /// <summary>Loads a user by ID.</summary>
    public MUser(IDictionary<string, object?> ctx, int adUserId, string? trxName = null)
        : base(ctx, adUserId, trxName) // 0 is also System
    {
        if (adUserId == 0)
        {
            IsFullBPAccess = "Y";
            NotificationType = NOTIFICATIONTYPE_EMail;
        }
    }

    /// <summary>Creates a user for a business partner.</summary>
    public MUser(X_C_BPartner partner)
        : this(partner.GetCtx(), 0, partner.Get_TrxName())
    {
        SetClientOrg(partner);
        Set_ValueNoCheck("C_BPartner_ID", partner.Get_ValueAsInt(partner.GetColumnIndex("C_BPartner_ID")));
        Name = partner.Name;
    }

    /// <summary>Creates a user from the current reader row.</summary>
    public MUser(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the login value with Java's derivation and character cleaning rules.</summary>
    public void SetValue(string? value)
    {
        if (Compiere.Util.Util.IsEmpty(value) && IsLoginUser == "Y")
        {
            if (IsWebstoreUser == "Y")
            {
                value = EMail;
            }

            // Get from name.
            if (Compiere.Util.Util.IsEmpty(value) && Name is not null)
            {
                value = Name;
            }
        }

        // For LDAP user.
        if (Compiere.Util.Util.IsEmpty(value))
        {
            value = LDAPUser;
        }

        // Replace bad characters.
        if (!Compiere.Util.Util.IsEmpty(value))
        {
            value = System.Text.RegularExpressions.Regex.Replace(value!, " ", "");
            value = System.Text.RegularExpressions.Regex.Replace(value,
                "[+^:&áàäéèëíìïóòöúùüñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$#*/]", "");
        }

        Value = value;
    }

    /// <summary>Sets the password, hashing it with the 64-bit salt (Java's override logic).</summary>
    public void SetPassword(string? password)
    {
        if (password is null)
        {
            Password = null;
            return;
        }

        if (hashed)
        {
            return;
        }

        hashed = true; // prevents double call from beforeSave

        try
        {
            // Uses a secure random, not a simple random.
            var bSalt = new byte[8];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(bSalt);
            }

            // Digest computation.
            var hash = SecureEngine.GetSHA512Hash(1000, password, bSalt);
            var sSalt = Secure.ConvertToHexString(bSalt);
            Password = hash;
            Set_ValueNoCheck("Salt", sSalt);
        }
        catch (Exception)
        {
            Password = password;
        }
    }

    /// <summary>Verifies a password against a hash/salt pair.</summary>
    public static bool AuthenticateHash(string? password, string? hash, string? salt)
    {
        try
        {
            return SecureEngine.GetSHA512Hash(1000, password, Secure.ConvertHexString(salt)) == hash;
        }
        catch (Exception)
        {
            throw new AdempiereException("Password hashing not supported by JVM");
        }
    }

    /// <summary>Computes the password hash for a salt.</summary>
    public static string GetHashPasword(string? password, string? salt)
    {
        try
        {
            return SecureEngine.GetSHA512Hash(1000, password, Secure.ConvertHexString(salt))!;
        }
        catch (Exception)
        {
            throw new AdempiereException("Password hashing not supported by JVM");
        }
    }

    /// <summary>Verifies a password against this user's stored hash.</summary>
    public bool AuthenticateHash(string? password)
    {
        // Always calculate to prevent timing-based attacks.
        var hash = Password ?? "0000000000000000";
        var salt = Salt ?? "0000000000000000";
        return AuthenticateHash(password, hash, salt);
    }

    /// <summary>The first name derived from the name.</summary>
    public string? GetFirstName() => GetName(Name, true);

    /// <summary>The last name derived from the name.</summary>
    public string? GetLastName() => GetName(Name, false);

    private static string? GetName(string? name, bool getFirst)
    {
        if (string.IsNullOrEmpty(name))
        {
            return "";
        }

        string? first = null;
        string? last = null;
        // Janke, Jorg R - Jorg R Janke; double names/titles are not handled gracefully.
        var lastFirst = name!.Contains(',', StringComparison.Ordinal);
        var tokens = lastFirst ? name.Split(',') : name.Split(' ');
        foreach (var token in tokens)
        {
            var s = token.Trim();
            if (string.IsNullOrEmpty(s))
            {
                continue;
            }

            if (lastFirst)
            {
                if (last is null)
                {
                    last = s;
                }
                else if (first is null)
                {
                    first = s;
                }
            }
            else
            {
                if (first is null)
                {
                    first = s;
                }
                else
                {
                    last = s;
                }
            }
        }

        if (getFirst)
        {
            return first?.Trim() ?? "";
        }

        return last?.Trim() ?? "";
    }

    /// <summary>Appends a description part.</summary>
    public void AddDescription(string? description)
    {
        if (string.IsNullOrEmpty(description))
        {
            return;
        }

        var descr = Description;
        if (string.IsNullOrEmpty(descr))
        {
            Description = description;
        }
        else
        {
            Description = descr + " - " + description;
        }
    }

    /// <inheritdoc />
    public override string ToString()
        => "MUser[" + GetID() + ",Name=" + Name + ",EMailUserID=" + EMailUser + "]";

    /// <summary>Whether the user can log on (has e-mail and password).</summary>
    public bool IsOnline() => EMail is not null && Password is not null;

    /// <summary>Sets the e-mail, invalidating its verification.</summary>
    public void SetEMail(string? email)
    {
        EMail = email;
        Set_ValueNoCheck("EMailVerifyDate", null);
    }

    /// <summary>The e-mail as an address object, or <see langword="null"/>.</summary>
    public EMailAddress? GetInternetAddress()
    {
        var email = EMail;
        if (string.IsNullOrEmpty(email))
        {
            return null;
        }

        try
        {
            return new EMailAddress(email, true);
        }
        catch (Exception ex)
        {
            Log.Warning(email + " - " + ex.Message);
        }

        return null;
    }

    private static string? ValidateEmail(EMailAddress? ia)
    {
        if (ia is null)
        {
            return "NoEmail";
        }

        // Java returns the address here; the DNS lookup below is unreachable code.
        return ia.Address;
    }

    /// <summary>Whether the e-mail address is valid.</summary>
    public bool IsEMailValid() => ValidateEmail(GetInternetAddress()) is not null;

    /// <summary>Whether the user can send e-mail.</summary>
    public bool IsCanSendEMail()
    {
        var s = EMailUser;
        if (string.IsNullOrEmpty(s))
        {
            return false;
        }

        // If SMTP authorization is not required, do not check the password (teo_sarca [ 1723309 ]).
        if (!MClient.Get(GetCtx()).IsSmtpAuthorization())
        {
            return true;
        }

        s = EMailUserPW;
        return !string.IsNullOrEmpty(s);
    }

    /// <summary>The e-mail verification code.</summary>
    public string GetEMailVerifyCode()
    {
        var code = Get_ValueAsInt(GetColumnIndex("AD_User_ID")) + (Name?.GetHashCode(StringComparison.Ordinal) ?? 0);
        return "C" + Math.Abs(code) + "C";
    }

    /// <summary>Verifies the e-mail verification code.</summary>
    public bool SetEMailVerifyCode(string? code, string? info)
    {
        var ok = code is not null && code == GetEMailVerifyCode();
        Set_ValueNoCheck("EMailVerifyDate", ok ? DateTime.Now : null);
        Set_ValueNoCheck("EMailVerify", info);
        return ok;
    }

    /// <summary>Whether the e-mail was verified.</summary>
    public bool IsEMailVerified()
        => EMailVerifyDate is not null && !string.IsNullOrEmpty(EMailVerify);

    /// <summary>Whether notifications go by e-mail.</summary>
    public bool IsNotificationEMail()
    {
        var s = NotificationType;
        return s is null || NOTIFICATIONTYPE_EMail.Equals(s)
               || NOTIFICATIONTYPE_EMailPlusNotice.Equals(s)
               || NOTIFICATIONTYPE_EMailPlusSocialMedia.Equals(s)
               || NOTIFICATIONTYPE_AllPossibleMeans.Equals(s);
    }

    /// <summary>Whether notifications go by notice.</summary>
    public bool IsNotificationNote()
    {
        var s = NotificationType;
        return s is not null && (NOTIFICATIONTYPE_Notice.Equals(s)
                                 || NOTIFICATIONTYPE_EMailPlusNotice.Equals(s)
                                 || NOTIFICATIONTYPE_NoticePlusSocialMedia.Equals(s)
                                 || NOTIFICATIONTYPE_AllPossibleMeans.Equals(s));
    }

    /// <summary>Whether notifications go by social media.</summary>
    public bool IsNotificationSocialMedia()
    {
        var s = NotificationType;
        return s is not null && (NOTIFICATIONTYPE_SocialMedia.Equals(s)
                                 || NOTIFICATIONTYPE_EMailPlusSocialMedia.Equals(s)
                                 || NOTIFICATIONTYPE_NoticePlusSocialMedia.Equals(s)
                                 || NOTIFICATIONTYPE_AllPossibleMeans.Equals(s));
    }

    /// <summary>The roles of the user for an organization.</summary>
    public MRole[] GetRoles(int adOrgId)
    {
        if (m_roles is not null && m_rolesAD_Org_ID == adOrgId)
        {
            return m_roles;
        }

        var list = new List<MRole>();
        // 2007-06-08, matthiasO: also include roles that delegate org access to the user level.
        const string Sql = "SELECT * FROM AD_Role r "
                           + "WHERE r.IsActive='Y'"
                           + " AND EXISTS (SELECT * FROM AD_User_Roles ur"
                           + " WHERE r.AD_Role_ID=ur.AD_Role_ID AND ur.IsActive='Y' AND ur.AD_User_ID=?) "
                           + " AND ("
                           + " ("
                           + " r.IsAccessAllOrgs = 'N' AND r.IsUseUserOrgAccess <> 'Y'"
                           + " AND EXISTS (SELECT * FROM AD_Role_OrgAccess ro"
                           + " WHERE r.AD_Role_ID=ro.AD_Role_ID AND ro.IsActive='Y' AND ro.AD_Org_ID=?)"
                           + " ) OR "
                           + " ("
                           + " r.IsAccessAllOrgs = 'N' AND r.IsUseUserOrgAccess = 'Y'"
                           + " AND EXISTS (SELECT * FROM AD_User_OrgAccess uo"
                           + " WHERE uo.AD_User_ID=? AND uo.IsActive='Y' AND uo.AD_Org_ID=?)"
                           + " ) OR "
                           + " ("
                           + " r.IsAccessAllOrgs = 'Y'"
                           + " ) "
                           + " ) "
                           + "ORDER BY AD_Role_ID";
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [Get_ValueAsInt(GetColumnIndex("AD_User_ID")), adOrgId,
                    Get_ValueAsInt(GetColumnIndex("AD_User_ID")), adOrgId], Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new MRole(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        m_rolesAD_Org_ID = adOrgId;
        m_roles = [.. list];
        return m_roles;
    }

    /// <summary>Whether the user is an administrator (owns role id 0).</summary>
    public bool IsAdministrator()
    {
        if (m_isAdministrator is null)
        {
            m_isAdministrator = false;
            foreach (var role in GetRoles(0))
            {
                if (role.Get_ValueAsInt(role.GetColumnIndex("AD_Role_ID")) == 0)
                {
                    m_isAdministrator = true;
                    break;
                }
            }
        }

        return m_isAdministrator.Value;
    }

    /// <summary>Whether the user has the given BP access type.</summary>
    public bool HasBPAccess(string? bpAccessType, object?[]? parameters)
    {
        if (IsFullBPAccess == "Y")
        {
            return true;
        }

        foreach (var access in GetBPAccess(false))
        {
            if (access.BPAccessType == bpAccessType)
            {
                return true;
            }
        }

        _ = parameters;
        return false;
    }

    /// <summary>The BP access records of the user.</summary>
    public X_AD_UserBPAccess[] GetBPAccess(bool requery)
    {
        if (m_bpAccess is not null && !requery)
        {
            return m_bpAccess;
        }

        const string Sql = "SELECT * FROM AD_UserBPAccess WHERE AD_User_ID=? AND IsActive='Y'";
        var list = new List<X_AD_UserBPAccess>();
        try
        {
            using var statement = DB.PrepareStatement(Sql, [Get_ValueAsInt(GetColumnIndex("AD_User_ID"))]);
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new X_AD_UserBPAccess(GetCtx(), reader, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        m_bpAccess = [.. list];
        return m_bpAccess;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // New address invalidates verification.
        if (!newRecord && Is_ValueChanged("EMail"))
        {
            Set_ValueNoCheck("EMailVerifyDate", null);
        }

        if (newRecord || Value is null || Is_ValueChanged("Value"))
        {
            SetValue(Value);
        }

        if ((newRecord || Is_ValueChanged("Password")) && !hashed)
        {
            SetPassword(Password); // needed for updating in the User window
        }

        if (Compiere.Util.Util.IsEmpty(Value) && IsLoginUser == "Y")
        {
            throw new AdempiereException("@Value@ @IsMandatory@");
        }

        hashed = false;
        return true;
    }
}
