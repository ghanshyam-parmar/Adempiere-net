using System.Text;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import ReportLines from I_ReportLine.
/// Port of <c>org.compiere.process.ImportReportLine</c> (511 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>System.currentTimeMillis()</c> → <see cref="DateTime.Now"/>;
/// <c>Env.ZERO</c> → <c>0m</c> (there is no such Java constant in this process).</item>
/// <item><c>DB.prepareStatement(sql, trxName)</c> + <c>setInt</c>/<c>setString</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with a positional parameter array (or <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>), because the
/// port binds the parameters when the statement is created: the Java statements that are prepared once and re-bound per
/// row are therefore re-executed per row with their parameter array.</item>
/// <item>Java keeps the <c>ResultSet</c> of the outer loop open while it executes nested statements. ADO.NET allows a
/// single active reader per connection, so the outer result is materialized first and then processed in the same
/// order (same filter, same <c>MAX(I_ReportLine_ID)</c> selection per row).</item>
/// <item><c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; JDBC's 1-based column indexes are 0-based
/// here, and JDBC's <c>getInt</c>/<c>getString</c> NULL behaviour (0/null) is supplied by the
/// <see cref="JdbcRead"/> helpers.</item>
/// <item><c>DB.TO_STRING(...)</c> → <see cref="DB.To_String(string?)"/>; <c>java.util.logging.Level.SEVERE</c> →
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>SQLException</c> has no checked counterpart; the blocks catch <see cref="Exception"/>. The empty
/// <c>catch (SQLException)</c> of the ReportSource block is kept empty, as in Java.</item>
/// <item><c>new BigDecimal(no)</c> in the <c>addLog</c> calls → the <c>int</c> is widened to the ported
/// <c>decimal?</c> parameter.</item>
/// </list>
/// <para>Omitted Java members: none functional. The private parameter fields and <c>m_DateValue</c> are kept exactly as
/// Java declares them (Java assigns <c>m_DateValue</c> in <c>prepare()</c> and never reads it again).</para>
/// </remarks>
public class ImportReportLine : SvrProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Default Report Line Set.</summary>
    private int m_PA_ReportLineSet_ID;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    /// <summary>Effective.</summary>
    private DateTime? m_DateValue;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (parameters[i].GetParameter() is null)
            {
                // Java skips parameters without a value.
            }
            else if (name == "AD_Client_ID")
            {
                // Java casts the BigDecimal parameter and calls intValue().
                m_AD_Client_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "PA_ReportLineSet_ID")
            {
                m_PA_ReportLineSet_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        //	Java: new Timestamp (System.currentTimeMillis())
        m_DateValue ??= DateTime.Now;
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + m_AD_Client_ID;

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_ReportLine " + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID, ").Append(m_AD_Client_ID).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID, 0),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" I_ErrorMsg = ' ', ")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Reset=" + no);

        //	ReportLineSetName (Default)
        if (m_PA_ReportLineSet_ID != 0)
        {
            sql = new StringBuilder("UPDATE I_ReportLine i ")
                .Append("SET ReportLineSetName=(SELECT Name FROM PA_ReportLineSet r")
                .Append(" WHERE PA_ReportLineSet_ID=").Append(m_PA_ReportLineSet_ID)
                .Append(" AND i.AD_Client_ID=r.AD_Client_ID) ")
                .Append("WHERE ReportLineSetName IS NULL AND PA_ReportLineSet_ID IS NULL")
                .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Set ReportLineSetName Default=" + no);
        }

        //	Set PA_ReportLineSet_ID
        sql = new StringBuilder("UPDATE I_ReportLine i ")
            .Append("SET PA_ReportLineSet_ID=(SELECT PA_ReportLineSet_ID FROM PA_ReportLineSet r")
            .Append(" WHERE i.ReportLineSetName=r.Name AND i.AD_Client_ID=r.AD_Client_ID) ")
            .Append("WHERE PA_ReportLineSet_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PA_ReportLineSet_ID=" + no);
        //
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid ReportLineSet, ' ")
            .Append("WHERE PA_ReportLineSet_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid ReportLineSet=" + no);

        //	Ignore if there is no Report Line Name or ID
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Ignored=NoLineName, ' ")
            .Append("WHERE PA_ReportLine_ID IS NULL AND Name IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid LineName=" + no);

        //	Validate ElementValue
        sql = new StringBuilder("UPDATE I_ReportLine i ")
            .Append("SET C_ElementValue_ID=(SELECT C_ElementValue_ID FROM C_ElementValue e")
            .Append(" WHERE i.ElementValue=e.Value AND i.AD_Client_ID=e.AD_Client_ID) ")
            .Append("WHERE C_ElementValue_ID IS NULL AND ElementValue IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set C_ElementValue_ID=" + no);

        //	Validate C_ElementValue_ID
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid ElementValue, ' ")
            .Append("WHERE C_ElementValue_ID IS NULL AND LineType<>'C'") // MReportLine.LINETYPE_Calculation
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid AccountType=" + no);

        //	Set SeqNo
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET SeqNo=I_ReportLine_ID ")
            .Append("WHERE SeqNo IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set SeqNo Default=" + no);

        //	Copy/Sync from first Row of Line
        sql = new StringBuilder("UPDATE I_ReportLine i ")
            .Append("SET (Description, SeqNo, IsSummary, IsPrinted, LineType, CalculationType, AmountType, PAAmountType, PAPeriodType, PostingType)=")
            .Append(" (SELECT Description, SeqNo, IsSummary, IsPrinted, LineType, CalculationType, AmountType, PAAmountType, PAPeriodType, PostingType")
            .Append(" FROM I_ReportLine ii WHERE i.Name=ii.Name AND i.PA_ReportLineSet_ID=ii.PA_ReportLineSet_ID")
            .Append(" AND ii.I_ReportLine_ID=(SELECT MIN(I_ReportLine_ID) FROM I_ReportLine iii")
            .Append(" WHERE i.Name=iii.Name AND i.PA_ReportLineSet_ID=iii.PA_ReportLineSet_ID)) ")
            .Append("WHERE EXISTS (SELECT *")
            .Append(" FROM I_ReportLine ii WHERE i.Name=ii.Name AND i.PA_ReportLineSet_ID=ii.PA_ReportLineSet_ID")
            .Append(" AND ii.I_ReportLine_ID=(SELECT MIN(I_ReportLine_ID) FROM I_ReportLine iii")
            .Append(" WHERE i.Name=iii.Name AND i.PA_ReportLineSet_ID=iii.PA_ReportLineSet_ID))")
            .Append(" AND I_IsImported='N'").Append(clientCheck);		//	 not if previous error
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Sync from first Row of Line=" + no);

        //	Validate IsSummary - (N) Y
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET IsSummary='N' ")
            .Append("WHERE IsSummary IS NULL OR IsSummary NOT IN ('Y','N')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsSummary Default=" + no);

        //	Validate IsPrinted - (Y) N
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET IsPrinted='Y' ")
            .Append("WHERE IsPrinted IS NULL OR IsPrinted NOT IN ('Y','N')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsPrinted Default=" + no);

        //	Validate Line Type - (S) C
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET LineType='S' ")
            .Append("WHERE LineType IS NULL OR LineType NOT IN ('S','C')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set LineType Default=" + no);

        //	Validate Optional Calculation Type - A P R S
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid CalculationType, ' ")
            .Append("WHERE CalculationType IS NOT NULL AND CalculationType NOT IN ('A','P','R','S')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid CalculationType=" + no);

        //	Convert Optional Amount Type to PAAmount Type and PAPeriodType
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET PAAmountType = substr(AmountType,1,1), PAPeriodType = substr(AmountType,1,2) ")
            .Append("WHERE AmountType IS NOT NULL AND (PAAmountType IS NULL OR PAPeriodType IS NULL) ")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Converted AmountType=" + no);

        //		Validate Optional Amount Type -
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid PAAmountType, ' ")
            .Append("WHERE PAAmountType IS NOT NULL AND UPPER(AmountType) NOT IN ('B','C','D','Q','S','R')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid AmountType=" + no);

        //		Validate Optional Period Type -
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid PAPeriodType, ' ")
            .Append("WHERE PAPeriodType IS NOT NULL AND UPPER(AmountType) NOT IN ('P','Y','T','N')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid PeriodType=" + no);

        //	Validate Optional Posting Type - A B E S R
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid CalculationType, ' ")
            .Append("WHERE PostingType IS NOT NULL AND PostingType NOT IN ('A','B','E','S','R')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid PostingType=" + no);

        //	Set PA_ReportLine_ID
        sql = new StringBuilder("UPDATE I_ReportLine i ")
            .Append("SET PA_ReportLine_ID=(SELECT MAX(PA_ReportLine_ID) FROM PA_ReportLine r")
            .Append(" WHERE i.Name=r.Name AND i.PA_ReportLineSet_ID=r.PA_ReportLineSet_ID) ")
            .Append("WHERE PA_ReportLine_ID IS NULL AND PA_ReportLineSet_ID IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PA_ReportLine_ID=" + no);

        CommitEx();

        //	-------------------------------------------------------------------
        var noInsertLine = 0;
        var noUpdateLine = 0;

        //	****	Create Missing ReportLines
        sql = new StringBuilder("SELECT DISTINCT PA_ReportLineSet_ID, Name ")
            .Append("FROM I_ReportLine ")
            .Append("WHERE I_IsImported='N' AND PA_ReportLine_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        try
        {
            //	Insert ReportLine
            var insertLineSql = "INSERT INTO PA_ReportLine "
                + "(PA_ReportLine_ID,PA_ReportLineSet_ID,"
                + "AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                + "Name,SeqNo,IsPrinted,IsSummary,LineType)"
                + "SELECT ?,PA_ReportLineSet_ID,"
                + "AD_Client_ID,AD_Org_ID,'Y',SysDate,CreatedBy,SysDate,UpdatedBy,"
                + "Name,SeqNo,IsPrinted,IsSummary,LineType "
                //jz + "FROM I_ReportLine "
                // + "WHERE PA_ReportLineSet_ID=? AND Name=? AND ROWNUM=1"		//	#2..3
                + "FROM I_ReportLine "
                + "WHERE I_ReportLine_ID=(SELECT MAX(I_ReportLine_ID) "
                + "FROM I_ReportLine "
                + "WHERE PA_ReportLineSet_ID=? AND Name=? "		//	#2..3
                //jz + clientCheck, get_TrxName());
                + clientCheck + ")";

            var reportLines = new List<(int PA_ReportLineSet_ID, string? Name)>();
            using (var statement = DB.PrepareStatement(sql.ToString(), parameters: null, trxName: Get_TrxName()))
            using (var reader = statement.ExecuteReader())
            {
                while (reader.Read())
                {
                    reportLines.Add((JdbcRead.GetInt(reader, 0), JdbcRead.GetString(reader, 1)));
                }
            }

            foreach (var reportLine in reportLines)
            {
                var PA_ReportLineSet_ID = reportLine.PA_ReportLineSet_ID;
                var Name = reportLine.Name;
                //
                try
                {
                    var PA_ReportLine_ID = DB.GetNextID(m_AD_Client_ID, "PA_ReportLine", Get_TrxName());
                    if (PA_ReportLine_ID <= 0)
                    {
                        throw new DBException("No NextID (" + PA_ReportLine_ID + ")");
                    }

                    no = DB.ExecuteUpdate(insertLineSql,
                        new object?[] { PA_ReportLine_ID, PA_ReportLineSet_ID, Name }, Get_TrxName());
                    log.Finest("Insert ReportLine = " + no + ", PA_ReportLine_ID=" + PA_ReportLine_ID);
                    noInsertLine++;
                }
                catch (Exception ex)
                {
                    log.Finest(ex.ToString());
                    continue;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Create ReportLine", e);
        }

        //	Set PA_ReportLine_ID (for newly created)
        sql = new StringBuilder("UPDATE I_ReportLine i ")
            .Append("SET PA_ReportLine_ID=(SELECT MAX(PA_ReportLine_ID) FROM PA_ReportLine r")
            .Append(" WHERE i.Name=r.Name AND i.PA_ReportLineSet_ID=r.PA_ReportLineSet_ID) ")
            .Append("WHERE PA_ReportLine_ID IS NULL AND PA_ReportLineSet_ID IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PA_ReportLine_ID=" + no);

        //	****	Update ReportLine
        sql = new StringBuilder("UPDATE PA_ReportLine r ")
            .Append("SET (Description,SeqNo,IsSummary,IsPrinted,LineType,CalculationType,AmountType,PAAmountType,PAPeriodType,PostingType,Updated,UpdatedBy)=")
            .Append(" (SELECT Description,SeqNo,IsSummary,IsPrinted,LineType,CalculationType,AmountType,PAAmountType,PAPeriodType,PostingType,SysDate,UpdatedBy")
            .Append(" FROM I_ReportLine i WHERE r.Name=i.Name AND r.PA_ReportLineSet_ID=i.PA_ReportLineSet_ID")
            .Append(" AND i.I_ReportLine_ID=(SELECT MIN(I_ReportLine_ID) FROM I_ReportLine iii")
            .Append(" WHERE i.Name=iii.Name AND i.PA_ReportLineSet_ID=iii.PA_ReportLineSet_ID)) ")
            .Append("WHERE EXISTS (SELECT *")
            .Append(" FROM I_ReportLine i WHERE r.Name=i.Name AND r.PA_ReportLineSet_ID=i.PA_ReportLineSet_ID")
            .Append(" AND i.I_ReportLine_ID=(SELECT MIN(I_ReportLine_ID) FROM I_ReportLine iii")
            .Append(" WHERE i.Name=iii.Name AND i.PA_ReportLineSet_ID=iii.PA_ReportLineSet_ID AND i.I_IsImported='N'))")
            .Append(clientCheck);
        noUpdateLine = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Update PA_ReportLine=" + noUpdateLine);

        //	-------------------------------------------------------------------
        var noInsertSource = 0;
        var noUpdateSource = 0;

        //	****	Create ReportSource
        sql = new StringBuilder("SELECT I_ReportLine_ID, PA_ReportSource_ID ")
            .Append("FROM I_ReportLine ")
            .Append("WHERE PA_ReportLine_ID IS NOT NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);

        try
        {
            //	Insert ReportSource
            var insertSourceSql = "INSERT INTO PA_ReportSource "
                + "(PA_ReportSource_ID,"
                + "AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                + "PA_ReportLine_ID,ElementType,C_ElementValue_ID) "
                + "SELECT ?,"
                + "AD_Client_ID,AD_Org_ID,'Y',SysDate,CreatedBy,SysDate,UpdatedBy,"
                + "PA_ReportLine_ID,'AC',C_ElementValue_ID "
                + "FROM I_ReportLine "
                + "WHERE I_ReportLine_ID=?"
                + " AND I_IsImported='N'"
                + clientCheck;

            //	Update ReportSource
            //jz 
            /*
            String sqlt="UPDATE PA_ReportSource "
                + "SET (ElementType,C_ElementValue_ID,Updated,UpdatedBy)="
                + " (SELECT 'AC',C_ElementValue_ID,SysDate,UpdatedBy"
                + " FROM I_ReportLine"
                + " WHERE I_ReportLine_ID=?) "
                + "WHERE PA_ReportSource_ID=?"
                + clientCheck;
            PreparedStatement pstmt_updateSource = DB.prepareStatement
                (sqlt, get_TrxName());
                */

            // Delete ReportSource - afalcone 22/02/2007 - F.R. [ 1642250 ] Import ReportLine / Very Slow Reports
            var deleteSourceSql = "DELETE FROM PA_ReportSource "
                + "WHERE C_ElementValue_ID IS NULL"
                + " AND PA_ReportSource_ID=?"
                + clientCheck;
            //End afalcone 22/02/2007 - F.R. [ 1642250 ] Import ReportLine / Very Slow Reports

            //	Set Imported = Y
            var setImportedSql = "UPDATE I_ReportLine SET I_IsImported='Y',"
                + " PA_ReportSource_ID=?, "
                + " Updated=SysDate, Processed='Y' WHERE I_ReportLine_ID=?";

            var sources = new List<(int I_ReportLine_ID, int PA_ReportSource_ID)>();
            using (var statement = DB.PrepareStatement(sql.ToString(), parameters: null, trxName: Get_TrxName()))
            using (var reader = statement.ExecuteReader())
            {
                while (reader.Read())
                {
                    sources.Add((JdbcRead.GetInt(reader, 0), JdbcRead.GetInt(reader, 1)));
                }
            }

            foreach (var source in sources)
            {
                var I_ReportLine_ID = source.I_ReportLine_ID;
                var PA_ReportSource_ID = source.PA_ReportSource_ID;
                //
                if (PA_ReportSource_ID == 0)			//	New ReportSource
                {
                    try
                    {
                        PA_ReportSource_ID = DB.GetNextID(m_AD_Client_ID, "PA_ReportSource", Get_TrxName());
                        if (PA_ReportSource_ID <= 0)
                        {
                            throw new DBException("No NextID (" + PA_ReportSource_ID + ")");
                        }

                        no = DB.ExecuteUpdate(insertSourceSql,
                            new object?[] { PA_ReportSource_ID, I_ReportLine_ID }, Get_TrxName());
                        log.Finest("Insert ReportSource = " + no + ", I_ReportLine_ID=" + I_ReportLine_ID
                            + ", PA_ReportSource_ID=" + PA_ReportSource_ID);
                        noInsertSource++;
                    }
                    catch (Exception ex)
                    {
                        log.Finest("Insert ReportSource - " + ex);
                        sql = new StringBuilder("UPDATE I_ReportLine i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                            .Append(DB.To_String("Insert ElementSource: " + ex))
                            .Append("WHERE I_ReportLine_ID=").Append(I_ReportLine_ID);
                        DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                        continue;
                    }
                }
                else								//	update Report Source
                {
                    //jz
                    var sqlt = "UPDATE PA_ReportSource "
                        + "SET (ElementType,C_ElementValue_ID,Updated,UpdatedBy)="
                        + " (SELECT CAST('AC' AS CHAR(2)),C_ElementValue_ID,SysDate,UpdatedBy"  //jz
                        + " FROM I_ReportLine"
                        + " WHERE I_ReportLine_ID=" + I_ReportLine_ID + ") "
                        + "WHERE PA_ReportSource_ID=" + PA_ReportSource_ID + " "
                        + clientCheck;
                    //pstmt_updateSource.setInt(1, I_ReportLine_ID);
                    //pstmt_updateSource.setInt(2, PA_ReportSource_ID);
                    try
                    {
                        no = DB.ExecuteUpdate(sqlt, parameters: null, trxName: Get_TrxName());
                        //no = DB.executeUpdate(sqlt, get_TrxName());
                        log.Finest("Update ReportSource = " + no + ", I_ReportLine_ID=" + I_ReportLine_ID
                            + ", PA_ReportSource_ID=" + PA_ReportSource_ID);
                        noUpdateSource++;
                    }
                    catch (Exception ex)
                    {
                        log.Finest("Update ReportSource - " + ex);
                        sql = new StringBuilder("UPDATE I_ReportLine i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                            .Append(DB.To_String("Update ElementSource: " + ex))
                            .Append("WHERE I_ReportLine_ID=").Append(I_ReportLine_ID);
                        DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                        continue;
                    }
                }	//	update source

                //	Set Imported to Y
                no = DB.ExecuteUpdate(setImportedSql,
                    new object?[] { PA_ReportSource_ID, I_ReportLine_ID }, Get_TrxName());
                if (no != 1)
                {
                    log.Log(LogLevel.Severe, "Set Imported=" + no);
                }

                //
                // afalcone 22/02/2007 - F.R. [ 1642250 ] Import ReportLine / Very Slow Reports
                // Delete report sources with null account
                no = DB.ExecuteUpdate(deleteSourceSql, new object?[] { PA_ReportSource_ID }, Get_TrxName());
                log.Finest("Delete ReportSource with Null Account= " + no + ", I_ReportLine_ID=" + I_ReportLine_ID
                    + ", PA_ReportSource_ID=" + PA_ReportSource_ID);
                // End afalcone 22/02/2007 - F.R. [ 1642250 ] Import ReportLine / Very Slow Reports

                CommitEx();
            }
        }
        catch (Exception)
        {
            // Java swallows the SQLException of this block.
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_ReportLine ")
            .Append("SET I_IsImported='N', Updated=SysDate ")
            .Append("WHERE I_IsImported<>'Y'").Append(clientCheck);

        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        AddLog(0, null, noInsertLine, "@PA_ReportLine_ID@: @Inserted@");
        AddLog(0, null, noUpdateLine, "@PA_ReportLine_ID@: @Updated@");
        AddLog(0, null, noInsertSource, "@PA_ReportSource_ID@: @Inserted@");
        AddLog(0, null, noUpdateSource, "@PA_ReportSource_ID@: @Updated@");

        return "";
    }   //	doIt
}   //	ImportReportLine
