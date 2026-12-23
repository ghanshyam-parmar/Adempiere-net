namespace Compiere.Impexp;

/// <summary>
/// Interface to be implemented by bank statement loader classes.
/// Port of <c>org.compiere.impexp.BankStatementLoaderInterface</c> (274 Java lines).
/// </summary>
/// <remarks>
/// Bank statement loader classes that implement this interface can be loaded by the
/// <c>MBankStatementLoader</c> controller class. The Java usage pattern is kept:
/// <list type="number">
/// <item><see cref="Init"/> is called in order to initialize the loader;</item>
/// <item><see cref="IsValid"/> is called, allowing the loader to perform data validation;</item>
/// <item><see cref="LoadLines"/> is called, requesting the loader to start loading statement lines;</item>
/// <item>for every statement line that the loader encounters it calls the <c>SaveLine()</c> method of the
/// controller object it obtained as part of <see cref="Init"/>;</item>
/// <item>the controller object can then obtain the data for the current bank statement line by using the
/// corresponding get methods of the loader class.</item>
/// </list>
/// <para>Type substitutions (the port's standard Java to C# mapping):</para>
/// <list type="bullet">
/// <item><c>java.sql.Timestamp</c> → <see cref="DateTime"/>? (<c>DateTime?</c>);</item>
/// <item><c>java.math.BigDecimal</c> → <c>decimal?</c>. Java returns <c>null</c> for "not provided" values, so the
/// amount getters are nullable.</item>
/// </list>
/// <para>Deviation: Java's <c>init(MBankStatementLoader controller)</c> takes the
/// <c>org.compiere.model.MBankStatementLoader</c> controller class. That controller is not ported yet (it is the
/// 312-line PO that reads <c>C_BankStatementLoader</c> and inserts into <c>I_BankStatement</c>). The port therefore
/// takes the narrow controller contract that the loader classes actually use,
/// <see cref="IBankStatementLoaderController"/>, so that this package compiles without inventing the controller. When
/// <c>MBankStatementLoader</c> is ported it must implement <see cref="IBankStatementLoaderController"/>; its Java code
/// passes <c>this</c> to <c>loader.init(...)</c> and is called back through <c>saveLine()</c>.</para>
/// </remarks>
public interface BankStatementLoaderInterface
{
    /// <summary>
    /// Initialize the loader.
    /// </summary>
    /// <param name="controller">Reference to the controller object (Java <c>MBankStatementLoader</c>).</param>
    /// <returns>Initialized successfully.</returns>
    bool Init(IBankStatementLoaderController controller);

    /// <summary>
    /// Verify whether the data to be imported is valid.
    /// </summary>
    /// <returns>Data is valid. If the actual loader does not do any validity checks it just returns true.</returns>
    bool IsValid();

    /// <summary>
    /// Start importing statement lines.
    /// </summary>
    /// <returns>Statement lines imported successfully.</returns>
    bool LoadLines();

    /// <summary>
    /// Return the most recent error.
    /// </summary>
    /// <returns>Error message.</returns>
    string? GetLastErrorMessage();

    /// <summary>
    /// Return the most recent error description.
    /// </summary>
    /// <returns>Error description.</returns>
    string? GetLastErrorDescription();

    /// <summary>
    /// The last time this loader acquired bank statement data. For OFX this is the <c>DTEND</c> value.
    /// </summary>
    /// <returns>Date last run, or <see langword="null"/> when the loader does not provide it.</returns>
    DateTime? GetDateLastRun();

    /// <summary>
    /// The routing number of the bank account for the statement line.
    /// </summary>
    /// <returns>Routing number.</returns>
    string? GetRoutingNo();

    /// <summary>
    /// The account number of the bank account for the statement line.
    /// </summary>
    /// <returns>Bank account number.</returns>
    string? GetBankAccountNo();

    /// <summary>
    /// Statement level reference information.
    /// </summary>
    /// <returns>Statement reference, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetStatementReference();

    /// <summary>
    /// Date of the bank statement.
    /// </summary>
    /// <returns>Statement date, or <see langword="null"/> when the loader does not provide it.</returns>
    DateTime? GetStatementDate();

    /// <summary>
    /// Transaction ID assigned by the bank. For OFX this is the <c>FITID</c>.
    /// </summary>
    /// <returns>Transaction ID, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetTrxID();

    /// <summary>
    /// Statement line level reference information. For OFX this is the <c>REFNUM</c> field.
    /// </summary>
    /// <returns>Reference, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetReference();

