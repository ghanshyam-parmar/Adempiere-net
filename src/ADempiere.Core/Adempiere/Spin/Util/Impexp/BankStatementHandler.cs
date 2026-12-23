using Adempiere.Exceptions;
using Compiere.Impexp;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util.Impexp;

/// <summary>
/// Loads and parses bank-statement lines from a QIF file into the bank-statement loader controller.
/// Port of <c>org.spin.util.impexp.BankStatementHandler</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Controller type</b>: Java's <c>init(MBankStatementLoader controller)</c> uses the
/// <c>org.compiere.model.MBankStatementLoader</c> PO. Its port (<see cref="Compiere.Model.MBankStatementLoader"/>) is
/// staged in <c>Compiere\Model\Stage11</c> (excluded from the current build) and implements the narrower
/// <see cref="IBankStatementLoaderController"/> contract defined alongside the ported
/// <see cref="BankStatementLoaderInterface"/>. The interface method is therefore
/// <see cref="Init(IBankStatementLoaderController)"/>; because this handler needs
/// <c>getLocalFileName()</c>, <c>getFileName()</c>, <c>getCtx()</c>, <c>get_C_BankAccount_ID()</c>,
/// <c>saveLine()</c> and <c>getErrorMessage()</c>, which the narrow interface does not expose, the controller is
/// narrowed back to <see cref="Compiere.Model.MBankStatementLoader"/> exactly as the interface's own remarks prescribe
/// ("a ported file loader should type its own <c>init</c> with the generated model class and downcast"). A controller
/// of another type is rejected with Java's <c>@C_BankStatementLoader_ID@ @NotFound@</c> error. <b>Integration note</b>:
/// <c>Compiere/Model/Stage11/MBankStatementLoader.cs</c> must be merged together with this staging folder, or the
/// controller contract must be widened, before this class is compiled.</item>
/// <item><c>java.io.FileInputStream</c> → <see cref="FileStream"/>; <c>java.io.InputStreamReader</c> +
/// <c>java.io.BufferedReader</c> → <see cref="StreamReader"/> (<c>readLine()</c> → <see cref="TextReader.ReadLine"/>);
/// <c>reader.close()</c> → the <c>using</c> in <see cref="LoadLines"/> (the Java close is not reached when
/// <c>readFile</c> throws; a <c>using</c> also closes on the error path — the only behavioural difference).</item>
/// <item><c>java.math.BigDecimal</c> → <c>decimal?</c>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>/ 
/// <see cref="DateTime"/>?; <c>System.currentTimeMillis()</c> wrapped in a <c>Timestamp</c> → <see cref="DateTime.Now"/>
/// (the same "current instant" reading; no explicit timezone conversion).</item>
/// <item><c>Env.ZERO</c> (a <c>BigDecimal</c>; <c>Env.ZERO</c> is not part of the ported <c>Env</c>) → the literal
/// <c>0m</c>, as the ported OFX handler documents for the same member.</item>
/// <item><c>ArrayList</c> → <see cref="List{T}"/>; <c>String.length()</c>/<c>!= null</c> checks → <c>is not null</c>;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>; <c>CLogger.getCLogger(Class)</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>; <c>log.severe</c> → <see cref="CLogger.Severe"/>.</item>
/// <item><c>getC_Bank().getRoutingNo()</c> → <see cref="MBankAccount.GetBank"/>().<c>RoutingNo</c> (the generated
/// <see cref="Compiere.Core.Domains.Models.X_C_Bank"/> property); <c>getAccountNo()</c> → the generated
/// <c>AccountNo</c> property; <c>getCtx()</c>/<c>get_C_BankAccount_ID()</c>/<c>getFileName()</c> → the same
/// <see cref="Compiere.Model.MBankStatementLoader"/> members (<see cref="Compiere.Model.PO.GetCtx"/>,
/// <c>C_BankAccount_ID</c>, <c>FileName</c>).</item>
/// <item>The Java typo in the init error message (<c>@NotFoud@</c>) is preserved verbatim; the nested
/// <c>@ReadError@:</c> prefix of the read error is preserved too (<see cref="AdempiereException(string?)"/>).</item>
/// <item><c>lastError</c> is never assigned in Java either; the field and <see cref="GetLastErrorMessage"/> are kept
/// so the interface contract is complete.</item>
/// </list>
/// </remarks>
public class BankStatementHandler : BankStatementLoaderInterface
{
    /// <summary>Controller for import (Java's <c>MBankStatementLoader</c>).</summary>
    private MBankStatementLoader? controller = null;

    /// <summary>List of bank transactions.</summary>
    private readonly List<BankTransactionAbstract> transactionList = [];

    /// <summary>Current transaction.</summary>
    private BankTransactionAbstract? bankTransaction = null;

    /// <summary>Bank account.</summary>
    private MBankAccount? bankAccount = null;

    /// <summary>Last error.</summary>
    private string? lastError = null;

    /// <summary>Static logger.</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(BankStatementHandler));

