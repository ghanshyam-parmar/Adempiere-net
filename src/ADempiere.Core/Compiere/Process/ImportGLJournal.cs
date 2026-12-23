using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import GL Journal Batch/JournalLine from I_Journal.
/// Port of <c>org.compiere.process.ImportGLJournal</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>MJournalBatch</c>, <c>MJournal</c> and <c>MJournalLine</c> are not on disk. The same
/// <c>GL_JournalBatch</c>, <c>GL_Journal</c> and <c>GL_JournalLine</c> rows are created through the generated
/// <see cref="X_GL_JournalBatch"/>, <see cref="X_GL_Journal"/> and <see cref="X_GL_JournalLine"/> classes. The
/// behaviour of the missing model classes that is reproduced here is: the default values of
/// <c>MJournalBatch(ctx, 0, trxName)</c> (in <see cref="NewJournalBatch"/>), <c>MJournal(ctx, 0, trxName)</c>
/// (in <see cref="NewJournal"/>), <c>MJournalLine(MJournal)</c> (in <see cref="NewJournalLine"/>),
/// <c>MJournal.setCurrency</c> (in <see cref="SetJournalCurrency"/>), <c>MJournal.setDateAcct</c> (in
/// <see cref="SetJournalDateAcct"/>), <c>MJournalLine.setCurrency</c>/<c>setCurrencyRate</c> (in
/// <see cref="SetLineCurrency"/> and <see cref="SetLineCurrencyRate"/>) and <c>MJournalLine.setAmtAcct</c> (in
/// <see cref="SetAmtAcct"/>). The generated classes emit some of the columns that the Java model setters write as
/// read-only (<c>GL_JournalBatch.DocumentNo</c>, <c>GL_Journal.C_AcctSchema_ID</c>/<c>GL_JournalBatch_ID</c>/
/// <c>DocumentNo</c>, <c>GL_JournalLine.AmtAcctDr</c>/<c>AmtAcctCr</c>/<c>CurrencyRate</c>); those writes go through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item><c>ModelValidationEngine.get().fireImportValidate(...)</c> is omitted everywhere: the engine is not ported
/// (see <c>ModelValidator</c>), so there is no import-validation hook to call.</item>
/// <item>Gap: <c>PO.Save</c> does not evaluate document numbers (see its remarks). Java's <c>MJournalBatch.save</c>/
/// <c>MJournal.save</c> generate <c>DocumentNo</c> when the import does not supply one; the port stores the row without
/// a generated number, so later saves keep the column <see langword="null"/>.</item>
/// <item>Java's <c>Trx.run((String trxName) -&gt; { ... })</c> becomes <see cref="Trx.Run(Action{string})"/>; the
/// <c>PreparedStatement</c>/<c>ResultSet</c> try/finally closing becomes <c>using</c> declarations, so the explicit
/// <c>pstmt.close(); pstmt = null;</c> clean-up blocks have no counterpart.</item>
/// <item>Java keeps the <c>I_GLJournal</c> <c>ResultSet</c> open while saving the journal records; ADO.NET allows a
/// single active reader per connection, so the import rows are materialized first and then processed in the same
/// order.</item>
/// <item>Java's <c>BigDecimal</c> arithmetic in <c>setAmtAcct</c> works on <c>double</c> values, which is preserved here
/// (<see cref="SetAmtAcct"/>) so that the infinity/NaN checks behave exactly as in Java; <c>Env.ZERO</c> becomes
/// <c>0m</c> and <c>Env.ONE</c> becomes <c>1m</c> because the ported <c>Env</c> has no arithmetic constants. The source
/// amounts of the line are read with <c>?? 0m</c> only to satisfy the nullable value type; the validation SQL of the
/// class guarantees the import amounts are not null.</item>
/// <item>Java's <c>new Timestamp(System.currentTimeMillis())</c> string conversion in the description becomes
/// <see cref="DateTime.ToString(string, IFormatProvider)"/> with the Java <c>Timestamp.toString</c> format; the value is
/// only part of a free-text description.</item>
/// <item>Java's <c>catch (SQLException)</c> and its checked <c>Exception</c> declarations have no checked counterpart;
/// the affected blocks catch <see cref="Exception"/>. Java's <c>DB.executeUpdate</c> (which suppresses errors) is
/// <see cref="DB.ExecuteUpdate"/>, <c>DB.getSQLValue</c> is <see cref="DB.GetSQLValue"/>, and the SQL text — including
/// the Oracle <c>TO_NCHAR</c>/<c>TRUNC</c> expressions — is kept verbatim. Java's <c>ex.getLocalizedMessage()</c> becomes
/// <see cref="Exception.Message"/> (the ported <c>AdempiereException</c> exposes <c>GetLocalizedMessage</c> only on that
/// type).</item>
/// </list>
/// </remarks>
public class ImportGLJournal : SvrProcess, ImportProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Organization to be imported to.</summary>
    private int m_AD_Org_ID;

    /// <summary>Acct Schema to be imported to.</summary>
    private int m_C_AcctSchema_ID;

    /// <summary>Default Date.</summary>
    private DateTime? m_DateAcct;

    /// <summary>Delete old Imported.</summary>
    private bool m_DeleteOldImported;

    /// <summary>Don't import.</summary>
    private bool m_IsValidateOnly;

    /// <summary>Import if no Errors.</summary>
    private bool m_IsImportOnlyNoErrors = true;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                // Java has an empty statement here.
            }
            else if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else if (name == "AD_Org_ID")
            {
                m_AD_Org_ID = para[i].GetParameterAsInt();
            }
            else if (name == "C_AcctSchema_ID")
            {
                m_C_AcctSchema_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DateAcct")
            {
                m_DateAcct = (DateTime?)para[i].GetParameter();
            }
            else if (name == "IsValidateOnly")
            {
                m_IsValidateOnly = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "IsImportOnlyNoErrors")
            {
                m_IsImportOnlyNoErrors = "Y".Equals(para[i].GetParameter());
            }
            else if (name == "DeleteOldImported")
            {
                m_DeleteOldImported = "Y".Equals(para[i].GetParameter());
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("IsValidateOnly=" + m_IsValidateOnly + ", IsImportOnlyNoErrors=" + m_IsImportOnlyNoErrors);
        var clientCheck = " AND AD_Client_ID=" + m_AD_Client_ID;
        Trx.Run(trxName =>
        {
            var sql = new StringBuilder();
            var no = 0;
            //	****	Prepare	****

            //	Delete Old Imported
            if (m_DeleteOldImported)
            {
                sql = new StringBuilder("DELETE I_GLJournal "
                                        + "WHERE I_IsImported='Y'").Append(clientCheck);
                no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
                log.Fine("Delete Old Impored =" + no);
            }

            // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_BEFORE_VALIDATE);
            //	omitted: the validation engine is not ported.

            //	Set IsActive, Created/Updated
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET IsActive = COALESCE (IsActive, 'Y'),"
                                    + " Created = COALESCE (Created, SysDate),"
                                    + " CreatedBy = COALESCE (CreatedBy, 0),"
                                    + " Updated = COALESCE (Updated, SysDate),"
                                    + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                                    + " I_ErrorMsg = ' ',"
                                    + " I_IsImported = 'N' "
                                    + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Info("Reset=" + no);

            //	Set Client from Name
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET AD_Client_ID=(SELECT c.AD_Client_ID FROM AD_Client c WHERE c.Value=i.ClientValue) "
                                    + "WHERE (AD_Client_ID IS NULL OR AD_Client_ID=0) AND ClientValue IS NOT NULL "
                                    + "AND I_IsImported<>'Y'");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Client from Value=" + no);

            //	Set Default Client, Doc Org, AcctSchema, DatAcct
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(m_AD_Client_ID).Append("),"
                                    + " AD_OrgDoc_ID = COALESCE (AD_OrgDoc_ID,").Append(m_AD_Org_ID).Append("),");
            if (m_C_AcctSchema_ID != 0)
            {
                sql.Append(" C_AcctSchema_ID = COALESCE (C_AcctSchema_ID,").Append(m_C_AcctSchema_ID).Append("),");
            }

            var dateAcct = m_DateAcct;
            if (dateAcct is not null)
            {
                sql.Append(" DateAcct = COALESCE (DateAcct,").Append(DB.To_Date(dateAcct.Value)).Append("),");
            }

            sql.Append(" Updated = COALESCE (Updated, SysDate) "
                       + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Client/DocOrg/Default=" + no);

            //	Error Doc Org
            sql = new StringBuilder("UPDATE I_GLJournal o "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Doc Org, ' "
                                    + "WHERE (AD_OrgDoc_ID IS NULL OR AD_OrgDoc_ID=0"
                                    + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_OrgDoc_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                    + " AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Doc Org=" + no);
            }

            //	Set AcctSchema
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_AcctSchema_ID=(SELECT a.C_AcctSchema_ID FROM C_AcctSchema a "
                                    + "WHERE i.AcctSchemaName=a.Name AND i.AD_Client_ID=a.AD_Client_ID) "
                                    + "WHERE C_AcctSchema_ID IS NULL AND AcctSchemaName IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set AcctSchema from Name=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_AcctSchema_ID=(SELECT c.C_AcctSchema1_ID FROM AD_ClientInfo c WHERE c.AD_Client_ID=i.AD_Client_ID) "
                                    + "WHERE C_AcctSchema_ID IS NULL AND AcctSchemaName IS NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set AcctSchema from Client=" + no);
            //	Error AcctSchema
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	|| ' ERR=Invalid AcctSchema, ' "
                                    + "WHERE (C_AcctSchema_ID IS NULL OR C_AcctSchema_ID=0 "
                                    + "OR NOT EXISTS (SELECT * FROM C_AcctSchema a WHERE i.AD_Client_ID=a.AD_Client_ID)) "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid AcctSchema=" + no);
            }

            //	Set DateAcct (mandatory)
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET DateAcct=SysDate "
                                    + "WHERE DateAcct IS NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set DateAcct=" + no);

            //	Document Type
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_DocType_ID=(SELECT d.C_DocType_ID FROM C_DocType d "
                                    + "WHERE d.Name=i.DocTypeName AND d.DocBaseType='GLJ' AND i.AD_Client_ID=d.AD_Client_ID) "
                                    + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set DocType=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	|| ' ERR=Invalid DocType, ' "
                                    + "WHERE (C_DocType_ID IS NULL OR C_DocType_ID=0 "
                                    + "OR NOT EXISTS (SELECT * FROM C_DocType d WHERE i.AD_Client_ID=d.AD_Client_ID AND d.DocBaseType='GLJ')) "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid DocType=" + no);
            }

            //	GL Category
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET GL_Category_ID=(SELECT c.GL_Category_ID FROM GL_Category c "
                                    + "WHERE c.Name=i.CategoryName AND i.AD_Client_ID=c.AD_Client_ID) "
                                    + "WHERE GL_Category_ID IS NULL AND CategoryName IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set DocType=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	|| ' ERR=Invalid Category, ' "
                                    + "WHERE (GL_Category_ID IS NULL OR GL_Category_ID=0) "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid GLCategory=" + no);
            }

            //	Set Currency
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_Currency_ID=(SELECT c.C_Currency_ID FROM C_Currency c "
                                    + "WHERE c.ISO_Code=i.ISO_Code AND c.AD_Client_ID IN (0,i.AD_Client_ID)) "
                                    + "WHERE C_Currency_ID IS NULL AND ISO_Code IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Currency from ISO=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_Currency_ID=(SELECT a.C_Currency_ID FROM C_AcctSchema a "
                                    + "WHERE a.C_AcctSchema_ID=i.C_AcctSchema_ID AND a.AD_Client_ID=i.AD_Client_ID) "
                                    + "WHERE C_Currency_ID IS NULL AND ISO_Code IS NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Default Currency=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	|| ' ERR=Invalid Currency, ' "
                                    + "WHERE (C_Currency_ID IS NULL OR C_Currency_ID=0) "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Currency=" + no);
            }

            //	Set Conversion Type
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET ConversionTypeValue='S' "
                                    + "WHERE C_ConversionType_ID IS NULL AND ConversionTypeValue IS NULL "
                                    + "AND I_IsImported='N'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set CurrencyType Value to Spot =" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_ConversionType_ID=(SELECT c.C_ConversionType_ID FROM C_ConversionType c "
                                    + "WHERE c.Value=i.ConversionTypeValue AND c.AD_Client_ID IN (0,i.AD_Client_ID)) "
                                    + "WHERE C_ConversionType_ID IS NULL AND ConversionTypeValue IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set CurrencyType from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid CurrencyType, ' "
                                    + "WHERE (C_ConversionType_ID IS NULL OR C_ConversionType_ID=0) AND ConversionTypeValue IS NOT NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid CurrencyTypeValue=" + no);
            }

            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=No ConversionType, ' "
                                    + "WHERE (C_ConversionType_ID IS NULL OR C_ConversionType_ID=0) "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("No CourrencyType=" + no);
            }

            //	Set/Overwrite Home Currency Rate
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET CurrencyRate=? WHERE EXISTS (SELECT * FROM C_AcctSchema a "
                                    + "WHERE a.C_AcctSchema_ID=i.C_AcctSchema_ID AND a.C_Currency_ID=i.C_Currency_ID) "
                                    + "AND C_Currency_ID IS NOT NULL AND I_IsImported<>?").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), new object?[] { 1, "Y" }, trxName);
            log.Fine("Set Home CurrencyRate=" + no);
            //	Set Currency Rate
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET CurrencyRate=(SELECT MAX(r.MultiplyRate) FROM C_Conversion_Rate r, C_AcctSchema s "
                                    + "WHERE s.C_AcctSchema_ID=i.C_AcctSchema_ID AND s.AD_Client_ID=i.AD_Client_ID "
                                    + "AND r.C_Currency_ID=i.C_Currency_ID AND r.C_Currency_ID_TO=s.C_Currency_ID "
                                    + "AND r.AD_Client_ID=i.AD_Client_ID AND r.AD_Org_ID=i.AD_OrgDoc_ID "
                                    + "AND r.C_ConversionType_ID=i.C_ConversionType_ID "
                                    + "AND i.DateAcct BETWEEN r.ValidFrom AND r.ValidTo "
                                    //	ORDER BY ValidFrom DESC
                                    + ") WHERE CurrencyRate IS NULL OR CurrencyRate=0 AND C_Currency_ID>0 "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Org Rate=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET CurrencyRate=(SELECT MAX(r.MultiplyRate) FROM C_Conversion_Rate r, C_AcctSchema s "
                                    + "WHERE s.C_AcctSchema_ID=i.C_AcctSchema_ID AND s.AD_Client_ID=i.AD_Client_ID "
                                    + "AND r.C_Currency_ID=i.C_Currency_ID AND r.C_Currency_ID_TO=s.C_Currency_ID "
                                    + "AND r.AD_Client_ID=i.AD_Client_ID "
                                    + "AND r.C_ConversionType_ID=i.C_ConversionType_ID "
                                    + "AND i.DateAcct BETWEEN r.ValidFrom AND r.ValidTo "
                                    //	ORDER BY ValidFrom DESC
                                    + ") WHERE CurrencyRate IS NULL OR CurrencyRate=0 AND C_Currency_ID>0 "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Client Rate=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=No Rate, ' "
                                    + "WHERE CurrencyRate IS NULL OR CurrencyRate=0 "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("No Rate=" + no);
            }

            //	Set Period
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_Period_ID=(SELECT MAX(p.C_Period_ID) FROM C_Period p "
                                    + "INNER JOIN C_Year y ON (y.C_Year_ID=p.C_Year_ID) "
                                    + "INNER JOIN AD_ClientInfo c ON (c.C_Calendar_ID=y.C_Calendar_ID) "
                                    + "WHERE c.AD_Client_ID=i.AD_Client_ID "
                                    // globalqss - cruiz - Bug [ 1577712 ] Financial Period Bug
                                    + "AND i.DateAcct BETWEEN p.StartDate AND p.EndDate AND p.IsActive='Y' AND p.PeriodType='S') "
                                    + "WHERE C_Period_ID IS NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Period=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Period, ' "
                                    + "WHERE C_Period_ID IS NULL OR C_Period_ID NOT IN "
                                    + "(SELECT C_Period_ID FROM C_Period p "
                                    + "INNER JOIN C_Year y ON (y.C_Year_ID=p.C_Year_ID) "
                                    + "INNER JOIN AD_ClientInfo c ON (c.C_Calendar_ID=y.C_Calendar_ID) "
                                    + "WHERE c.AD_Client_ID=i.AD_Client_ID "
                                    // globalqss - cruiz - Bug [ 1577712 ] Financial Period Bug
                                    + "AND i.DateAcct BETWEEN p.StartDate AND p.EndDate AND p.IsActive='Y' AND p.PeriodType='S') "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Period=" + no);
            }

            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' WARN=Period Closed, '  "
                                    + "WHERE C_Period_ID IS NOT NULL AND NOT EXISTS "
                                    + "(SELECT * FROM C_PeriodControl pc WHERE pc.C_Period_ID=i.C_Period_ID AND DocBaseType='GLJ' AND PeriodStatus='O') "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Period Closed=" + no);
            }

            //	Posting Type
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET PostingType='A' "
                                    + "WHERE PostingType IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Actual PostingType=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid PostingType, '  "
                                    + "WHERE PostingType IS NULL OR NOT EXISTS "
                                    + "(SELECT * FROM AD_Ref_List r WHERE r.AD_Reference_ID=125 AND i.PostingType=r.Value) "
                                    + "AND I_IsImported<>'Y' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid PostingTypee=" + no);
            }

            //	** Account Elements (optional) **
            sql = new StringBuilder("UPDATE I_GLJournal i SET C_ValidCombination_ID=(SELECT MAX(C_ValidCombination_ID) ")
                .Append("FROM C_ValidCombination vc WHERE vc.Alias=i.Alias) ")
                .Append("WHERE I_IsImported<>'Y' AND C_ValidCombination_ID IS NULL AND Alias IS NOT NULL ");

            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Valid Combination =" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'') ||'ERR=Invalid Alias for C_ValidCombination_ID'  ")
                .Append("WHERE I_IsImported<>'Y' AND C_ValidCombination_ID IS NULL AND Alias IS NOT NULL ");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Valid Combination Not Found =" + no);

            //	Set Org from Name (* is overwritten and default)
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET AD_Org_ID=COALESCE((SELECT o.AD_Org_ID FROM AD_Org o "
                                    + "WHERE o.Value=i.OrgValue AND o.IsSummary='N' AND i.AD_Client_ID=o.AD_Client_ID),AD_Org_ID) "
                                    + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0) AND OrgValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'");
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Org from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET AD_Org_ID=AD_OrgDoc_ID "
                                    + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0) AND OrgValue IS NULL AND AD_OrgDoc_ID IS NOT NULL AND AD_OrgDoc_ID<>0 "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Org from Doc Org=" + no);
            //	Error Org
            sql = new StringBuilder("UPDATE I_GLJournal o "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Org, ' "
                                    + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0 "
                                    + "OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N'))) "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Org=" + no);
            }

            //	Set Account
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET Account_ID=(SELECT MAX(ev.C_ElementValue_ID) FROM C_ElementValue ev "
                                    + "INNER JOIN C_Element e ON (e.C_Element_ID=ev.C_Element_ID) "
                                    + "INNER JOIN C_AcctSchema_Element ase ON (e.C_Element_ID=ase.C_Element_ID AND ase.ElementType='AC') "
                                    + "WHERE ev.Value=i.AccountValue AND ev.IsSummary='N' "
                                    + "AND i.C_AcctSchema_ID=ase.C_AcctSchema_ID AND i.AD_Client_ID=ev.AD_Client_ID) "
                                    + "WHERE Account_ID IS NULL AND AccountValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Account from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Account, ' "
                                    + "WHERE (Account_ID IS NULL OR Account_ID=0) "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Account=" + no);
            }

            //	Set BPartner
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_BPartner_ID=(SELECT bp.C_BPartner_ID FROM C_BPartner bp "
                                    + "WHERE bp.Value=i.BPartnerValue AND bp.IsSummary='N' AND i.AD_Client_ID=bp.AD_Client_ID) "
                                    + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set BPartner from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid BPartner, ' "
                                    + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid BPartner=" + no);
            }

            //	Set Product
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET M_Product_ID=(SELECT MAX(p.M_Product_ID) FROM M_Product p "
                                    + "WHERE (p.Value=i.ProductValue OR p.UPC=i.UPC OR p.SKU=i.SKU) "
                                    + "AND p.IsSummary='N' AND i.AD_Client_ID=p.AD_Client_ID) "
                                    + "WHERE M_Product_ID IS NULL AND (ProductValue IS NOT NULL OR UPC IS NOT NULL OR SKU IS NOT NULL) "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Product from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Product, ' "
                                    + "WHERE M_Product_ID IS NULL AND (ProductValue IS NOT NULL OR UPC IS NOT NULL OR SKU IS NOT NULL) "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Product=" + no);
            }

            //	Set Project
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET C_Project_ID=(SELECT p.C_Project_ID FROM C_Project p "
                                    + "WHERE p.Value=i.ProjectValue AND p.IsSummary='N' AND i.AD_Client_ID=p.AD_Client_ID) "
                                    + "WHERE C_Project_ID IS NULL AND ProjectValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set Project from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid Project,' "
                                    + "WHERE C_Project_ID IS NULL AND ProjectValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid Project=" + no);
            }

            //	Set TrxOrg
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET AD_OrgTrx_ID=(SELECT o.AD_Org_ID FROM AD_Org o "
                                    + "WHERE o.Value=i.OrgTrxValue AND o.IsSummary='N' AND i.AD_Client_ID=o.AD_Client_ID) "
                                    + "WHERE AD_OrgTrx_ID IS NULL AND OrgTrxValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set OrgTrx from Value=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_IsImported='E', I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid OrgTrx, ' "
                                    + "WHERE AD_OrgTrx_ID IS NULL AND OrgTrxValue IS NOT NULL "
                                    + "AND (C_ValidCombination_ID IS NULL OR C_ValidCombination_ID=0) AND I_IsImported<>'Y' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Invalid OrgTrx=" + no);
            }

            //	Source Amounts
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET AmtSourceDr = 0 "
                                    + "WHERE AmtSourceDr IS NULL "
                                    + "AND I_IsImported<>'Y' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Set 0 Source Dr=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET AmtSourceCr = 0 "
                                    + "WHERE AmtSourceCr IS NULL "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_ErrorMsg=COALESCE(I_ErrorMsg,'')	|| ' WARN=Zero Source Balance, ' "
                                    + "WHERE (AmtSourceDr-AmtSourceCr)=0 "
                                    + "AND I_IsImported<>'Y' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Zero Source Balance=" + no);
            }

            //	Accounted Amounts (Only if No Error)
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET AmtAcctDr = ROUND(AmtSourceDr * CurrencyRate, 2) "    //	HARDCODED rounding
                                    + "WHERE AmtAcctDr IS NULL OR AmtAcctDr=0 "
                                    + "AND I_IsImported='N' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET AmtAcctCr = ROUND(AmtSourceCr * CurrencyRate, 2) "
                                    + "WHERE AmtAcctCr IS NULL OR AmtAcctCr=0 "
                                    + "AND I_IsImported='N' ").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            log.Fine("Calculate Acct Cr=" + no);
            sql = new StringBuilder("UPDATE I_GLJournal i "
                                    + "SET I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' WARN=Zero Acct Balance, ' "
                                    + "WHERE (AmtSourceDr-AmtSourceCr)<>0 AND (AmtAcctDr-AmtAcctCr)=0 "
                                    + "AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            if (no != 0)
            {
                log.Warning("Zero Acct Balance=" + no);
            }

            //AZ Goodwill
            //BF: 2391401 Remove account balance limitation in Import GL Journal
            /*
            sql = new StringBuilder("UPDATE I_GLJournal i "
                + "SET I_ErrorMsg=COALESCE(I_ErrorMsg,'') ||'WARN=Check Acct Balance, ' "
                + "WHERE ABS(AmtAcctDr-AmtAcctCr)>100000000"	//	100 mio
                + " AND I_IsImported<>'Y'").append(clientCheck);
            no = DB.executeUpdate(sql.toString(), get_TrxName());
            if (no != 0)
                log.warning("Check Acct Balance=" + no);
            */
            /*********************************************************************/

            //	Get Balance
            sql = new StringBuilder("SELECT SUM(AmtSourceDr)-SUM(AmtSourceCr), SUM(AmtAcctDr)-SUM(AmtAcctCr) "
                                    + "FROM I_GLJournal "
                                    + "WHERE I_IsImported='N'").Append(clientCheck);
            try
            {
                using var preparedStatement = DB.PrepareStatement(sql.ToString(), trxName: trxName);
                using var resultSet = preparedStatement.ExecuteReader();
                if (resultSet.Read())
                {
                    var source = resultSet.IsDBNull(1) ? (decimal?)null : resultSet.GetDecimal(1);
                    var acct = resultSet.IsDBNull(2) ? (decimal?)null : resultSet.GetDecimal(2);
                    if (source is not null && source.Value == 0m
                                             && acct is not null && acct.Value == 0m)
                    {
                        log.Info("Import Balance = 0");
                    }
                    else
                    {
                        log.Warning("Balance Source=" + source + ", Acct=" + acct);
                    }

                    if (source is not null)
                    {
                        AddLog(0, null, source, "@AmtSourceDr@ - @AmtSourceCr@");
                    }

                    if (acct is not null)
                    {
                        AddLog(0, null, acct, "@AmtAcctDr@ - @AmtAcctCr@");
                    }
                }
            }
            catch (Exception ex)
            {
                log.Log(LogLevel.Severe, sql.ToString(), ex);
            }
            // Java's finally pstmt.close() blocks are covered by the using declarations.
        });

        //	Count Errors
        var errors = DB.GetSQLValue(null, "SELECT COUNT(*) FROM I_GLJournal WHERE I_IsImported NOT IN ('Y','N') " + clientCheck);
        if (errors != 0)
        {
            if (m_IsValidateOnly || m_IsImportOnlyNoErrors)
            {
                throw new AdempiereException("@Errors@=" + errors);
            }
        }

        if (m_IsValidateOnly)
        {
            return "@Errors@=" + errors;
        }

        log.Info("Validation Errors=" + errors);

        Trx.Run(trxName =>
        {
            /*********************************************************************/
            int no;
            var noInsert = 0;
            var noInsertJournal = 0;
            var noInsertLine = 0;
            var sql = new StringBuilder();
            X_GL_JournalBatch? batch = null;        //	Change Batch per Batch DocumentNo
            var BatchDocumentNo = "";
            X_GL_Journal? journal = null;
            var JournalDocumentNo = "";
            DateTime? DateAcct = null;

            //	Go through Journal Records
            sql = new StringBuilder("SELECT * FROM I_GLJournal "
                                    + "WHERE I_IsImported='N'").Append(clientCheck).Append(" ")
                .Append("ORDER BY COALESCE(BatchDocumentNo, TO_NCHAR(I_GLJournal_ID)||' '), COALESCE(JournalDocumentNo, " +
                        "TO_NCHAR(I_GLJournal_ID)||' '), C_AcctSchema_ID, PostingType, C_DocType_ID, GL_Category_ID, " +
                        "C_Currency_ID, TRUNC(DateAcct, 'DD'), Line, I_GLJournal_ID ");
            try
            {
                // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
                var imports = new List<X_I_GLJournal>();
                using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: trxName))
                using (var rs = pstmt.ExecuteReader())
                {
                    while (rs.Read())
                    {
                        imports.Add(new X_I_GLJournal(GetCtx(), rs, trxName));
                    }
                }

                //
                foreach (var imp in imports)
                {
                    // ModelValidationEngine.get().fireImportValidate(this, imp, null, ImportValidator.TIMING_AFTER_VALIDATE);
                    //	omitted: the validation engine is not ported.
                    //	New Batch if Batch Document No changes
                    var impBatchDocumentNo = imp.BatchDocumentNo;
                    if (impBatchDocumentNo is null)
                    {
                        impBatchDocumentNo = "";
                    }

                    if (batch is null
                        || imp.IsCreateNewBatch == "Y"
                        || journal!.C_AcctSchema_ID != imp.C_AcctSchema_ID
                        || !BatchDocumentNo.Equals(impBatchDocumentNo))
                    {
                        BatchDocumentNo = impBatchDocumentNo;    //	cannot compare real DocumentNo
                        batch = NewJournalBatch(trxName);
                        batch.SetClientOrg(imp.AD_Client_ID, imp.AD_OrgDoc_ID);
                        var batchDocumentNo = imp.BatchDocumentNo;
                        if (batchDocumentNo is not null && batchDocumentNo.Length > 0)
                        {
                            batch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_DocumentNo, batchDocumentNo);
                        }

                        batch.C_DocType_ID = imp.C_DocType_ID;
                        batch.PostingType = imp.PostingType;
                        var description = imp.BatchDescription;
                        if (description is null || description.Length == 0)
                        {
                            description = "*Import-";
                        }
                        else
                        {
                            description += " *Import-";
                        }

                        description += DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                        batch.Description = description;
                        if (!batch.Save())
                        {
                            log.Log(LogLevel.Severe, "Batch not saved");
                            var ex = CLogger.RetrieveException();
                            if (ex is not null)
                            {
                                AddLog(0, null, null, ex.Message);
                                throw ex;
                            }

                            break;
                        }

                        noInsert++;
                        journal = null;
                    }

                    //	Journal
                    var impJournalDocumentNo = imp.JournalDocumentNo;
                    if (impJournalDocumentNo is null)
                    {
                        impJournalDocumentNo = "";
                    }

                    var impDateAcct = TimeUtil.GetDay(imp.DateAcct);
                    if (journal is null
                        || imp.IsCreateNewJournal == "Y"
                        || !JournalDocumentNo.Equals(impJournalDocumentNo)
                        || journal.C_DocType_ID != imp.C_DocType_ID
                        || journal.GL_Category_ID != imp.GL_Category_ID
                        || !string.Equals(journal.PostingType, imp.PostingType, StringComparison.Ordinal)
                        || journal.C_Currency_ID != imp.C_Currency_ID
                        || impDateAcct != DateAcct
                       )
                    {
                        JournalDocumentNo = impJournalDocumentNo;    //	cannot compare real DocumentNo
                        DateAcct = impDateAcct;
                        journal = NewJournal(trxName);
                        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_GL_JournalBatch_ID, batch!.GL_JournalBatch_ID);
                        journal.SetClientOrg(imp.AD_Client_ID, imp.AD_OrgDoc_ID);
                        //
                        var description = imp.BatchDescription;
                        if (description is null || description.Length == 0)
                        {
                            description = "(Import)";
                        }

                        journal.Description = description;
                        var journalDocumentNo = imp.JournalDocumentNo;
                        if (journalDocumentNo is not null && journalDocumentNo.Length > 0)
                        {
                            journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_DocumentNo, journalDocumentNo);
                        }

                        //
                        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_C_AcctSchema_ID, imp.C_AcctSchema_ID);
                        journal.C_DocType_ID = imp.C_DocType_ID;
                        journal.GL_Category_ID = imp.GL_Category_ID;
                        journal.PostingType = imp.PostingType;
                        journal.GL_Budget_ID = imp.GL_Budget_ID;
                        //
                        SetJournalCurrency(journal, imp.C_Currency_ID, imp.C_ConversionType_ID, imp.CurrencyRate);
                        //
                        journal.C_Period_ID = imp.C_Period_ID;
                        SetJournalDateAcct(journal, imp.DateAcct);        //	sets Period if not defined
                        journal.DateDoc = imp.DateAcct;
                        //
                        if (!journal.Save())
                        {
                            log.Log(LogLevel.Severe, "Journal not saved");
                            var ex = CLogger.RetrieveException();
                            if (ex is not null)
                            {
                                AddLog(0, null, null, ex.Message);
                                throw ex;
                            }

                            break;
                        }

                        noInsertJournal++;
                    }

                    //	Lines
                    var line = NewJournalLine(journal!);
                    // ModelValidationEngine.get().fireImportValidate(this, imp, line, ImportValidator.TIMING_BEFORE_IMPORT);
                    //	omitted: the validation engine is not ported.
                    line.Description = imp.Description;
                    SetLineCurrency(line, imp.C_Currency_ID, imp.C_ConversionType_ID, imp.CurrencyRate);
                    //	Set/Get Account Combination
                    if (imp.C_ValidCombination_ID == 0)
                    {
                        var acct = MAccount.Get(GetCtx(), imp.AD_Client_ID, imp.AD_Org_ID,
                            imp.C_AcctSchema_ID, imp.Account_ID, 0,
                            imp.M_Product_ID, imp.C_BPartner_ID, imp.AD_OrgTrx_ID,
                            imp.C_LocFrom_ID, imp.C_LocTo_ID, imp.C_SalesRegion_ID,
                            imp.C_Project_ID, imp.C_Campaign_ID, imp.C_Activity_ID,
                            imp.User1_ID, imp.User2_ID, imp.User3_ID, imp.User4_ID, 0, 0, null);
                        if (acct is not null && acct.GetID() == 0)
                        {
                            acct.SaveEx();
                        }

                        if (acct is null || acct.GetID() == 0)
                        {
                            imp.I_ErrorMsg = "ERROR creating Account";
                            imp.I_IsImported = "N";
                            imp.SaveEx();
                            continue;
                        }
                        else
                        {
                            line.C_ValidCombination_ID = acct.GetID();
                            imp.C_ValidCombination_ID = acct.GetID();
                        }
                    }
                    else
                    {
                        line.C_ValidCombination_ID = imp.C_ValidCombination_ID;
                    }

                    //
                    line.Line = imp.Line;
                    line.AmtSourceCr = imp.AmtSourceCr;
                    line.AmtSourceDr = imp.AmtSourceDr;
                    SetAmtAcct(line, imp.AmtAcctDr, imp.AmtAcctCr);    //	only if not 0
                    line.DateAcct = imp.DateAcct;
                    //
                    line.C_UOM_ID = imp.C_UOM_ID;
                    line.Qty = imp.Qty;
                    if (line.Save())
                    {
                        imp.GL_JournalBatch_ID = batch!.GL_JournalBatch_ID;
                        imp.GL_Journal_ID = journal!.GL_Journal_ID;
                        imp.GL_JournalLine_ID = line.GL_JournalLine_ID;
                        imp.I_IsImported = "Y";
                        imp.Processed = "Y";
                        if (imp.Save())
                        {
                            noInsertLine++;
                        }
                    }

                    // ModelValidationEngine.get().fireImportValidate(this, imp, line, ImportValidator.TIMING_AFTER_IMPORT);
                    //	omitted: the validation engine is not ported.
                }    //	while records
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "", e);
            }
            // Java's clean-up pstmt.close() block is covered by the using declarations.

            //	Set Error to indicator to not imported
            sql = new StringBuilder("UPDATE I_GLJournal "
                                    + "SET I_IsImported='N', Updated=SysDate "
                                    + "WHERE I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: trxName);
            AddLog(0, null, no, "@Errors@");
            //
            AddLog(0, null, noInsert, "@GL_JournalBatch_ID@: @Inserted@");
            AddLog(0, null, noInsertJournal, "@GL_Journal_ID@: @Inserted@");
            AddLog(0, null, noInsertLine, "@GL_JournalLine_ID@: @Inserted@");
        });

        return "";
    }	//	doIt

    /// <summary>
    /// Creates a new journal batch with the defaults of <c>MJournalBatch(ctx, 0, trxName)</c>.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The new batch, unsaved.</returns>
    private X_GL_JournalBatch NewJournalBatch(string? trxName)
    {
        var batch = new X_GL_JournalBatch(GetCtx(), 0, trxName);
        batch.PostingType = "A";            //	POSTINGTYPE_Actual
        batch.DocAction = "CO";             //	DOCACTION_Complete
        batch.DocStatus = "DR";             //	DOCSTATUS_Drafted
        batch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_TotalCr, 0m);
        batch.Set_ValueOfColumn(X_GL_JournalBatch.COLUMNNAME_TotalDr, 0m);
        batch.Processed = "N";
        batch.Processing = "N";
        batch.IsApproved = "N";
        return batch;
    }

    /// <summary>
    /// Creates a new journal with the defaults of <c>MJournal(ctx, 0, trxName)</c>.
    /// </summary>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The new journal, unsaved.</returns>
    private X_GL_Journal NewJournal(string? trxName)
    {
        var journal = new X_GL_Journal(GetCtx(), 0, trxName);
        journal.CurrencyRate = 1m;          //	Env.ONE
        journal.DateAcct = DateTime.Now;
        journal.DateDoc = DateTime.Now;
        journal.DocAction = "CO";           //	DOCACTION_Complete
        journal.DocStatus = "DR";           //	DOCSTATUS_Drafted
        journal.PostingType = "A";          //	POSTINGTYPE_Actual
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_TotalCr, 0m);
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_TotalDr, 0m);
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_IsApproved, "N");
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_IsPrinted, "N");
        journal.Set_ValueOfColumn(X_GL_Journal.COLUMNNAME_Posted, "N");
        journal.Processed = "N";
        return journal;
    }

    /// <summary>
    /// Creates a new journal line for a journal, with the defaults of <c>MJournalLine(MJournal)</c>.
    /// </summary>
    /// <param name="parent">Journal.</param>
    /// <returns>The new line, unsaved.</returns>
    private X_GL_JournalLine NewJournalLine(X_GL_Journal parent)
    {
        var line = new X_GL_JournalLine(parent.GetCtx(), 0, parent.Get_TrxName());
        //	Defaults of MJournalLine(ctx, 0, trxName)
        line.Line = 0;
        line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, 0m);
        line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, 0m);
        line.AmtSourceCr = 0m;
        line.AmtSourceDr = 0m;
        line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_CurrencyRate, 1m);
        line.DateAcct = DateTime.Now;
        line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_IsGenerated, "Y");
        //	Parent constructor MJournalLine(MJournal)
        line.SetClientOrg(parent);
        line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_GL_Journal_ID, parent.GL_Journal_ID);
        line.C_Currency_ID = parent.C_Currency_ID;
        line.C_ConversionType_ID = parent.C_ConversionType_ID;
        line.DateAcct = parent.DateAcct;
        return line;
    }

    /// <summary>
    /// <c>MJournal.setCurrency</c>: sets currency, conversion type and a zero rate.
    /// </summary>
    /// <param name="journal">Journal.</param>
    /// <param name="c_Currency_ID">Currency.</param>
    /// <param name="c_ConversionType_ID">Conversion type.</param>
    /// <param name="currencyRate">Rate.</param>
    private static void SetJournalCurrency(X_GL_Journal journal, int c_Currency_ID, int c_ConversionType_ID,
        decimal? currencyRate)
    {
        if (c_Currency_ID != 0)
        {
            journal.C_Currency_ID = c_Currency_ID;
        }

        if (c_ConversionType_ID != 0)
        {
            journal.C_ConversionType_ID = c_ConversionType_ID;
        }

        if (currencyRate is not null && currencyRate.Value == 0m)
        {
            journal.CurrencyRate = currencyRate;
        }
    }

    /// <summary>
    /// <c>MJournal.setDateAcct</c>: sets the accounting date and, when no period was set earlier, the period.
    /// </summary>
    /// <param name="journal">Journal.</param>
    /// <param name="dateAcct">Accounting date.</param>
    private void SetJournalDateAcct(X_GL_Journal journal, DateTime? dateAcct)
    {
        journal.DateAcct = dateAcct;
        if (dateAcct is null)
        {
            return;
        }

        if (journal.C_Period_ID != 0)
        {
            return;
        }

        var c_Period_ID = MPeriod.GetC_Period_ID(GetCtx(), dateAcct, journal.AD_Org_ID);
        if (c_Period_ID == 0)
        {
            log.Warning("setDateAcct - Period not found");
        }
        else
        {
            journal.C_Period_ID = c_Period_ID;
        }
    }

    /// <summary>
    /// <c>MJournalLine.setCurrency</c>: sets currency, conversion type and a zero rate.
    /// </summary>
    /// <param name="line">Journal line.</param>
    /// <param name="currencyId">Currency.</param>
    /// <param name="conversionTypeId">Conversion type.</param>
    /// <param name="currencyRate">Rate.</param>
    private void SetLineCurrency(X_GL_JournalLine line, int currencyId, int conversionTypeId,
        decimal? currencyRate)
    {
        // MJournalLine.setC_Currency_ID returns without writing a zero id.
        if (currencyId != 0)
        {
            line.C_Currency_ID = currencyId;
        }

        if (conversionTypeId != 0)
        {
            line.C_ConversionType_ID = conversionTypeId;
        }

        if (currencyRate is not null && currencyRate.Value == 0m)
        {
            SetLineCurrencyRate(line, currencyRate);
        }
    }

    /// <summary>
    /// <c>MJournalLine.setCurrencyRate</c>: a null or negative rate is replaced by one.
    /// </summary>
    /// <param name="line">Journal line.</param>
    /// <param name="currencyRate">Rate.</param>
    private void SetLineCurrencyRate(X_GL_JournalLine line, decimal? currencyRate)
    {
        if (currencyRate is null)
        {
            log.Warning("was NULL - set to 1");
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_CurrencyRate, 1m);
        }
        else if (currencyRate.Value < 0m)
        {
            log.Warning("negative - " + currencyRate + " - set to 1");
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_CurrencyRate, 1m);
        }
        else
        {
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_CurrencyRate, currencyRate.Value);
        }
    }

    /// <summary>
    /// <c>MJournalLine.setAmtAcct</c>: sets the accounted amounts only when they are not zero and derives the
    /// currency rate from them, preserving Java's <c>double</c> arithmetic and its infinity/NaN guards.
    /// </summary>
    /// <param name="line">Journal line.</param>
    /// <param name="amountAccountDebit">Accounted debit.</param>
    /// <param name="amountAccountCredit">Accounted credit.</param>
    private void SetAmtAcct(X_GL_JournalLine line, decimal? amountAccountDebit, decimal? amountAccountCredit)
    {
        //	setConversion
        var rateDebit = 0d;
        if (amountAccountDebit is not null && amountAccountDebit.Value != 0m)
        {
            rateDebit = (double)amountAccountDebit.Value / (double)(line.AmtSourceDr ?? 0m);
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctDr, amountAccountDebit.Value);
        }

        var rateCredit = 0d;
        if (amountAccountCredit is not null && amountAccountCredit.Value != 0m)
        {
            rateCredit = (double)amountAccountCredit.Value / (double)(line.AmtSourceCr ?? 0m);
            line.Set_ValueOfColumn(X_GL_JournalLine.COLUMNNAME_AmtAcctCr, amountAccountCredit.Value);
        }

        if (rateDebit != 0 && rateCredit != 0 && rateDebit != rateCredit)
        {
            log.Warning("Rates Different DR=" + rateDebit + "(used) <> CR=" + rateCredit + "(ignored)");
            rateCredit = 0;
        }

        if (rateDebit < 0 || double.IsInfinity(rateDebit) || double.IsNaN(rateDebit))
        {
            log.Warning("DR Rate ignored - " + rateDebit);
            return;
        }

        if (rateCredit < 0 || double.IsInfinity(rateCredit) || double.IsNaN(rateCredit))
        {
            log.Warning("CR Rate ignored - " + rateCredit);
            return;
        }

        if (rateDebit != 0)
        {
            SetLineCurrencyRate(line, (decimal)rateDebit);
        }

        if (rateCredit != 0)
        {
            SetLineCurrencyRate(line, (decimal)rateCredit);
        }
    }	//	setAmtAcct

    /// <summary>The where clause of the import.</summary>
    public string? GetWhereClause()
    {
        return " AND AD_Client_ID=" + m_AD_Client_ID;
    }

    /// <summary>The table being imported into.</summary>
    public string? GetImportTableName()
    {
        return X_I_GLJournal.Table_Name;
    }
}	//	ImportGLJournal
