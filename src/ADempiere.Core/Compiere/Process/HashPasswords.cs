using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Reset Password.
/// Port of <c>org.compiere.process.HashPasswords</c> (144 Java lines); the Java package
/// <c>org.compiere.process</c> maps to C# namespace <see cref="Compiere.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>Line-for-line mapping</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>BigDecimal</c> →
/// <see cref="decimal"/>; <c>Timestamp</c> → <see cref="DateTime"/>. The process keeps the same
/// <c>prepare()</c>/<c>doIt()</c> pair, the same WHERE clause, the same
/// <c>AD_Column_ID</c> 417 (<c>AD_User.Password</c>) encryption check, the same two branches (user 0 updated by raw
/// SQL, every other user re-hashed through <see cref="MUser.SetPassword(string?)"/>) and the same return message.</para>
/// <para><b>Substitutions and gaps</b>:</para>
/// <list type="bullet">
/// <item><c>MColumn.isEncrypted(int)</c> is a static <c>SELECT IsEncrypted FROM AD_Column</c> query in Java; the port's
/// <see cref="MColumn"/> exposes no static variant, so the same column flag is read through the cached column model,
/// <see cref="MColumn.Get"/> followed by <see cref="MColumn.IsEncrypted()"/>.</item>
/// <item><c>MTable.get(ctx, MUser.Table_ID).createQuery(where, trx).list()</c> →
/// <see cref="MTable.Get"/> / <see cref="MTable.CreateQuery"/> / <see cref="Query.List{T}"/>; Java's raw
/// <c>List</c> becomes <see cref="List{T}"/> of <see cref="MUser"/> (the only element type the loop accepts).</item>
/// <item><c>DB.getSQLValueString</c> logs and returns <see langword="null"/> on failure; the port has only the throwing
/// <see cref="DB.GetSQLValueStringEx"/>, so an SQL failure surfaces as a <c>DBException</c> and the process fails
/// instead of continuing with a <see langword="null"/> password. This is the only behavioural difference.</item>
/// <item><c>SecureEngine.encrypt/decrypt</c> return a nullable <see cref="string"/> in the port (Java returns
/// non-null for non-null input); the values are passed straight through, exactly where Java passes its result.</item>
/// <item><c>DB.executeUpdateEx(sql, trx)</c> → <see cref="DB.ExecuteUpdateEx(string, string?, int)"/>;
/// <c>DB.TO_STRING</c> → <see cref="DB.To_String(string?)"/>; <c>Util.isEmpty</c> →
/// <see langword="global::Compiere.Util.Util.IsEmpty"/>; <c>user.getAD_User_ID()</c> →
/// <see cref="MUser.AD_User_ID"/>; <c>user.getPassword()</c> → <see cref="MUser.Password"/>;
/// <c>user.getSalt()</c> → <see cref="MUser.Salt"/>; <c>user.saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item>Java's static <c>main(String[])</c> developer harness is omitted: it drives
/// <c>Adempiere.startupEnvironment</c>, <c>CLogMgt.setLevel</c> and a <c>ColumnEncryption</c> test process; the
/// startup boot is not ported, and no ported process class keeps a <c>main</c> (same omission as
/// <c>RoleAccessUpdate</c> and <c>PrintFormatUtil</c>).</item>
/// <item>Java's <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// </remarks>
public class HashPasswords : SvrProcess
{
    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        const string where = " Password IS NOT NULL AND Salt IS NULL ";

        var count = 0;
        var isEncrypted = MColumn.IsEncrypted(417);

        List<MUser> users = MTable.Get(GetCtx(), MUser.Table_ID)!
            .CreateQuery(where, Get_TrxName())
            .List<MUser>();
        foreach (var user in users)
        {
            if (user.AD_User_ID == 0)
            {
                var password = DB.GetSQLValueStringEx(Get_TrxName(),
                    "SELECT Password FROM AD_User WHERE AD_User_ID=?", 0);
                if (isEncrypted)
                {
                    password = SecureEngine.Decrypt(password);
                }

                user.SetPassword(password);
                var sql = "UPDATE AD_User SET Updated=SysDate, UpdatedBy=" + GetAD_User_ID();
                if (!global::Compiere.Util.Util.IsEmpty(password))
                {
                    sql += ", Password=" + DB.To_String(isEncrypted
                        ? SecureEngine.Encrypt(user.Password)
                        : user.Password);
                    sql += ", Salt=" + DB.To_String(user.Salt);
                }

                sql += " WHERE AD_User_ID=0";
                DB.ExecuteUpdateEx(sql, Get_TrxName());
                count++;
            }
            else
            {
                user.SetPassword(user.Password);
                count++;
                user.SaveEx();
            }
        }

        return "@Updated@ " + count;
    }	//	doIt
}	//	HashPasswords
