using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process for loading Bank Statements into I_BankStatement.
/// Port of <c>org.compiere.process.LoadBankStatement</c> (74 Java lines), with the parameter handling of its generated
/// parent <c>org.compiere.process.LoadBankStatementAbstract</c> (82 Java lines) folded into this class.
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>LoadBankStatementAbstract</c>. That parent is not on disk as a separate
/// port, so it is folded here: the <c>C_BankStatementLoader_ID</c> and <c>FileName</c> parameter constants, the
/// <c>bankStatementLoaderId</c>/<c>fileName</c> fields, the parent's <c>prepare()</c> body and its
/// <c>getBankStatementLoaderId()</c>/<c>getFileName()</c> getters are kept. The parent's unused
/// <c>setBankStatementLoaderId(int)</c>/<c>setFileName(string)</c> setters and its
/// <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c> identity accessors are omitted (no unused
/// members).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getCtx()</c>/<c>getRecord_ID()</c>/<c>getAD_Client_ID()</c>/<c>get_TrxName()</c> →
/// <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/> /
/// <see cref="SvrProcess.GetAD_Client_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info(...)</c> →
/// <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MBankStatementLoader(ctx, loaderId, fileName, trxName)</c> → the ported four-argument
/// <see cref="MBankStatementLoader"/> constructor; <c>controller.get_ID()</c> → <see cref="PO.GetID"/>;
/// <c>get_C_BankAccount_ID()</c> → <see cref="X_C_BankStatementLoader.C_BankAccount_ID"/>;
/// <c>loadLines()</c>/<c>getErrorMessage()</c>/<c>getErrorDescription()</c>/<c>getLoadCount()</c> →
/// <see cref="MBankStatementLoader.LoadLines"/> / <see cref="MBankStatementLoader.GetErrorMessage"/> /
/// <see cref="MBankStatementLoader.GetErrorDescription"/> / <see cref="MBankStatementLoader.GetLoadCount"/>.</item>
/// <item><c>MBankAccount.get(ctx, id)</c> → <see cref="MBankAccount.Get(IDictionary{string,object?},int)"/>;
/// <c>bankAccount.getAccountNo()</c> → the generated <see cref="X_C_BankAccount.AccountNo"/> property.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>
/// with <c>parameters: null</c> and the process transaction name (same substitution as the sibling
/// <c>AcctSchemaDefaultCopy</c> port).</item>
/// <item><c>addLog(0, null, new BigDecimal(controller.getLoadCount()), "@Loaded@")</c> →
/// <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>; <see cref="decimal"/> is the ported
/// <c>BigDecimal</c> and the <c>int</c> converts implicitly.</item>
/// <item>Java's <c>throws java.lang.Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// </remarks>
public class LoadBankStatement : SvrProcess
{
    /// <summary>Parameter name for Bank Statement Loader.</summary>
    public const string C_BANKSTATEMENTLOADER_ID = "C_BankStatementLoader_ID";

    /// <summary>Parameter name for File Name.</summary>
    public const string FILENAME = "FileName";

    /// <summary>Parameter value for Bank Statement Loader.</summary>
    private int bankStatementLoaderId;

    /// <summary>Parameter value for File Name.</summary>
    private string? fileName;

    /// <summary>Current context.</summary>
    private MBankStatementLoader controller = null!;

    /// <inheritdoc />
    protected override void Prepare()
    {
        bankStatementLoaderId = GetParameterAsInt(C_BANKSTATEMENTLOADER_ID);
        fileName = GetParameterAsString(FILENAME);
    }

    /// <summary>Getter for the Bank Statement Loader parameter value.</summary>
    /// <returns>The bank statement loader id.</returns>
    protected int GetBankStatementLoaderId()
    {
        return bankStatementLoaderId;
    }

    /// <summary>Getter for the File Name parameter value.</summary>
    /// <returns>The file name.</returns>
    protected string? GetFileName()
    {
        return fileName;
    }

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("LoadBankStatement.doIt");
        var message = "@Error@";

        controller = new MBankStatementLoader(GetCtx(), GetBankStatementLoaderId(), GetFileName(), Get_TrxName());
        log.Info(controller.ToString());
        //	If exist delete old imported
        if (GetRecord_ID() != 0)
        {
            var bankAccount = MBankAccount.Get(GetCtx(), controller.C_BankAccount_ID);
            var sql = "DELETE FROM I_BankStatement "
                    + "WHERE AD_Client_ID = " + GetAD_Client_ID()
                    + " AND (C_BankAccount_ID = " + controller.C_BankAccount_ID
                    + " OR BankAccountNo = '" + bankAccount.AccountNo + "')";
            var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
            log.Info("I_BankStatement Old Deleted #" + no);
        }
        if (controller is null || controller.GetID() == 0)
        {
            log.Log(LogLevel.Severe, "Invalid Loader");
        }
        // Start loading bank statement lines
        else if (!controller.LoadLines())
        {
            log.Log(LogLevel.Severe, controller.GetErrorMessage() + " - " + controller.GetErrorDescription());
        }
        else
        {
            log.Info("Imported=" + controller.GetLoadCount());
            AddLog(0, null, controller.GetLoadCount(), "@Loaded@");
            message = "@OK@";
        }
        return message;
    } //	doIt
} //	LoadBankStatement
