using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Issue User Model (user that reported an issue).
/// Port of <c>org.compiere.model.MIssueUser</c> (144 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>PreparedStatement</c>+<c>setString</c> → <see cref="DB.PrepareStatement(string?,object?[]?,string?)"/>;
/// <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>.</para>
/// <para>The Java defensive second <c>pstmt.close()</c> block is folded into the <c>using</c> declaration.
/// <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// </remarks>
public class MIssueUser : X_R_IssueUser
{
    /// <summary>Logger (Java static <c>s_log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIssueUser));

    /// <summary>
    /// Gets (or creates) the issue user for the issue's user name and links it to the issue
    /// (Java <c>get(MIssue)</c>).
    /// </summary>
    /// <param name="issue">issue.</param>
    /// <returns>the user, or <see langword="null"/>.</returns>
    public static MIssueUser? Get(MIssue issue)
    {
        if (issue.UserName is null)
        {
            return null;
        }

        MIssueUser? user = null;
        //	Find Issue User
        const string sql = "SELECT * FROM R_IssueUser WHERE UserName=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [issue.UserName], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                user = new MIssueUser(issue.GetCtx(), reader, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //	New
        if (user is null)
        {
            user = new MIssueUser(issue.GetCtx(), 0, null);
            user.Set_ValueOfColumn("UserName", issue.UserName);
            user.SetAD_User_ID();
            if (!user.Save())
            {
                return null;
            }
        }

        issue.Set_ValueOfColumn("R_IssueUser_ID", user.R_IssueUser_ID);
        return user;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="R_IssueUser_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MIssueUser(IDictionary<string, object?> ctx, int R_IssueUser_ID, string? trxName)
        : base(ctx, R_IssueUser_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MIssueUser(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets <c>AD_User_ID</c> from the user name (Java <c>setAD_User_ID()</c>).</summary>
    public void SetAD_User_ID()
    {
        var adUserId = DB.GetSQLValue(null, "SELECT AD_User_ID FROM AD_User WHERE EMail=?", UserName);
        if (adUserId != 0)
        {
            AD_User_ID = adUserId;
        }
    }

    /// <summary>String representation (Java <c>toString</c>).</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var builder = new System.Text.StringBuilder("MIssueUser[");
        builder.Append(GetID())
            .Append('-').Append(UserName)
            .Append(",AD_User_ID=").Append(AD_User_ID)
            .Append(']');
        return builder.ToString();
    }
}