    /// <summary>
    /// Check number, in case the transaction was initiated by a check. For OFX this is the <c>CHECKNUM</c> field,
    /// for MS-Money (OFC) the <c>CHKNUM</c> field.
    /// </summary>
    /// <returns>Transaction reference, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetCheckNo();

    /// <summary>
    /// Payee name. For OFX this is the <c>NAME</c> or <c>PAYEE/NAME</c> field.
    /// </summary>
    /// <returns>Payee name, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetPayeeName();

    /// <summary>
    /// Transaction payee description, used for additional information.
    /// </summary>
    /// <returns>Description, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetPayeeDescription();

    /// <summary>
    /// Account information of "the other party".
    /// </summary>
    /// <returns>Payee bank account number, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetPayeeAccountNo();

    /// <summary>
    /// Statement line date. This has to be provided by all loader classes.
    /// </summary>
    /// <returns>Statement line date.</returns>
    DateTime? GetStatementLineDate();

    /// <summary>
    /// Date at which the funds became available.
    /// </summary>
    /// <returns>Effective date, or <see langword="null"/> when the loader does not provide it.</returns>
    DateTime? GetValutaDate();

    /// <summary>
    /// Transaction type, as used by the bank. Whether a transaction is credit or debit depends on the amount
    /// (i.e. negative); this field is for reference only.
    /// </summary>
    /// <returns>Transaction type, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetTrxType();

    /// <summary>
    /// Indicates whether this transaction is a reversal.
    /// </summary>
    /// <returns><see langword="true"/> if this is a reversal.</returns>
    bool GetIsReversal();

    /// <summary>
    /// Currency, as it appears in the import data (the loader must not process it).
    /// </summary>
    /// <returns>Currency, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetCurrency();

    /// <summary>
    /// Statement line amount. This has to be provided by all loader classes.
    /// </summary>
    /// <returns>Statement line amount.</returns>
    decimal? GetStmtAmt();

    /// <summary>
    /// Transaction amount.
    /// </summary>
    /// <returns>Transaction amount.</returns>
    decimal? GetTrxAmt();

    /// <summary>
    /// Interest amount.
    /// </summary>
    /// <returns>Interest amount.</returns>
    decimal? GetInterestAmt();

    /// <summary>
    /// Additional descriptive information. For OFX this is the <c>MEMO</c> field, for SWIFT MT940 the "86" line.
    /// </summary>
    /// <returns>Memo, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetMemo();

    /// <summary>
    /// Name of the charge, in case this transaction is a bank charge.
    /// </summary>
    /// <returns>Charge name, or <see langword="null"/> when the loader does not provide it.</returns>
    string? GetChargeName();

    /// <summary>
    /// Charge amount, in case this transaction is a bank charge.
    /// </summary>
    /// <returns>Charge amount, or <see langword="null"/> when the loader does not provide it.</returns>
    decimal? GetChargeAmt();
}

/// <summary>
/// The slice of the bank statement controller that the OFX loader handler uses.
/// </summary>
/// <remarks>
/// Java's loader code talks to <c>org.compiere.model.MBankStatementLoader</c>;
/// <c>OFXBankStatementHandler.endElement</c> calls only <c>saveLine()</c>,
/// <c>getErrorMessage()</c> and <c>getErrorDescription()</c> on it. That PO controller is not ported yet, so the three
/// members are declared here instead of guessing the class.
/// <para>Java's <c>OFXFileBankStatementLoader.init</c> additionally asks the controller for
/// <c>getLocalFileName()</c> and <c>getFileName()</c> (the generated <c>X_C_BankStatementLoader</c> getters). Those are
/// PO properties, not part of this behavioural contract; a ported file loader should type its own <c>init</c> with the
/// generated model class and downcast, or the future controller should expose them.</para>
/// </remarks>
public interface IBankStatementLoaderController
{
    /// <summary>
    /// Load the current statement line into the bank statement import table (Java <c>saveLine()</c>).
    /// </summary>
    /// <returns>Statement line was loaded successfully.</returns>
    bool SaveLine();

    /// <summary>
    /// Return the most recent error message (Java <c>getErrorMessage()</c>).
    /// </summary>
    /// <returns>Error message, possibly <see langword="null"/> as in Java.</returns>
    string? GetErrorMessage();

    /// <summary>
    /// Return the most recent error description (Java <c>getErrorDescription()</c>).
    /// </summary>
    /// <returns>Error description, possibly <see langword="null"/> as in Java.</returns>
    string? GetErrorDescription();
}