    /// <inheritdoc />
    public bool Init(IBankStatementLoaderController controller)
    {
        if (controller is null)
        {
            throw new AdempiereException("@C_BankStatementLoader_ID@ @NotFoud@");
        }

        //	Java's parameter type is MBankStatementLoader; see the type remarks for this narrowing.
        var bankStatementLoader = controller as MBankStatementLoader
                                  ?? throw new AdempiereException("@C_BankStatementLoader_ID@ @NotFound@");
        this.controller = bankStatementLoader;
        bankAccount = MBankAccount.Get(bankStatementLoader.GetCtx(), bankStatementLoader.C_BankAccount_ID);
        return bankStatementLoader.GetLocalFileName() is not null;
    } //	init

    /// <inheritdoc />
    public bool IsValid() => controller!.GetLocalFileName() is not null;

    /// <inheritdoc />
    public bool LoadLines()
    {
        try
        {
            FileStream? stream = null;
            if (controller!.GetLocalFileName() is not null)
            {
                stream = new FileStream(controller.GetLocalFileName()!, FileMode.Open, FileAccess.Read);
            }
            //	Try to open the file specified as part of the loader configuration
            else if (controller.FileName is not null)
            {
                stream = new FileStream(controller.FileName, FileMode.Open, FileAccess.Read);
            }

            //	
            using var reader = new StreamReader(stream!);
            return ReadFile(reader);
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
            throw new AdempiereException(e.Message);
        }
    } //	attachInput

    /// <summary>
    /// Reads the file and loads the data into the list.
    /// </summary>
    /// <param name="reader">Reader (Java's <c>BufferedReader</c>).</param>
    /// <returns>Whether at least one line was read.</returns>
    private bool ReadFile(StreamReader reader)
    {
        try
        {
            bankTransaction = GetBankTransactionInstance();
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                //	Set value for transaction
                bankTransaction.ParseLine(line);
                //	Add to List
                if (bankTransaction.IsEndTransactionLine(line))
                {
                    if (bankTransaction.IsCompleteData())
                    {
                        transactionList.Add(bankTransaction);
                        //	Save
                        if (!controller!.SaveLine())
                        {
                            log.Severe("Bank Statement Loader Error: " + controller.GetErrorMessage());
                        }
                    }

                    bankTransaction = GetBankTransactionInstance();
                }
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException("@ReadError@: " + e.Message);
        }

        //	Default return
        return transactionList.Count > 0;
    }

    /// <summary>
    /// Gets a new instance of the bank transaction; it allows defining a distinct format for each locale.
    /// </summary>
    /// <returns>A new QIF transaction parser.</returns>
    protected virtual BankTransactionAbstract GetBankTransactionInstance()
        => new GenericQIFBankTransaction();

    /// <inheritdoc />
    public string? GetLastErrorMessage() => lastError;

    /// <inheritdoc />
    public string? GetLastErrorDescription() => null;

    /// <inheritdoc />
    public DateTime? GetDateLastRun() => DateTime.Now;

    /// <inheritdoc />
    public string? GetRoutingNo() => bankAccount!.GetBank().RoutingNo;

    /// <inheritdoc />
    public string? GetBankAccountNo() => bankAccount!.AccountNo;

    /// <inheritdoc />
    public string? GetStatementReference() => null;

    /// <inheritdoc />
    public DateTime? GetStatementDate() => DateTime.Now;

    /// <inheritdoc />
    public string? GetTrxID() => bankTransaction!.GetCheckNo();

    /// <inheritdoc />
    public string? GetReference() => bankTransaction!.GetCheckNo();

    /// <inheritdoc />
    public string? GetCheckNo() => bankTransaction!.GetCheckNo();

    /// <inheritdoc />
    public string? GetPayeeName() => bankTransaction!.GetPayeeName();

    /// <inheritdoc />
    public string? GetPayeeAccountNo() => bankTransaction!.GetPayeeAccountNo();

    /// <inheritdoc />
    public DateTime? GetStatementLineDate() => bankTransaction!.GetTrxDate();

    /// <inheritdoc />
    public DateTime? GetValutaDate() => bankTransaction!.GetValueDate();

    /// <inheritdoc />
    public string? GetTrxType() => bankTransaction!.GetTrxType();

    /// <inheritdoc />
    public bool GetIsReversal() => false;

    /// <inheritdoc />
    public string? GetCurrency() => bankTransaction!.GetCurrency();

    /// <inheritdoc />
    public decimal? GetStmtAmt() => bankTransaction!.GetAmount();

    /// <inheritdoc />
    public decimal? GetTrxAmt() => bankTransaction!.GetAmount();

    /// <inheritdoc />
    public decimal? GetInterestAmt() => 0m;

    /// <inheritdoc />
    public string? GetMemo() => bankTransaction!.GetMemo();

    /// <inheritdoc />
    public string? GetChargeName() => bankTransaction!.GetMemo();

    /// <inheritdoc />
    public decimal? GetChargeAmt() => 0m;

    /// <inheritdoc />
    public string? GetPayeeDescription() => bankTransaction!.GetPayeeDescription();
} //	BankStatementHandler
