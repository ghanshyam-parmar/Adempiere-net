using Adempiere.Core.Domains.Models;
using Compiere.Db.Core;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// System + Document Sequence Check.
/// Port of <c>org.compiere.process.SequenceCheck</c> (322 lines).
/// </summary>
/// <remarks>
/// <para>Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>PreparedStatement</c> → <see cref="SqlStatement"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>CLogger.getCLogger</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string, Exception?)"/>; <c>rs.getString(n)</c> →
/// <see cref="JdbcRead.GetString"/>. Java's <c>finally { DB.close(rs, pstmt); }</c> blocks become the <c>using</c>
/// declarations and the checked <c>SQLException</c>/<c>Throwable</c> catch blocks are plain
/// <see cref="Exception"/> catches.</para>
/// <para><b>The instance side of <c>MSequence</c> is not ported.</b> The ported
/// <see cref="Compiere.Model.MSequence"/> is a static class holding only <c>getNextID</c> (see its remarks); the
/// <c>AD_Sequence</c> row model, <c>createTableSequence</c>, <c>checkClientSequences</c> and
/// <c>validateTableIDValue</c> are absent. They are reproduced here over the generated
/// <see cref="X_AD_Sequence"/> row, with the same SQL and the same comparisons as the Java bodies:</para>
/// <list type="bullet">
/// <item><c>new MSequence(ctx, rs, trxName)</c> → the <see cref="X_AD_Sequence"/> reader constructor;
/// <c>getCurrentNext</c>/<c>getCurrentNextSys</c>/<c>getName</c>/<c>save</c> → the generated <c>CurrentNext</c>,
/// <c>CurrentNextSys</c>, <c>Name</c> and <see cref="PO.Save()"/>.</item>
/// <item><see cref="ValidateTableIDValue"/> reproduces <c>MSequence.validateTableIDValue()</c>; the Java
/// <c>MSystem.get(getCtx()).getIDRangeEnd()</c> part is the ported <see cref="MSystem.Get"/> (which returns
/// <see langword="null"/> where Java would throw on a missing <c>AD_System</c> row - the null-conditional keeps the
/// range at 0 in that case, which is what Java does when <c>IDRangeEnd</c> is null).</item>
/// <item><see cref="NewSequence"/> reproduces the defaults of the <c>MSequence(Properties, 0, String)</c> constructor
/// (<c>IsTableID='N'</c>, <c>StartNo</c>/<c>CurrentNext</c> = <c>INIT_NO</c>, <c>CurrentNextSys</c> =
/// <c>INIT_SYS_NO</c>, <c>IncrementNo</c> = 1, <c>IsAutoSequence='Y'</c>, <c>IsAudited='N'</c>,
/// <c>StartNewYear='N'</c>), because the generated row constructor applies none of them.</item>
/// <item><see cref="CreateTableSequence"/> reproduces <c>MSequence.createTableSequence</c>. The
/// <c>SYSTEM_NATIVE_SEQUENCE</c> branch is ported against the ported <see cref="CConnection"/> /
/// <see cref="AdempiereDatabase"/> (both exist), so no behaviour is lost there.</item>
/// <item><see cref="CreateClientSequences"/> reproduces the body of <c>MSequence.checkClientSequences</c> (the SQL and
/// the <c>new MSequence(ctx, AD_Client_ID, tableName, trxName)</c> row creation) - the static method the Java class
/// calls once per active client.</item>
/// <item><c>Trx.get(trxName, false)</c> → <see cref="Trx.Get(string, bool)"/>: whereas Java returns
/// <see langword="null"/> for an unknown name (and the following <c>commit()</c> then throws a
/// NullPointerException), the ported <c>Get</c> rejects a null name and returns <see langword="null"/> for an
/// unregistered one; the <c>!</c> documents that Java dereferences the same (possibly null) transaction at the same
/// place. Both failures are caught by <see cref="Validate"/>'s catch when the static path is used.</item>
/// </list>
/// <para>Omitted members:</para>
/// <list type="bullet">
/// <item><c>main(String[])</c> is not ported: it starts the environment, builds a <see cref="ProcessInfo"/> and runs the
/// process from the command line; the port has no startup harness (the rule used by the other ported processes).</item>
/// </list>
/// </remarks>
public class SequenceCheck : SvrProcess
{
    /// <summary>Initial number for a Table ID sequence (Java <c>MSequence.INIT_NO</c>).</summary>
    private const int INIT_NO = 1000000;	//	1 Mio

    /// <summary>Initial system number for a Table ID sequence (Java <c>MSequence.INIT_SYS_NO</c>).</summary>
    private const int INIT_SYS_NO = 50000;   //	start number for Adempiere

