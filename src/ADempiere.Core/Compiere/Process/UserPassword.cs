using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Reset Password.
/// Port of <c>org.compiere.process.UserPassword</c> (139 Java lines); the Java package
/// <c>org.compiere.process</c> maps to C# namespace <see cref="Compiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>Line-for-line mapping</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; the same six parameter fields,
/// the same <c>prepare()</c> loop and the same <c>doIt()</c> rules (old-password requirement for user 0/100 and for
/// non-administrators, hash-or-plain-text verification, the raw-SQL update of user 0 and the model save of everybody
/// else) are kept.</para>
/// <para><b>Substitutions and gaps</b>:</para>
/// <list type="bullet">
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the port's house rule for Java's unchecked
/// argument exception); the process framework catches it and reports <c>@OldPasswordMandatory@</c> /
/// <c>@OldPasswordNoMatch@</c> exactly as Java does.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter"/>; the Java empty-statement branch
/// (<c>if (...) ; else</c>) is written as an empty block followed by the <c>else</c>, which is forbidden only as a bare
/// empty statement; when the parameter is non-null every unrecognised name is logged as before. The Java cast
/// <c>(String)getParameter()</c> becomes <c>(string?)GetParameter()</c>.</item>
/// <item><c>MUser.get(ctx, id)</c> → <see cref="MUser.Get(IDictionary{string,object?},int)"/>;
/// <c>operator.isAdministrator()</c> → <see cref="MUser.IsAdministrator"/>; <c>user.authenticateHash(pwd)</c> →
/// <see cref="MUser.AuthenticateHash(string?)"/>; <c>user.getPassword()</c> → <see cref="MUser.Password"/>;
/// <c>user.setPassword(...)</c> → <see cref="MUser.SetPassword(string?)"/>; <c>user.setEMail(...)</c> →
/// <see cref="MUser.SetEMail(string?)"/>; <c>user.save()</c> → <see cref="PO.Save()"/>.</item>
/// <item><c>user.setEMailUser(...)</c>/<c>user.setEMailUserPW(...)</c> have no handwritten override in the port (Java
/// only inherits the generated setters), so the generated properties
/// <see cref="Compiere.Model.Core.MUser.EMailUser"/> / <see cref="Compiere.Model.Core.MUser.EMailUserPW"/> are set.</item>
/// <item><c>MColumn.isEncrypted(int)</c> (static column-flag query in Java) → the cached column model,
/// <see cref="MColumn.Get"/> plus <see cref="MColumn.IsEncrypted()"/>, reading the same
/// <c>AD_Column.IsEncrypted</c> value for <c>AD_Column_ID</c> 417.</item>
/// <item><c>DB.executeUpdate(sql, trx)</c> → <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>
/// with null parameters; <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>; <c>SecureEngine.encrypt</c> →
/// <see cref="SecureEngine.Encrypt(string?)"/> (nullable result in the port); <c>Util.isEmpty</c> →
/// <see langword="global::Compiere.Util.Util.IsEmpty"/>.</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// </remarks>
public class UserPassword : SvrProcess
{
    private int p_AD_User_ID = -1;

    private string? p_OldPassword = null;

    private string? p_NewPassword = null;

    private string? p_NewEMail = null;

    private string? p_NewEMailUser = null;

    private string? p_NewEMailUserPW = null;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("AD_User_ID".Equals(name))
            {
                p_AD_User_ID = para[i].GetParameterAsInt();
            }
            else if ("OldPassword".Equals(name))
            {
                p_OldPassword = (string?)para[i].GetParameter();
            }
            else if ("NewPassword".Equals(name))
            {
                p_NewPassword = (string?)para[i].GetParameter();
            }
            else if ("NewEMail".Equals(name))
            {
                p_NewEMail = (string?)para[i].GetParameter();
            }
            else if ("NewEMailUser".Equals(name))
            {
                p_NewEMailUser = (string?)para[i].GetParameter();
            }
            else if ("NewEMailUserPW".Equals(name))
            {
                p_NewEMailUserPW = (string?)para[i].GetParameter();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_User_ID=" + p_AD_User_ID + " from " + GetAD_User_ID());

        var user = MUser.Get(GetCtx(), p_AD_User_ID);
        var @operator = MUser.Get(GetCtx(), GetAD_User_ID());
        log.Fine("User=" + user + ", Operator=" + @operator);

        //	Do we need a password ?
        if (global::Compiere.Util.Util.IsEmpty(p_OldPassword))		//	Password required
        {
            if (p_AD_User_ID == 0			//	change of System
                || p_AD_User_ID == 100		//	change of SuperUser
                || !@operator.IsAdministrator())
            {
                throw new ArgumentException("@OldPasswordMandatory@");
            }
        }
        //	is entered Password correct ?
        else if (!user.AuthenticateHash(p_OldPassword)
                 && !string.Equals(p_OldPassword, user.Password, StringComparison.Ordinal))
        {
            throw new ArgumentException("@OldPasswordNoMatch@");
        }

        //	Change Super User
        if (p_AD_User_ID == 0)
        {
            user.SetPassword(p_NewPassword);
            var sql = "UPDATE AD_User SET Updated=SysDate, UpdatedBy=" + GetAD_User_ID();
            if (!global::Compiere.Util.Util.IsEmpty(p_NewPassword))
            {
                sql += ", Password=" + DB.To_String(MColumn.IsEncrypted(417)
                    ? SecureEngine.Encrypt(user.Password)
                    : user.Password);
                sql += ", Salt=" + DB.To_String(user.Salt);
            }

            if (!global::Compiere.Util.Util.IsEmpty(p_NewEMail))
            {
                sql += ", Email=" + DB.To_String(p_NewEMail);
            }

            if (!global::Compiere.Util.Util.IsEmpty(p_NewEMailUser))
            {
                sql += ", EmailUser=" + DB.To_String(p_NewEMailUser);
            }

            if (!global::Compiere.Util.Util.IsEmpty(p_NewEMailUserPW))
            {
                sql += ", EmailUserPW=" + DB.To_String(p_NewEMailUserPW);
            }

            sql += " WHERE AD_User_ID=0";
            if (DB.ExecuteUpdate(sql, null, Get_TrxName()) == 1)
            {
                return "OK";
            }

            return "@Error@";
        }

        if (!global::Compiere.Util.Util.IsEmpty(p_NewPassword))
        {
            user.SetPassword(p_NewPassword);
        }

        if (!global::Compiere.Util.Util.IsEmpty(p_NewEMail))
        {
            user.SetEMail(p_NewEMail);
        }

        if (!global::Compiere.Util.Util.IsEmpty(p_NewEMailUser))
        {
            user.EMailUser = p_NewEMailUser;
        }

        if (!global::Compiere.Util.Util.IsEmpty(p_NewEMailUserPW))
        {
            user.EMailUserPW = p_NewEMailUserPW;
        }

        //
        if (user.Save())
        {
            return "OK";
        }

        return "@Error@";
    }	//	doIt
}	//	UserPassword
