using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Fact Reconciliation.
/// Port of <c>org.compiere.process.FactReconciliation</c> (118 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c> (excluded from compilation by the csproj); Java
/// package <c>org.compiere.process</c> → C# namespace <c>Compiere.Process</c>, so its eventual home is
/// <c>Compiere\Process\FactReconciliation.cs</c>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>BigDecimal.intValue()</c> on a parameter value →
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; the date range keeps the Java pair accessors
/// <c>getParameter</c>/<c>getParameter_To</c>, ported as <see cref="ProcessInfoParameter.GetParameterAsTimestamp()"/>
/// and <see cref="ProcessInfoParameter.GetParameterToAsTimestamp()"/>.</item>
/// <item><c>PreparedStatement.setInt/setTimestamp + executeUpdate</c> → the ported parameter binder:
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with a positional parameter list is
/// the port's documented substitution for JDBC <c>setXxx</c> calls (see <see cref="DB"/> and
/// <see cref="SqlStatement"/>); <see cref="SqlStatement.ExecuteUpdate"/> is the same <c>executeUpdate()</c>. Both Java
/// statements (the INSERT ... SELECT and the DELETE) are issued on <see cref="SvrProcess.Get_TrxName"/> exactly as in
/// Java.</item>
/// <item><c>java.sql.ResultSet rs</c> is declared and never assigned in Java (only passed to the <c>DB.close</c> in the
/// <c>finally</c> block); the port's statements are disposed by <c>using</c> declarations instead, so the dead local and
/// the explicit close are omitted (documented deviation, no behaviour change).</item>
/// <item><c>Msg.getMsg(getCtx(), "@Created@")</c>/<c>"@Deleted@"</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>;
/// <c>log.log(Level.FINE/SEVERE, ...)</c> → <see cref="CLogger.Log(LogLevel, string)"/> and
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>; <c>SQLException</c> → <see cref="Exception"/> (C# has no
/// checked exceptions) and <c>getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.UtcNow"/>'s Unix milliseconds (same epoch
/// milliseconds) for the <c>m_start</c> field and the elapsed-time log line.</item>
/// <item>The Java local <c>StringBuffer sb</c> is assigned but never read in Java; the port omits it together with the
/// unused <c>java.lang.StringBuffer</c> import (dead local, no behaviour change).</item>
/// </list>
/// <para>Java bug preserved: on success <c>doIt()</c> never returns the per-statement result strings it logs — the Java
/// method falls through to the final <c>return ""</c>; the port keeps that control flow, and returns the exception
/// message only from the catch block.</para>
/// </remarks>
public class FactReconciliation : SvrProcess
{
    /// <summary>Date Account From.</summary>
    private DateTime? p_DateAcct_From = null;

    /// <summary>Date Account To.</summary>
    private DateTime? p_DateAcct_To = null;

    /// <summary>Account.</summary>
    private int p_Account_ID = 0;

    /// <summary>Start Time.</summary>
    private long m_start = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (string.Equals(name, "DateAcct", StringComparison.Ordinal))
            {
                p_DateAcct_From = para[i].GetParameterAsTimestamp();
                p_DateAcct_To = para[i].GetParameterToAsTimestamp();
            }
            else if (string.Equals(name, "Account_ID", StringComparison.Ordinal))
            {
                p_Account_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var sql = "INSERT into T_Reconciliation "
                  + "(AD_Client_ID, AD_Org_ID, Created, CreatedBy, Updated, UpdatedBy, "
                  + "IsActive, Fact_Acct_ID,  "
                  + "AD_PInstance_ID, MatchCode) "
                  + "SELECT f.AD_Client_ID, f.AD_Org_ID, f.Created, f.CreatedBy, "
                  + "f.Updated, f.UpdatedBy, f.IsActive, "
                  + "f.Fact_Acct_ID, ?, r.MatchCode "
                  + "FROM Fact_Acct f "
                  + "LEFT OUTER JOIN Fact_Reconciliation r ON (f.Fact_Acct_ID=r.Fact_Acct_ID) "
                  + "WHERE Account_ID = ? "
                  + "AND DateAcct BETWEEN  ? AND ? ";

        try
        {
            int count;
            using (var pstmt = DB.PrepareStatement(sql,
                       new object?[] { GetAD_PInstance_ID(), p_Account_ID, p_DateAcct_From, p_DateAcct_To },
                       Get_TrxName()))
            {
                count = pstmt.ExecuteUpdate();
            }

            var result = Msg.GetMsg(GetCtx(), "@Created@") + ": " + count + ", ";

            log.Log(LogLevel.Fine, result);

            sql = "DELETE FROM T_Reconciliation t "
                  + "WHERE (SELECT SUM(f.amtacctdr-f.amtacctcr) FROM T_Reconciliation r "
                  + "    INNER JOIN Fact_Acct f ON (f.Fact_Acct_ID = r.Fact_Acct_ID) "
                  + "       WHERE r.MatchCode=t.MatchCode "
                  + "       AND r.AD_PInstance_ID = t.AD_PInstance_ID) = 0 "
                  + "AND t.AD_PInstance_ID = ?";

            using (var pstmt = DB.PrepareStatement(sql,
                       new object?[] { GetAD_PInstance_ID() },
                       Get_TrxName()))
            {
                count = pstmt.ExecuteUpdate();
            }

            result = Msg.GetMsg(GetCtx(), "@Deleted@") + ": " + count;

            log.Log(LogLevel.Fine, result);
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
            return e.Message;
        }

        log.Fine((DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - m_start) + " ms");
        return "";
    } //	doIt
}