    /// <summary>Sequence prefix for Table Document No's (Java <c>MSequence.PREFIX_DOCSEQ</c>).</summary>
    private const string PREFIX_DOCSEQ = "DocumentNo_";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(SequenceCheck));

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// (see also MSequenve.validate)
    /// </summary>
    /// <returns>Message to be translated.</returns>
    protected override string? DoIt()
    {
        log.Info("");
        //
        // #284
        CheckTableID(Env.GetCtx(), this, true);
        CommitEx();
        CheckTableSequences(Env.GetCtx(), this);
        CheckTableID(Env.GetCtx(), this, false);
        CheckClientSequences(Env.GetCtx(), this);
        return "Sequence Check";
    }	//	doIt

    /// <summary>
    /// Validate Sequences.
    /// </summary>
    /// <param name="ctx">context.</param>
    public static void Validate(IDictionary<string, object?> ctx)
    {
        try
        {
            // #284
            CheckTableID(ctx, null, true); // Only AD_Sequence
            CheckTableSequences(ctx, null); // Requires AD_Sequence to be valid
            CheckTableID(ctx, null, false); // Check others
            CheckClientSequences(ctx, null);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "validate", e);
        }
    }	//	validate

    /// <summary>
    /// Check existence of Table Sequences.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="sp">server process or null.</param>
    private static void CheckTableSequences(IDictionary<string, object?> ctx, SvrProcess? sp)
    {
        var trxName = sp?.Get_TrxName();
        var sql = "SELECT TableName "
                  + "FROM AD_Table t "
                  + "WHERE IsActive='Y' AND IsView='N'"
                  + " AND NOT EXISTS (SELECT * FROM AD_Sequence s "
                  + "WHERE UPPER(s.Name)=UPPER(t.TableName) AND s.IsTableID='Y')";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //  AD_Table.TableName is NOT NULL; the ! only removes the JDBC accessor's nullability.
                var tableName = JdbcRead.GetString(rs, 0)!;
                if (CreateTableSequence(ctx, tableName, trxName))
                {
                    if (sp is not null)
                    {
                        sp.AddLog(0, null, null, tableName);
                    }
                    else
                    {
                        s_log.Fine(tableName);
                    }
                }
                else
                {
                    //  Java closes the result set here; the using declaration does it on the way out.
                    throw new Exception("Error creating Table Sequence for " + tableName);
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        //	Sync Table Name case
        sql = "UPDATE AD_Sequence s "
              + "SET Name = (SELECT TableName FROM AD_Table t "
              + "WHERE t.IsView='N' AND UPPER(s.Name)=UPPER(t.TableName)) "
              + "WHERE s.IsTableID='Y'"
              + " AND EXISTS (SELECT * FROM AD_Table t "
              + "WHERE t.IsActive='Y' AND t.IsView='N'"
              + " AND UPPER(s.Name)=UPPER(t.TableName) AND s.Name<>t.TableName)";
        var no = DB.ExecuteUpdate(sql, trxName: trxName);
        if (no > 0)
        {
            if (sp is not null)
            {
                sp.AddLog(0, null, null, "SyncName #" + no);
            }
            else
            {
                s_log.Fine("Sync #" + no);
            }
        }

        if (no >= 0)
        {
            return;
        }

        //  Find Duplicates
        sql = "SELECT TableName, s.Name "
              + "FROM AD_Table t, AD_Sequence s "
              + "WHERE t.IsActive='Y' AND t.IsView='N'"
              + " AND UPPER(s.Name)=UPPER(t.TableName) AND s.Name<>t.TableName";
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var tableName = JdbcRead.GetString(rs, 0);
                var seqName = JdbcRead.GetString(rs, 1);
                //  Java dereferences the (possibly null) process here (a NullPointerException on the static path).
                sp!.AddLog(0, null, null, "ERROR: TableName=" + tableName + " - Sequence=" + seqName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }
    }	//	checkTableSequences

    /// <summary>
    /// Check Table Sequence ID values.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="sp">server process or null.</param>
    /// <param name="onlyADSequence">#284: only check the AD_Sequence table ID sequence.</param>
    private static void CheckTableID(IDictionary<string, object?> ctx, SvrProcess? sp,
        bool onlyADSequence) // #284
    {
        var IDRangeEnd = DB.GetSQLValue(null,
            "SELECT IDRangeEnd FROM AD_System");
        if (IDRangeEnd <= 0)
        {
            IDRangeEnd = DB.GetSQLValue(null,
                "SELECT MIN(IDRangeStart)-1 FROM AD_Replication");
        }

        s_log.Info("IDRangeEnd = " + IDRangeEnd);
        //
        var sql = "SELECT * FROM AD_Sequence "
                  + "WHERE IsTableID='Y' ";
        if (onlyADSequence)
        {
            sql += " AND AD_Sequence_ID = 16 "; // HARDCODED: AD_Sequence  #284
        }

        sql += "ORDER BY Name";
        var counter = 0;
        var trxName = sp?.Get_TrxName();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var seq = new X_AD_Sequence(ctx, rs, trxName);
                var old = seq.CurrentNext;
                var oldSys = seq.CurrentNextSys;
                if (ValidateTableIDValue(ctx, seq))
                {
                    if (seq.CurrentNext != old)
                    {
                        var msg = seq.Name + " ID  "
                                                + old + " -> " + seq.CurrentNext;
                        if (sp is not null)
                        {
                            sp.AddLog(0, null, null, msg);
                        }
                        else
                        {
                            s_log.Fine(msg);
                        }
                    }

                    if (seq.CurrentNextSys != oldSys)
                    {
                        var msg = seq.Name + " Sys "
                                                + oldSys + " -> " + seq.CurrentNextSys;
                        if (sp is not null)
                        {
                            sp.AddLog(0, null, null, msg);
                        }
                        else
                        {
                            s_log.Fine(msg);
                        }
                    }

                    if (seq.Save())
                    {
                        counter++;
                    }
                    else
                    {
                        s_log.Severe("Not updated: " + seq);
                    }
                }
                //	else if (CLogMgt.isLevel(6)) 
                //		log.fine("checkTableID - skipped " + tableName);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        s_log.Fine("#" + counter);
    }	//	checkTableID

    /// <summary>
    /// Check/Initialize DocumentNo/Value Sequences for all Clients.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="sp">server process or null.</param>
    private static void CheckClientSequences(IDictionary<string, object?> ctx, SvrProcess? sp)
    {
        var trxName = sp?.Get_TrxName();

        // CarlosRuiz - globalqss - [ 1887608 ] SequenceCheck deadlock 
        // Commit previous work on AD_Sequence
        // previously could update a sequence record needed now that is going to create new ones
        //  Java dereferences the transaction it gets back (see the type remarks); the ! keeps that.
        var trx = Trx.Get(trxName!, false);
        trx!.Commit();

        //	Sequence for DocumentNo/Value
        var clients = MClient.GetAll(ctx);
        foreach (var client in clients)
        {
            if (client.IsActive != "Y")
            {
                continue;
            }

            CreateClientSequences(ctx, client.AD_Client_ID, trxName);
        }	//	for all clients
    }	//	checkClientSequences

    /// <summary>
    /// Reproduction of <c>MSequence.createTableSequence(Properties, String, String)</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns><see langword="true"/> if created.</returns>
    private static bool CreateTableSequence(IDictionary<string, object?> ctx, string? tableName, string? trxName)
    {
        var systemNativeSequence = MSysConfig.GetBooleanValue("SYSTEM_NATIVE_SEQUENCE", false);

        if (systemNativeSequence)
        {
            var next_id = MSequence.GetNextID(Env.GetAD_Client_ID(ctx), tableName!, trxName);
            if (next_id == -1)
            {
                var nativeSequence = NewSequence(ctx, trxName);
                nativeSequence.SetClientOrg(0, 0);
                nativeSequence.Name = tableName;
                nativeSequence.Description = "Table " + tableName;
                nativeSequence.IsTableID = "Y";
                nativeSequence.SaveEx();
                next_id = 1000000;
            }

            //  Java dereferences getDatabase(); the ! keeps that.
            if (CConnection.Get().GetDatabase()!.CreateSequence(tableName + "_SEQ", 1, 0, 99999999, next_id, trxName))
            {
                return true;
            }

            return false;
        }

        var seq = NewSequence(ctx, trxName);
        seq.SetClientOrg(0, 0);
        seq.Name = tableName;
        seq.Description = "Table " + tableName;
        seq.IsTableID = "Y";
        return seq.Save();
    }	//	createTableSequence

    /// <summary>
    /// Reproduction of the body of <c>MSequence.checkClientSequences(Properties, int, String)</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Client_ID">client.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns><see langword="true"/> if no error.</returns>
    private static bool CreateClientSequences(IDictionary<string, object?> ctx, int AD_Client_ID, string? trxName)
    {
        var sql = "SELECT TableName "
                  + "FROM AD_Table t "
                  + "WHERE IsActive='Y' AND IsView='N'"
                  //	Get all Tables with DocumentNo or Value
                  + " AND AD_Table_ID IN "
                  + "(SELECT AD_Table_ID FROM AD_Column "
                  + "WHERE ColumnName = 'DocumentNo' OR ColumnName = 'Value')"
                  //	Ability to run multiple times
                  + " AND 'DocumentNo_' || TableName NOT IN "
                  + "(SELECT Name FROM AD_Sequence s "
                  + "WHERE s.AD_Client_ID=?)";
        var counter = 0;
        var success = true;
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { AD_Client_ID }, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                //  AD_Table.TableName is NOT NULL; the ! only removes the JDBC accessor's nullability.
                var tableName = JdbcRead.GetString(rs, 0)!;
                s_log.Fine("Add: " + tableName);
                //  Java: new MSequence(ctx, AD_Client_ID, tableName, trxName) - defaults + client ownership + name.
                var seq = NewSequence(ctx, trxName);
                seq.SetClientOrg(AD_Client_ID, 0);			//	Client Ownership
                seq.Name = PREFIX_DOCSEQ + tableName;
                seq.Description = "DocumentNo/Value for Table " + tableName;
                if (seq.Save())
                {
                    counter++;
                }
                else
                {
                    s_log.Severe("Not created - AD_Client_ID=" + AD_Client_ID
                                                                 + " - " + tableName);
                    success = false;
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
        }

        s_log.Info("AD_Client_ID=" + AD_Client_ID
                                   + " - created #" + counter
                                   + " - success=" + success);
        return success;
    }	//	checkClientSequences

    /// <summary>
    /// Reproduction of the defaults of the <c>MSequence(Properties, int, String)</c> (new record) constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>A new, unsaved <c>AD_Sequence</c> row with the Java constructor defaults.</returns>
    private static X_AD_Sequence NewSequence(IDictionary<string, object?> ctx, string? trxName)
    {
        var seq = new X_AD_Sequence(ctx, 0, trxName);
        //	setName (null);
        seq.IsTableID = "N";
        seq.StartNo = INIT_NO;
        seq.CurrentNext = INIT_NO;
        seq.CurrentNextSys = INIT_SYS_NO;
        seq.IncrementNo = 1;
        seq.IsAutoSequence = "Y";
        seq.IsAudited = "N";
        seq.StartNewYear = "N";
        return seq;
    }

    /// <summary>
    /// Reproduction of <c>MSequence.validateTableIDValue()</c>.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="seq">The <c>AD_Sequence</c> row.</param>
    /// <returns><see langword="true"/> if updated.</returns>
    private static bool ValidateTableIDValue(IDictionary<string, object?> ctx, X_AD_Sequence seq)
    {
        if (seq.IsTableID != "Y")
        {
            return false;
        }

        var tableName = seq.Name;
        var AD_Column_ID = DB.GetSQLValue(null, "SELECT MAX(c.AD_Column_ID) "
                                               + "FROM AD_Table t"
                                               + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
                                               + "WHERE t.TableName='" + tableName + "'"
                                               + " AND c.ColumnName='" + tableName + "_ID'");
        if (AD_Column_ID <= 0)
        {
            return false;
        }

        //
        //  Java: MSystem system = MSystem.get(getCtx()); if (system.getIDRangeEnd() != null) IDRangeEnd = ...
        //  The ported MSystem.Get returns null where Java fails on a missing AD_System row; see the type remarks.
        var system = MSystem.Get(ctx);
        var IDRangeEnd = system?.IDRangeEnd is { } rangeEnd ? (int)rangeEnd : 0;
        var change = false;
        string? info = null;

        //	Current Next
        var sql = "SELECT MAX(" + tableName + "_ID) FROM " + tableName;
        if (IDRangeEnd > 0)
        {
            sql += " WHERE " + tableName + "_ID < " + IDRangeEnd;
        }

        var maxTableID = DB.GetSQLValue(null, sql);
        if (maxTableID < INIT_NO)
        {
            maxTableID = INIT_NO - 1;
        }

        maxTableID++;		//	Next
        if (seq.CurrentNext < maxTableID)
        {
            seq.CurrentNext = maxTableID;
            info = "CurrentNext=" + maxTableID;
            change = true;
        }

        //	Get Max System_ID used in Table
        sql = "SELECT MAX(" + tableName + "_ID) FROM " + tableName
              + " WHERE " + tableName + "_ID < " + INIT_NO;
        var maxTableSysID = DB.GetSQLValue(null, sql);
        if (maxTableSysID <= 0)
        {
            maxTableSysID = INIT_SYS_NO - 1;
        }

        maxTableSysID++;	//	Next
        if (seq.CurrentNextSys < maxTableSysID)
        {
            seq.CurrentNextSys = maxTableSysID;
            if (info is null)
            {
                info = "CurrentNextSys=" + maxTableSysID;
            }
            else
            {
                info += " - CurrentNextSys=" + maxTableSysID;
            }

            change = true;
        }

        if (info is not null)
        {
            s_log.Fine(seq.Name + " - " + info);
        }

        return change;
    }	//	validate
}	//	SequenceCheck
