using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Issue Project (and Asset Link).
/// Line-for-line port of <c>org.compiere.model.MIssueProject</c> (161 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.util.logging.Level</c> → <see cref="LogLevel"/>; Java's inherited
/// <c>log</c> field → the private static <see cref="CLogger"/> <c>Log</c>.</para>
/// <para><b>Database notes:</b> Java's <c>DB.prepareStatement(sql, null)</c> + <c>setString</c> +
/// <c>executeQuery</c> sequence is written as <see cref="DB.PrepareStatement"/> with the positional parameter bound at
/// creation, and <c>using</c> declarations replace Java's two
/// <c>try</c>/<c>catch</c> close blocks (the second is the never-taken re-close; <c>SqlStatement</c> is
/// <see cref="IDisposable"/>).</para>
/// <para><b>Getter-only columns:</b> the generated <c>X_AD_Issue.A_Asset_ID</c> is getter-only, so Java's
/// <c>issue.setA_Asset_ID(...)</c> is written through <see cref="PO.Set_ValueOfColumn(string, object?)"/>;
/// <c>X_AD_Issue.R_IssueProject_ID</c> is settable and uses the generated property.</para>
/// <para><b>Omitted Java members:</b></para>
/// <list type="bullet">
/// <item><description><c>serialVersionUID</c> (no Java serialization).</description></item>
/// <item><description>In <see cref="SetA_Asset_ID"/>, Java declares <c>int A_Asset_ID = 0</c> and a multi-line
/// <c>String sql</c> that are never executed (the method is an unfinished stub that always stores 0). The dead locals
/// are omitted under the no-unused-locals rule; the Java query text is described in that member's remarks. The
/// <c>MIssue issue</c> parameter is unused in Java as well and is kept because it is the Java API.</description></item>
/// <item><description>Java's redundant second <c>pstmt</c> close block (replaced by <c>using</c>).</description></item>
/// </list>
/// <para><b>Nullability:</b> Java returns <see langword="null"/> when the issue has no name, when the save fails or on
/// a load error; the port declares <see cref="Get"/> as returning <see cref="MIssueProject"/>? for the same reasons.
/// <c>X_R_IssueProject.Name</c> is a nullable generated property, so the post-check <c>issue.Name</c> reads assign
/// without a null-forgiving operator.</para>
/// <para><b>Rebase note:</b> this real class removes the <c>MIssueProject</c> gap documented in <see cref="MIssue"/>
/// (<c>MIssueProject.get(this)</c> in <c>createAnswer</c>); that file was not edited by this port and can be rebased
/// onto it without changing persisted columns.</para>
/// </remarks>
public class MIssueProject : X_R_IssueProject
{
    /// <summary>Get/Set Project.</summary>
    /// <param name="issue">issue.</param>
    /// <returns>project.</returns>
    public static MIssueProject? Get(MIssue issue)
    {
        if (issue.Name is null)
        {
            return null;
        }
        MIssueProject? pj = null;
        const string sql = "SELECT * FROM R_IssueProject WHERE Name=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { issue.Name }, null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                pj = new MIssueProject(issue.GetCtx(), rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        //	New
        if (pj is null)
        {
            pj = new MIssueProject(issue.GetCtx(), 0, null);
            pj.Name = issue.Name;
            pj.SetA_Asset_ID(issue);
        }
        pj.SystemStatus = issue.GetSystemStatus();
        pj.StatisticsInfo = issue.StatisticsInfo;
        pj.ProfileInfo = issue.ProfileInfo;
        if (!pj.Save())
        {
            return null;
        }

        //	Set
        issue.R_IssueProject_ID = pj.R_IssueProject_ID;
        if (pj.A_Asset_ID != 0)
        {
            issue.Set_ValueOfColumn(X_AD_Issue.COLUMNNAME_A_Asset_ID, pj.A_Asset_ID);
        }
        return pj;
    }

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MIssueProject));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="R_IssueProject_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MIssueProject(IDictionary<string, object?> ctx, int R_IssueProject_ID, string? trxName)
        : base(ctx, R_IssueProject_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MIssueProject(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Set A_Asset_ID.</summary>
    /// <param name="issue">issue.</param>
    /// <remarks>
    /// Java builds the statement
    /// <c>SELECT * FROM A_Asset a WHERE EXISTS (... A_Asset_Group.IsTrackIssues='Y') AND EXISTS (... AD_User.EMail=?)
    /// AND (SerNo IS NULL OR SerNo=?)</c> with the issue's e-mail and name, but never binds or executes it; the method's
    /// only effect is <c>super.setA_Asset_ID(0)</c>. The port keeps that effect and documents the dead statement instead
    /// of declaring unused locals.
    /// </remarks>
    public void SetA_Asset_ID(MIssue issue)
    {
        A_Asset_ID = 0;
    }

    /// <summary>String Representation.</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MIssueProject[");
        sb.Append(GetID())
            .Append("-").Append(Name)
            .Append(",A_Asset_ID=").Append(A_Asset_ID)
            .Append(",C_Project_ID=").Append(C_Project_ID)
            .Append("]");
        return sb.ToString();
    }
}
