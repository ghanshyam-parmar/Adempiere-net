using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Issue System Model (system that raised an issue).
/// Port of <c>org.compiere.model.MIssueSystem</c> (141 Java lines).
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
public class MIssueSystem : X_R_IssueSystem
{
    /// <summary>Logger (Java static <c>s_log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIssueSystem));

    /// <summary>
    /// Gets (or creates) the system record for the issue's DB address, refreshes its statistics and links it to the
    /// issue (Java <c>get(MIssue)</c>).
    /// </summary>
    /// <param name="issue">issue.</param>
    /// <returns>the system, or <see langword="null"/>.</returns>
    public static MIssueSystem? Get(MIssue issue)
    {
        if (issue.DBAddress is null)
        {
            return null;
        }

        MIssueSystem? system = null;
        const string sql = "SELECT * FROM R_IssueSystem WHERE DBAddress=?";
        try
        {
            using var statement = DB.PrepareStatement(sql, [issue.DBAddress], null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                system = new MIssueSystem(issue.GetCtx(), reader, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //	New
        if (system is null)
        {
            system = new MIssueSystem(issue.GetCtx(), 0, null);
            system.Set_ValueOfColumn("DBAddress", issue.DBAddress);
            system.Set_ValueOfColumn("A_Asset_ID", issue.A_Asset_ID);
        }

        system.SystemStatus = issue.GetSystemStatus();
        system.Set_ValueOfColumn("StatisticsInfo", issue.StatisticsInfo);
        system.Set_ValueOfColumn("ProfileInfo", issue.ProfileInfo);
        if (issue.A_Asset_ID != 0
            && system.A_Asset_ID != issue.A_Asset_ID)
        {
            system.Set_ValueOfColumn("A_Asset_ID", issue.A_Asset_ID);
        }

        //
        if (!system.Save())
        {
            return null;
        }

        //	Set
        issue.Set_ValueOfColumn("R_IssueSystem_ID", system.R_IssueSystem_ID);
        if (system.A_Asset_ID != 0)
        {
            issue.Set_ValueOfColumn("A_Asset_ID", system.A_Asset_ID);
        }

        return system;
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="R_IssueSystem_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MIssueSystem(IDictionary<string, object?> ctx, int R_IssueSystem_ID, string? trxName)
        : base(ctx, R_IssueSystem_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="reader">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MIssueSystem(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>String representation (Java <c>toString</c>).</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var builder = new System.Text.StringBuilder("MIssueSystem[");
        builder.Append(GetID())
            .Append('-').Append(DBAddress)
            .Append(",A_Asset_ID=").Append(A_Asset_ID)
            .Append(']');
        return builder.ToString();
    }
}
