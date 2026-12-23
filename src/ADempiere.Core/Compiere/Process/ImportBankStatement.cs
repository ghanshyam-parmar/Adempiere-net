using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Bank Statement from I_BankStatement.
/// Port of <c>org.compiere.process.ImportBankStatement</c> (442 Java lines).
/// </summary>
/// <remarks>
/// <para>The Java class extends the generated <c>ImportBankStatementAbstract</c>. That abstract class is not on disk as
/// a separate type in the port: its parameter fields, getters and <c>prepare()</c> are folded into this class, and
/// <see cref="Prepare"/> reads the same four parameters with the ported <c>GetParameterAs*</c> accessors of
/// <see cref="SvrProcess"/> (same parameter names, same order).</para>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Env.ZERO</c> → <c>0m</c>.</item>
/// <item><c>AtomicInteger</c> fields become plain <see cref="int"/> fields: Java needs the atomics only because the
/// counters are updated from a lambda, which is written here as a plain <c>foreach</c> over the same query result.</item>
/// <item><c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> /
/// <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/> with positional parameter arrays,
/// because the port binds parameters when the statement is created.</item>
/// <item><c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; JDBC's 1-based indexes are 0-based here and
/// JDBC's <c>getInt</c>/<c>getString</c> NULL behaviour is supplied by the <see cref="JdbcRead"/> helpers.
/// Java keeps the <c>ResultSet</c> of the duplicate detection open while it executes the update for each row; ADO.NET
/// allows a single active reader per connection, so the rows are materialized first and updated in the same order.</item>
/// <item><c>Query.&lt;X_I_BankStatement&gt;list().forEach(...)</c> → <see cref="Query.List{T}"/> and a
/// <c>foreach</c> (same order by clause, same filter).</item>
/// <item><c>SQLException</c> has no checked counterpart; the blocks catch <see cref="Exception"/>, and
/// <c>java.util.logging.Level.SEVERE</c> → <see cref="LogLevel.Severe"/>.</item>
/// <item>Java renders a <see langword="null"/> string as <c>"null"</c> in concatenations, C# renders it as an empty
/// string; that only affects the text of the duplicate-detection error message.</item>
/// </list>
/// <para>Absent classes (never invented here; the generated rows plus <see cref="Query"/> replace them):</para>
/// <list type="bullet">
/// <item><c>MBankAccount</c>: the same <c>C_BankAccount</c> row is loaded as the generated
/// <see cref="X_C_BankAccount"/>; <c>getAccountNo()</c>/<c>getC_Currency_ID()</c> are the generated properties. Java's
/// <c>MBankAccount.get</c> returns <see langword="null"/> when the id does not resolve; the port's generated row then
/// has id 0 (the bank-account not-found check of the absent <c>MBankStatementLine</c> is reproduced at that call site
/// with the same message).</item>
/// <item><c>MBankStatementLine</c>: Java constructs it from the statement and the import row
/// (<c>new MBankStatementLine(statement, toImport, lineNo)</c>), which copies the import columns and sets the
/// statement line/valuta/accounting dates from the statement date. The generated
/// <see cref="X_C_BankStatementLine"/> is written with exactly those columns by
/// <see cref="CreateBankStatementLine"/>, including Java's <c>setStatementLineDate</c> side effect (statement
/// line date, valuta date and accounting date all set to the statement date) and the parent check that throws
/// <c>@C_BankAccount_ID@ @NotFound@</c>. The model's own before-save logic is not part of this constructor and is not
/// reproduced.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization) and the <c>AtomicInteger</c> API
/// (<c>updateAndGet</c> becomes an increment, documented above).</para>
/// </remarks>
public class ImportBankStatement : SvrProcess
{
    /// <summary>Parameter Name for Client (Java <c>ImportBankStatementAbstract.AD_CLIENT_ID</c>).</summary>
    private const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Organization (Java <c>ImportBankStatementAbstract.AD_ORG_ID</c>).</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Bank Account (Java <c>ImportBankStatementAbstract.C_BANKACCOUNT_ID</c>).</summary>
    private const string C_BANKACCOUNT_ID = "C_BankAccount_ID";

