using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Verify Document Types.
/// - Make sure that there is a DocumentType for all Document Base Types
/// - Create missing Period Controls for Document Type
/// Port of <c>org.compiere.process.DocumentTypeVerify</c> (210 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>static CLogger s_log</c> → a <c>static readonly</c> <see cref="CLogger"/> obtained from
/// <see cref="CLogger.GetCLogger(Type)"/> (Java names the logger after the class, which is what the port's
/// <c>typeof(DocumentTypeVerify)</c> does).</item>
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>BigDecimal</c> → <see cref="decimal"/>.</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c> + <c>pstmt.setInt(1, AD_Client_ID)</c> + <c>executeQuery()</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> with the same positional value bound at
/// prepare time; <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/> read through the JDBC-NULL coercing
/// <see cref="JdbcRead"/> accessors (one-based Java indexes minus one).</item>
/// <item><c>MDocType(ctx, value, name, trxName)</c> → the ported
/// <see cref="MDocType(IDictionary{string,object?}, string?, string?, string?)"/> constructor;
/// <c>dt.save()</c> → <see cref="PO.Save()"/>; <c>sp.addLog(0, null, null, …)</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>.</item>
/// <item><c>DB.executeUpdate(sql, false, trxName)</c> (Java: do not ignore errors) →
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with no parameters; the port method logs
/// and returns <c>-1</c> on error, exactly like Java's <c>DB.executeUpdate</c>, so the surrounding <c>try/catch</c> that
/// Java adds around the following query is unchanged.</item>
/// <item><c>new MPeriodControl(ctx, Client_ID, C_Period_ID, DocBaseType, trxName)</c> → the ported
/// <see cref="MPeriodControl(IDictionary{string,object?}, int, int, string?, string?)"/> constructor;
/// <c>pc.save()</c> → <see cref="PO.Save()"/>; <c>sp.addLog(0, null, new BigDecimal(counter), …)</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/> with the counter as <see cref="decimal"/>.</item>
/// <item><c>catch (Exception e) { s_log.log(Level.SEVERE, sql, e); }</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/> with <see cref="LogLevel.Severe"/>;
/// <c>config/info/fine/warning</c> → <see cref="CLogger.Config(string)"/>/<see cref="CLogger.Info(string)"/>/
/// <see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Warning(string)"/>.</item>
/// </list>
/// <para>Omitted Java members: the two defensive <c>try { pstmt.close(); } catch (Exception e)</c> blocks at the end of
/// each static method (and their <c>pstmt = null</c> assignments) have no counterpart because the C# <c>using</c>
/// declarations dispose the statement and the result set exactly once. There is no Java <c>serialVersionUID</c>.</para>
/// </remarks>
public class DocumentTypeVerify : SvrProcess
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(DocumentTypeVerify));

    /// <summary>
    /// No Parameters (Nop).
    /// </summary>
    protected override void Prepare()
    {
    }	//	prepare

    /// <summary>
    /// Execute process.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        CreateDocumentTypes(GetCtx(), GetAD_Client_ID(), this, Get_TrxName());
        CreatePeriodControls(GetCtx(), GetAD_Client_ID(), this, Get_TrxName());
        return "OK";
    }	//	doIt

    /// <summary>
    /// Create Missing Document Types.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adClientId">Client.</param>
    /// <param name="sp">Server process.</param>
    /// <param name="trxName">Transaction.</param>
    public static void CreateDocumentTypes(IDictionary<string, object?> ctx, int adClientId,
        SvrProcess? sp, string? trxName)
    {
        s_log.Info("AD_Client_ID=" + adClientId);
        var sql = "SELECT rl.Value, rl.Name "
            + "FROM AD_Ref_List rl "
            + "WHERE rl.AD_Reference_ID=183"
            + " AND rl.IsActive='Y' AND NOT EXISTS "
            + " (SELECT * FROM C_DocType dt WHERE dt.AD_Client_ID=? AND rl.Value=dt.DocBaseType)";
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, [adClientId], trxName);
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var name = JdbcRead.GetString(resultSet, 1);
                var value = JdbcRead.GetString(resultSet, 0);
                s_log.Config(name + "=" + value);
                var dt = new MDocType(ctx, value, name, trxName);
                if (dt.Save())
                {
                    if (sp is not null)
                    {
                        sp.AddLog(0, null, null, name);
                    }
                    else
                    {
                        s_log.Fine(name ?? "");
                    }
                }
                else
                {
                    if (sp is not null)
                    {
                        sp.AddLog(0, null, null, "Not created: " + name);
                    }
                    else
                    {
                        s_log.Warning("Not created: " + name);
                    }
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
    }	//	createDocumentTypes

    /// <summary>
    /// Create Period Controls.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adClientId">Client.</param>
    /// <param name="sp">Server process.</param>
    /// <param name="trxName">Transaction.</param>
    public static void CreatePeriodControls(IDictionary<string, object?> ctx, int adClientId,
        SvrProcess? sp, string? trxName)
    {
        s_log.Info("AD_Client_ID=" + adClientId);

        //	Delete Duplicates
        var sql = "DELETE C_PeriodControl pc1 "
            + "WHERE (C_Period_ID, DocBaseType) IN "
                + "(SELECT C_Period_ID, DocBaseType "
                + "FROM C_PeriodControl pc2 "
                + "GROUP BY C_Period_ID, DocBaseType "
                + "HAVING COUNT(*) > 1)"
            + " AND C_PeriodControl_ID NOT IN "
                + "(SELECT MIN(C_PeriodControl_ID) "
                + "FROM C_PeriodControl pc3 "
                + "GROUP BY C_Period_ID, DocBaseType)";
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: trxName);
        s_log.Info("Duplicates deleted #" + no);

        //	Insert Missing
        sql = "SELECT DISTINCT p.AD_Client_ID, p.C_Period_ID, dt.DocBaseType "
            + "FROM C_Period p"
            + " FULL JOIN C_DocType dt ON (p.AD_Client_ID=dt.AD_Client_ID) "
            + "WHERE p.AD_Client_ID=?"
            + " AND NOT EXISTS"
            + " (SELECT * FROM C_PeriodControl pc "
                + "WHERE pc.C_Period_ID=p.C_Period_ID AND pc.DocBaseType=dt.DocBaseType)";
        var counter = 0;
        try
        {
            using var preparedStatement = DB.PrepareStatement(sql, [adClientId], trxName);
            using var resultSet = preparedStatement.ExecuteReader();
            while (resultSet.Read())
            {
                var clientId = JdbcRead.GetInt(resultSet, 0);
                var cPeriodId = JdbcRead.GetInt(resultSet, 1);
                var docBaseType = JdbcRead.GetString(resultSet, 2);
                s_log.Config("AD_Client_ID=" + clientId
                    + ", C_Period_ID=" + cPeriodId + ", DocBaseType=" + docBaseType);
                //
                var pc = new MPeriodControl(ctx, clientId,
                    cPeriodId, docBaseType, trxName);
                if (pc.Save())
                {
                    counter++;
                    s_log.Fine(pc.ToString());
                }
                else
                {
                    s_log.Warning("Not saved: " + pc);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
        if (sp is not null)
        {
            sp.AddLog(0, null, counter, "@C_PeriodControl_ID@ @Created@");
        }
        s_log.Info("Inserted #" + counter);
    }	//	createPeriodControls

}	//	DocumentTypeVerify
