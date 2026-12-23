using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Distribution Run Model.
/// Line-for-line port of <c>org.compiere.model.MDistributionRun</c> (107 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.PreparedStatement</c>/<c>ResultSet</c> -> <see cref="Compiere.Util.SqlStatement"/>/
/// <see cref="System.Data.Common.DbDataReader"/> (disposed with <c>using</c> instead of the Java <c>close()</c>
/// pairs); <c>java.util.logging.Level.SEVERE</c> -> <see cref="LogLevel.Severe"/>; <c>serialVersionUID</c> is omitted
/// (no Java serialization).</para>
/// <para><b>Cached lines</b>: Java's <c>set_TrxName(m_lines, get_TrxName())</c> helper has no C# counterpart, so the
/// cached array is stamped with the current transaction by iterating it (<see cref="PO.Set_TrxName"/>).</para>
/// <para><b>Logger</b>: Java uses the inherited <c>log</c>; the port declares its own <see cref="CLogger"/> (same
/// convention as <c>MTab</c>/<c>MLotCtl</c>).</para>
/// </remarks>
public class MDistributionRun : X_M_DistributionRun
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MDistributionRun));

    /// <summary>Cached lines.</summary>
    private MDistributionRunLine[]? m_lines;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_DistributionRun_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MDistributionRun(IDictionary<string, object?> ctx, int M_DistributionRun_ID, string? trxName)
        : base(ctx, M_DistributionRun_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MDistributionRun(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Get active, non zero lines.</summary>
    /// <param name="reload">true if reload.</param>
    /// <returns>lines.</returns>
    public MDistributionRunLine[] GetLines(bool reload)
    {
        if (!reload && m_lines is not null)
        {
            foreach (var line in m_lines)
            {
                line.Set_TrxName(Get_TrxName()); //	set_TrxName (m_lines, get_TrxName ())
            }
            return m_lines;
        }
        //
        const string Sql = "SELECT * FROM M_DistributionRunLine "
            + "WHERE M_DistributionRun_ID=? AND IsActive='Y' AND TotalQty IS NOT NULL AND TotalQty<> 0 ORDER BY Line";
        var list = new List<MDistributionRunLine>();
        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [M_DistributionRun_ID], Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MDistributionRunLine(GetCtx(), rs, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, Sql, e);
        }
        m_lines = [.. list];
        return m_lines;
    }
}