    /// <summary>Parameter Name for Delete old imported records (Java <c>ImportBankStatementAbstract.DELETEOLDIMPORTED</c>).</summary>
    private const string DELETEOLDIMPORTED = "DeleteOldImported";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int bankAccountId;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool isDeleteOldImported;

    /// <summary>Bank Statement to Generate.</summary>
    private MBankStatement? statement;

    /// <summary>Line number counter.</summary>
    private int lineNo = 10;

    /// <summary>Number of inserted statements.</summary>
    private int noInsert;

    /// <summary>Number of inserted statement lines.</summary>
    private int noInsertLine;

    /// <summary>Parameter Value for Client.</summary>
    private int GetClientId() => clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int GetOrgId() => orgId;

    /// <summary>Parameter Value for Bank Account.</summary>
    private int GetBankAccountId() => bankAccountId;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool IsDeleteOldImported() => isDeleteOldImported;

    /// <inheritdoc />
    protected override void Prepare()
    {
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        bankAccountId = GetParameterAsInt(C_BANKACCOUNT_ID);
        isDeleteOldImported = GetParameterAsBoolean(DELETEOLDIMPORTED);
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_Org_ID=" + GetOrgId() + ", C_BankAccount_ID" + GetBankAccountId());
        System.Text.StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + GetClientId();

        //	****	Prepare	****

        //	Delete Old Imported
        if (IsDeleteOldImported())
        {
            sql = new System.Text.StringBuilder("DELETE I_BankStatement " + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(GetClientId()).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID,").Append(GetOrgId()).Append("),");
        sql.Append(" IsActive = COALESCE (IsActive, 'Y'),"
                   + " Created = COALESCE (Created, SysDate),"
                   + " CreatedBy = COALESCE (CreatedBy, 0),"
                   + " Updated = COALESCE (Updated, SysDate),"
                   + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                   + " I_ErrorMsg = ' ',"
                   + " I_IsImported = 'N' "
                   + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL OR AD_Client_ID IS NULL OR AD_Org_ID IS NULL OR AD_Client_ID=0 OR AD_Org_ID=0");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Reset=" + no);

        sql = new System.Text.StringBuilder("UPDATE I_BankStatement o "
                                           + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                           + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0"
                                           + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                           + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Org=" + no);
        }

        //	Set Bank Account
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement i "
                                            + "SET C_BankAccount_ID="
                                            + "( "
                                            + " SELECT C_BankAccount_ID "
                                            + " FROM C_BankAccount a, C_Bank b "
                                            + " WHERE b.IsOwnBank='Y' "
                                            + " AND a.AD_Client_ID=i.AD_Client_ID "
                                            + " AND a.C_Bank_ID=b.C_Bank_ID "
                                            + " AND a.AccountNo=i.BankAccountNo "
                                            + " AND b.RoutingNo=i.RoutingNo "
                                            + " OR b.SwiftCode=i.RoutingNo "
                                            + ") "
                                            + "WHERE i.C_BankAccount_ID IS NULL "
                                            + "AND i.I_IsImported<>'Y' "
                                            + "OR i.I_IsImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account (With Routing No)=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement i "
                                            + "SET C_BankAccount_ID="
                                            + "( "
                                            + " SELECT C_BankAccount_ID "
                                            + " FROM C_BankAccount a, C_Bank b "
                                            + " WHERE b.IsOwnBank='Y' "
                                            + " AND a.C_Bank_ID=b.C_Bank_ID "
                                            + " AND a.AccountNo=i.BankAccountNo "
                                            + " AND a.AD_Client_ID=i.AD_Client_ID "
                                            + ") "
                                            + "WHERE i.C_BankAccount_ID IS NULL "
                                            + "AND i.I_isImported<>'Y' "
                                            + "OR i.I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account (Without Routing No)=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement i ")
            .Append("SET C_BankAccount_ID=(SELECT C_BankAccount_ID FROM C_BankAccount a WHERE a.C_BankAccount_ID=")
            .Append(GetBankAccountId());
        sql.Append(" and a.AD_Client_ID=i.AD_Client_ID) "
                   + "WHERE i.C_BankAccount_ID IS NULL "
                   + "AND i.BankAccountNo IS NULL "
                   + "AND i.I_isImported<>'Y' "
                   + "OR i.I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_isImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Bank Account, ' "
                                            + "WHERE C_BankAccount_ID IS NULL "
                                            + "AND I_isImported<>'Y' "
                                            + "OR I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Bank Account=" + no);
        }

