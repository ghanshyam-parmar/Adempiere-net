using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Web project domain.
/// Line-for-line port of <c>org.compiere.model.MWebProjectDomain</c> (107 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c>
/// -&gt; <see cref="DbDataReader"/>; <c>DB.prepareStatement</c>/<c>DB.prepareStatement(sql, trxName)</c> -&gt;
/// <see cref="DB.PrepareStatement(string, string?)"/> with the <c>?</c> parameter bound positionally (house DB
/// helper); <c>pstmt.executeQuery()</c> -&gt; <c>pstmt.ExecuteReader()</c>; <c>rs.next()</c> -&gt;
/// <c>rs.Read()</c>; the Java <c>finally</c> close blocks are replaced by <c>using</c> (same lifetime, no leak);
/// <c>java.util.logging.Level.SEVERE</c> -&gt; <see cref="LogLevel.Severe"/>; <c>serialVersionUID</c> is omitted (no
/// Java serialization). The static logger keeps Java's logger name (<c>MContainer.class</c>) via
/// <see cref="CLogger.GetCLogger(string?)"/> because that is the class Java logs under.</para>
/// </remarks>
public class MWebProjectDomain : X_CM_WebProject_Domain
{
    /// <summary>Logger - Java <c>s_log = CLogger.getCLogger(MContainer.class)</c>.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger("org.compiere.model.MContainer");

    /// <summary>Web project domain constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="CM_WebProject_Domain_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MWebProjectDomain(IDictionary<string, object?> ctx, int CM_WebProject_Domain_ID, string? trxName)
        : base(ctx, CM_WebProject_Domain_ID, trxName)
    {
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MWebProjectDomain(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get web project domain by server name.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="ServerName">server name (matched against FQDN).</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>web project domain or <see langword="null"/>.</returns>
    public static MWebProjectDomain? Get(IDictionary<string, object?> ctx, string? ServerName, string? trxName)
    {
        MWebProjectDomain? thisWebProjectDomain = null;
        string sql = "SELECT * FROM CM_WebProject_Domain WHERE lower(FQDN) LIKE ? ORDER by CM_WebProject_Domain_ID DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { ServerName }, trxName);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                thisWebProjectDomain = new MWebProjectDomain(ctx, rs, trxName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        return thisWebProjectDomain;
    }
}