        //	Set Currency
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement i "
                                            + "SET C_Currency_ID=(SELECT C_Currency_ID FROM C_Currency c"
                                            + " WHERE i.ISO_Code=c.ISO_Code AND c.AD_Client_ID IN (0,i.AD_Client_ID)) "
                                            + "WHERE C_Currency_ID IS NULL"
                                            + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Set Currency=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement i "
                                            + "SET C_Currency_ID=(SELECT C_Currency_ID FROM C_BankAccount WHERE C_BankAccount_ID=i.C_BankAccount_ID) "
                                            + "WHERE i.C_Currency_ID IS NULL "
                                            + "AND i.ISO_Code IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Set Currency=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Currency,' "
                                            + "WHERE C_Currency_ID IS NULL "
                                            + "AND I_IsImported<>'E' "
                                            + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Currency=" + no);
        }

        //	Set Amount
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET ChargeAmt=0 "
                                            + "WHERE ChargeAmt IS NULL "
                                            + "AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Charge Amount=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET InterestAmt=0 "
                                            + "WHERE InterestAmt IS NULL "
                                            + "AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Interest Amount=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET TrxAmt=StmtAmt - InterestAmt - ChargeAmt "
                                            + "WHERE TrxAmt IS NULL "
                                            + "AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Transaction Amount=" + no);
        }

        //
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_isImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Invalid Amount, ' "
                                            + "WHERE TrxAmt + ChargeAmt + InterestAmt <> StmtAmt "
                                            + "AND I_isImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Invaid Amount=" + no);
        }

        //	Set Valuta Date
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET ValutaDate=StatementLineDate "
                                            + "WHERE ValutaDate IS NULL "
                                            + "AND I_isImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Valuta Date=" + no);
        }

        //	Check Payment<->Invoice combination
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Invalid Payment<->Invoice, ' "
                                            + "WHERE I_BankStatement_ID IN "
                                            + "(SELECT I_BankStatement_ID "
                                            + "FROM I_BankStatement i"
                                            + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                            + "WHERE i.C_Invoice_ID IS NOT NULL "
                                            + " AND p.C_Invoice_ID IS NOT NULL "
                                            + " AND p.C_Invoice_ID<>i.C_Invoice_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Payment<->Invoice Mismatch=" + no);
        }

        //	Check Payment<->BPartner combination
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Invalid Payment<->BPartner, ' "
                                            + "WHERE I_BankStatement_ID IN "
                                            + "(SELECT I_BankStatement_ID "
                                            + "FROM I_BankStatement i"
                                            + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                            + "WHERE i.C_BPartner_ID IS NOT NULL "
                                            + " AND p.C_BPartner_ID IS NOT NULL "
                                            + " AND p.C_BPartner_ID<>i.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Payment<->BPartner Mismatch=" + no);
        }

        //	Check Invoice<->BPartner combination
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Invalid Invoice<->BPartner, ' "
                                            + "WHERE I_BankStatement_ID IN "
                                            + "(SELECT I_BankStatement_ID "
                                            + "FROM I_BankStatement i"
                                            + " INNER JOIN C_Invoice v ON (i.C_Invoice_ID=v.C_Invoice_ID) "
                                            + "WHERE i.C_BPartner_ID IS NOT NULL "
                                            + " AND v.C_BPartner_ID IS NOT NULL "
                                            + " AND v.C_BPartner_ID<>i.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Invoice<->BPartner Mismatch=" + no);
        }

        //	Check Invoice.BPartner<->Payment.BPartner combination
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Invalid Invoice.BPartner<->Payment.BPartner, ' "
                                            + "WHERE I_BankStatement_ID IN "
                                            + "(SELECT I_BankStatement_ID "
                                            + "FROM I_BankStatement i"
                                            + " INNER JOIN C_Invoice v ON (i.C_Invoice_ID=v.C_Invoice_ID)"
                                            + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                            + "WHERE p.C_Invoice_ID<>v.C_Invoice_ID"
                                            + " AND v.C_BPartner_ID<>p.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Invoice.BPartner<->Payment.BPartner Mismatch=" + no);
        }

        //	Detect Duplicates
        sql = new System.Text.StringBuilder("SELECT i.I_BankStatement_ID, l.C_BankStatementLine_ID, i.EftTrxID "
                                            + "FROM I_BankStatement i, C_BankStatement s, C_BankStatementLine l "
                                            + "WHERE i.I_isImported='N' "
                                            + "AND s.C_BankStatement_ID=l.C_BankStatement_ID "
                                            + "AND i.EftTrxID IS NOT NULL AND "
                                            //	Concatenate EFT Info
                                            + "(l.EftTrxID||l.EftAmt||l.EftStatementLineDate||l.EftValutaDate||l.EftTrxType||l.EftCurrency||l.EftReference||s.EftStatementReference "
                                            + "||l.EftCheckNo||l.EftMemo||l.EftPayee||l.EftPayeeAccount) "
                                            + "= "
                                            + "(i.EftTrxID||i.EftAmt||i.EftStatementLineDate||i.EftValutaDate||i.EftTrxType||i.EftCurrency||i.EftReference||i.EftStatementReference "
                                            + "||i.EftCheckNo||i.EftMemo||i.EftPayee||i.EftPayeeAccount) ");

        var updateSql = "UPDATE I_Bankstatement "
                        + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'Err=Duplicate['||?||']' "
                        + "WHERE I_BankStatement_ID=?" + clientCheck;

        no = 0;
        try
        {
            var duplicates = new List<(int I_BankStatement_ID, int C_BankStatementLine_ID, string? EftTrxID)>();
            using (var statementDuplicates = DB.PrepareStatement(sql.ToString(), parameters: null, trxName: Get_TrxName()))
            using (var rs = statementDuplicates.ExecuteReader())
            {
                while (rs.Read())
                {
                    duplicates.Add((JdbcRead.GetInt(rs, 0), JdbcRead.GetInt(rs, 1), JdbcRead.GetString(rs, 2)));
                }
            }

            foreach (var duplicate in duplicates)
            {
                var info = "Line_ID=" + duplicate.C_BankStatementLine_ID		//	l.C_BankStatementLine_ID
                           + ",EDTTrxID=" + duplicate.EftTrxID;			//	i.EftTrxID
                DB.ExecuteUpdate(updateSql,
                    new object?[] { info, duplicate.I_BankStatement_ID }, Get_TrxName());
                no++;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "DetectDuplicates " + e.Message);
        }

        if (no != 0)
        {
            log.Info("Duplicates=" + no);
        }

        CommitEx();

        //	Import lines
        var toImportList = new Query(GetCtx(), I_I_BankStatement.Table_Name, "I_IsImported='N'" + clientCheck,
                Get_TrxName())
            .SetOrderBy("C_BankAccount_ID, Name, EftStatementDate, EftStatementReference")
            .List<X_I_BankStatement>();
        foreach (var toImport in toImportList)
        {
            AddToStatement(toImport);
        }

        //	Set Error to indicator to not imported
        sql = new System.Text.StringBuilder("UPDATE I_BankStatement "
                                            + "SET I_IsImported='N', Updated=SysDate "
                                            + "WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        //
        AddLog(0, null, noInsert, "@C_BankStatement_ID@: @Inserted@");
        AddLog(0, null, noInsertLine, "@C_BankStatementLine_ID@: @Inserted@");
        return "";
    }   //	doIt

    /// <summary>
    /// Need a new bank Statement.
    /// </summary>
    /// <param name="toImport">Import row.</param>
    /// <returns><see langword="true"/> when a new statement must be created.</returns>
    private bool IsToCreate(X_I_BankStatement toImport)
    {
        var isToCreate = false;
        if (statement is null)
        {
            //	First to create
            isToCreate = true;
        }
        else if (statement.C_BankAccount_ID != toImport.C_BankAccount_ID)
        {
            //	Create a new Bank Statement for every account
            isToCreate = true;
        }
        else if (!global::Compiere.Util.Util.IsEmpty(statement.Name)
                 && !global::Compiere.Util.Util.IsEmpty(toImport.Name)
                 && !string.Equals(statement.Name, toImport.Name, StringComparison.Ordinal))
        {
            //	Create a new Bank Statement for every statement name
            isToCreate = true;
        }
        else if (!global::Compiere.Util.Util.IsEmpty(statement.EftStatementReference)
                 && !global::Compiere.Util.Util.IsEmpty(toImport.EftStatementReference)
                 && !string.Equals(statement.EftStatementReference, toImport.EftStatementReference,
                     StringComparison.Ordinal))
        {
            //	Create a new Bank Statement for every statement reference
            isToCreate = true;
        }
        else if (statement.StatementDate is not null
                 && toImport.StatementDate is not null
                 && statement.StatementDate != toImport.StatementDate)
        {
            //	Create a new Bank Statement for every statement date
            isToCreate = true;
        }

        //
        return isToCreate;
    }

    /// <summary>
    /// Add Import line to Statement.
    /// </summary>
    /// <param name="toImport">Import row.</param>
    private void AddToStatement(X_I_BankStatement toImport)
    {
        //	Get the bank account for the first statement
        //	New Statement
        if (IsToCreate(toImport))
        {
            try
            {
                CreateStatement(toImport);
                noInsert++;
            }
            catch (Exception)
            {
                statement = null;
            }

            lineNo += 10;
        }

        //	New StatementLine
        if (statement is not null)
        {
            var bankStatement = statement;
            try
            {
                var line = CreateBankStatementLine(bankStatement, toImport, lineNo);
                line.SaveEx();
                toImport.C_BankStatement_ID = bankStatement.C_BankStatement_ID;
                toImport.C_BankStatementLine_ID = line.C_BankStatementLine_ID;
                toImport.I_IsImported = "Y";
                toImport.Processed = "Y";
                toImport.SaveEx();
                noInsertLine++;
                lineNo += 10;
            }
            catch (Exception)
            {
                // Java ignores the failure; the import row is left for the error report.
            }
        }
    }

    /// <summary>
    /// Create Statement.
    /// </summary>
    /// <param name="toImport">Import row.</param>
    private void CreateStatement(X_I_BankStatement toImport)
    {
        //	Java: MBankAccount account = MBankAccount.get(getCtx(), toImport.getC_BankAccount_ID());
        //	MBankAccount is not ported; the same C_BankAccount row is the generated X_C_BankAccount.
        var account = new X_C_BankAccount(GetCtx(), toImport.C_BankAccount_ID, Get_TrxName());
        var newStatement = new MBankStatement(account);
        statement = newStatement;
        newStatement.EndingBalance = 0m; //	Env.ZERO

        //	Copy statement data
        if (toImport.Name is not null)
        {
            newStatement.Name = toImport.Name;
        }

        if (toImport.StatementDate is not null)
        {
            newStatement.StatementDate = toImport.StatementDate;
        }

        newStatement.Description = toImport.Description;
        newStatement.EftStatementReference = toImport.EftStatementReference;
        newStatement.EftStatementDate = toImport.EftStatementDate;
        newStatement.SaveEx(Get_TrxName());
        log.Info("New Statement, Account=" + account.AccountNo);
    }

    /// <summary>
    /// Creates the statement line of an import row.
    /// </summary>
    /// <param name="bankStatement">Statement the line belongs to.</param>
    /// <param name="toImport">Import row.</param>
    /// <param name="lineNo">Line number.</param>
    /// <returns>The unsaved statement line.</returns>
    /// <remarks>
    /// Java <c>new MBankStatementLine(statement, imp, lineNo)</c>; <c>MBankStatementLine</c> is not ported, so the
    /// generated <see cref="X_C_BankStatementLine"/> is filled with exactly the columns that constructor assigns.
    /// Java's <c>setStatementLineDate</c> sets the statement line date and then the valuta and accounting dates from it.
    /// </remarks>
    private X_C_BankStatementLine CreateBankStatementLine(MBankStatement bankStatement, X_I_BankStatement toImport,
        int lineNo)
    {
        //	Parent constructor: setClientOrg(statement); setC_BankStatement_ID(...); setStatementLineDate(...)
        var line = new X_C_BankStatementLine(GetCtx(), 0, Get_TrxName());
        line.SetClientOrg(bankStatement);
        line.Set_ValueOfColumn(X_C_BankStatementLine.COLUMNNAME_C_BankStatement_ID,
            bankStatement.C_BankStatement_ID);
        line.StatementLineDate = bankStatement.StatementDate;
        //	setStatementLineDate(StatementLineDate) also sets the valuta date and the accounting date
        line.ValutaDate = bankStatement.StatementDate;
        line.DateAcct = bankStatement.StatementDate;

        //	Parent values
        var account = new X_C_BankAccount(GetCtx(), bankStatement.C_BankAccount_ID, Get_TrxName());
        if (account.GetID() == 0)
        {
            throw new AdempiereException("@C_BankAccount_ID@ @NotFound@");
        }

        //	set import values
        line.ReferenceNo = toImport.ReferenceNo;
        line.Description = toImport.LineDescription;
        line.StatementLineDate = toImport.StatementLineDate;
        line.DateAcct = toImport.StatementLineDate;
        if (toImport.ValutaDate is not null)
        {
            line.ValutaDate = toImport.ValutaDate;
        }

        line.IsReversal = toImport.IsReversal == "Y" ? "Y" : "N"; //	setIsReversal(imp.isReversal())
        if (toImport.C_Currency_ID != 0)
        {
            line.C_Currency_ID = toImport.C_Currency_ID;
        }
        else
        {
            line.C_Currency_ID = account.C_Currency_ID;
        }

        line.TrxAmt = toImport.TrxAmt;
        line.StmtAmt = toImport.StmtAmt;
        if (toImport.C_Charge_ID != 0)
        {
            line.C_Charge_ID = toImport.C_Charge_ID;
        }

        line.InterestAmt = toImport.InterestAmt;
        line.ChargeAmt = toImport.ChargeAmt;
        line.Memo = toImport.Memo;
        if (toImport.C_Payment_ID != 0)
        {
            line.C_Payment_ID = toImport.C_Payment_ID;
        }

        //	Copy statement line reference data
        line.EftTrxID = toImport.EftTrxID;
        line.EftTrxType = toImport.EftTrxType;
        line.EftCheckNo = toImport.EftCheckNo;
        line.EftReference = toImport.EftReference;
        line.EftMemo = toImport.EftMemo;
        line.EftPayee = toImport.EftPayee;
        line.EftPayeeAccount = toImport.EftPayeeAccount;
        line.EftStatementLineDate = toImport.EftStatementLineDate;
        line.EftValutaDate = toImport.EftValutaDate;
        line.EftCurrency = toImport.EftCurrency;
        line.EftAmt = toImport.EftAmt;
        line.Line = lineNo;
        return line;
    }
}   //	ImportBankStatement
