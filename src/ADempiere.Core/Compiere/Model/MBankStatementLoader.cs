using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Impexp;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Bank Statement Loader Model.
/// Line-for-line port of <c>org.compiere.model.MBankStatementLoader</c> (312 Java lines; every significant Java line
/// has a counterpart). Java package <c>org.compiere.model</c> → C# namespace <c>Compiere.Model</c>.
/// </summary>
/// <remarks>
/// <para>
/// This is the controller the ported <see cref="BankStatementLoaderInterface"/> anticipated: it implements
/// <see cref="IBankStatementLoaderController"/>, passes <c>this</c> to <c>loader.Init(...)</c> and is called back
/// through <see cref="SaveLine"/>, exactly as Java passes <c>this</c> to <c>m_loader.init(this)</c> and is called back
/// through <c>saveLine()</c>.
/// </para>
/// <para><b>Java -&gt; C# substitutions (standard house mappings)</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?; <c>java.sql.ResultSet rs</c> → <see cref="DbDataReader"/> (the generated
/// <see cref="X_C_BankStatementLoader"/> base constructors already take those types).</item>
/// <item><b>Logger</b>: Java uses the inherited <c>protected CLogger log = CLogger.getCLogger(getClass())</c> from
/// <c>PO</c>. The ported <see cref="PO"/> exposes only <c>Get_Logger()</c> (its static <c>PO</c> logger), so the
/// per-class logger is declared here as <see cref="s_log"/>: <c>log.info</c> → <see cref="CLogger.Info"/>,
/// <c>log.config</c> → <see cref="CLogger.Config"/>.</item>
/// <item><c>Class.forName(getStmtLoaderClass())</c> + <c>.newInstance()</c> → <see cref="Type.GetType(string)"/> first,
/// then a lookup in this assembly (<see cref="System.Reflection.Assembly.GetType(string)"/>) — the CLR equivalent of
/// the classloader lookup <c>Class.forName</c> performs — then <see cref="TypeLoadException"/> when the class is not
/// found. <see cref="Activator.CreateInstance(Type)"/> instantiates it. The cast to
/// <see cref="BankStatementLoaderInterface"/> plays the role of Java's <c>(BankStatementLoaderInterface)</c> cast, so a
/// class that does not implement the interface raises <see cref="InvalidCastException"/>. Both failures land in the
/// same <c>catch (Exception)</c> block and produce <c>"ClassNotLoaded"</c>. <b>Consequence</b>: the value stored in
/// <c>C_BankStatementLoader.StmtLoaderClass</c> must be a CLR type name in the port (not the Java package name).</item>
/// <item><c>e.getMessage()</c> → <see cref="Exception.Message"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>get_ID()</c> → <see cref="PO.GetID"/>; <c>getName()</c> → the generated <see cref="Name"/> property;
/// <c>getStmtLoaderClass()</c> → the generated <see cref="StmtLoaderClass"/> property.</item>
/// <item><c>Util.isEmpty(...)</c> → <c>global::Compiere.Util.Util.IsEmpty(...)</c> (house rule: the bare
/// <c>Util.IsEmpty</c> form does not resolve against <c>Compiere.Model</c>).</item>
/// <item><c>java.io.Serializable</c> / <c>serialVersionUID</c>: no CLR equivalent and no caller depends on the Java
/// serialization contract, so it is omitted.</item>
/// <item>Java's trailing <c>imp = null;</c> in <see cref="SaveLine"/> is a GC hint with no observable C# counterpart
/// and is omitted.</item>
/// </list>
/// <para><b>Generated-row setters</b>: Java's generated <c>X_I_BankStatement</c> exposes boolean setters for the
/// <c>Processed</c>/<c>I_IsImported</c> flag columns; the C# generated row exposes them as <c>string?</c> properties, so
/// <c>setProcessed(false)</c>/<c>setI_IsImported(false)</c> become the flag values <c>"N"</c> (the generated Java
/// setters persist the same <c>"Y"</c>/<c>"N"</c> flags).</para>
/// <para><b><c>MBankAccount</c> is ported</b> (Stage12, compiled): the Java line
/// <c>MBankAccount account = MBankAccount.get(getCtx(), getC_BankAccount_ID());</c> is kept as
/// <see cref="MBankAccount.Get"/> with the same arguments, and <c>account.getC_Currency_ID()</c> is the generated
/// <see cref="X_C_BankAccount.C_Currency_ID"/> property. No substitution is needed.</para>
/// <para><b>Companions</b>: the Java class needs no other model. The concrete loader implementation named by
/// <c>StmtLoaderClass</c> is data-driven (no compile-time reference in Java either); the ported implementations live in
/// <c>Compiere.Impexp</c>/<c>Adempiere.Spin.Util.Impexp</c> under their CLR names. When no such class is configured the
/// loader reports <c>"ClassNotLoaded"</c>, exactly as Java does.</para>
/// </remarks>
public class MBankStatementLoader : X_C_BankStatementLoader, IBankStatementLoaderController
{
    /// <summary>Logger (Java's inherited per-class <c>PO.log</c>; see the type remarks).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBankStatementLoader));

    /// <summary>Number of statement lines imported.</summary>
    private int loadCount = 0;

    /// <summary>Message will be handled by Adempiere (e.g. translated).</summary>
    private string? errorMessage = "";

    /// <summary>Additional error description.</summary>
    private string? errorDescription = "";

    /// <summary>Loader object to use.</summary>
    private BankStatementLoaderInterface? m_loader = null;

    /// <summary>File name from process parameter.</summary>
    private string? localFileName = null;

    /// <summary>
    /// Create a Statement Loader.
    /// Added for compatibility with new PO infrastructure (bug# 968136).
    /// </summary>
    /// <param name="ctx">Current context.</param>
    /// <param name="c_BankStatementLoader_ID">loader to use.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementLoader(IDictionary<string, object?> ctx, int c_BankStatementLoader_ID, string? trxName)
        : base(ctx, c_BankStatementLoader_ID, trxName)
    {
        Init(null);
    }	//	MBankStatementLoader

    /// <summary>
    /// Create a Statement Loader.
    /// </summary>
    /// <param name="ctx">Current context.</param>
    /// <param name="c_BankStatementLoader_ID">loader to use.</param>
    /// <param name="fileName">input file.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementLoader(IDictionary<string, object?> ctx, int c_BankStatementLoader_ID, string? fileName, string? trxName)
        : base(ctx, c_BankStatementLoader_ID, trxName)
    {
        Init(fileName);
    }	//	MBankStatementLoader

    /// <summary>
    /// Create a Statement Loader.
    /// </summary>
    /// <param name="ctx">Current context.</param>
    /// <param name="rs">ResultSet.</param>
    /// <param name="trxName">transaction.</param>
    public MBankStatementLoader(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
        Init(null);
    }	//	MBankStatementLoader

    /// <summary>
    /// Resolve and instantiate the configured loader class (Java <c>init(String fileName)</c>).
    /// </summary>
    /// <param name="fileName">file name from the process parameter.</param>
    private void Init(string? fileName)
    {
        localFileName = fileName;
        try
        {
            s_log.Info("MBankStatementLoader Class Name=" + StmtLoaderClass);
            var bsrClass = Type.GetType(StmtLoaderClass!)
                           ?? typeof(MBankStatementLoader).Assembly.GetType(StmtLoaderClass!)
                           ?? throw new TypeLoadException(StmtLoaderClass);
            m_loader = (BankStatementLoaderInterface)Activator.CreateInstance(bsrClass)!;
        }
        catch (Exception e)
        {
            errorMessage = "ClassNotLoaded";
            errorDescription = e.Message;
        }
    }

    /// <summary>
    /// Return Name.
    /// </summary>
    /// <returns>Name.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MBankStatementLoader[")
            .Append(GetID()).Append("-").Append(Name)
            .Append("]");
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Return Local File Name.
    /// </summary>
    /// <returns>Name.</returns>
    public string? GetLocalFileName()
    {
        return localFileName;
    }	//	getLocalFileName

    /// <summary>
    /// Start loading Bankstatements.
    /// </summary>
    /// <returns>true if loading completed successfully.</returns>
    public bool LoadLines()
    {
        var result = false;
        s_log.Info("MBankStatementLoader.loadLines");
        var loader = m_loader;
        if (loader == null)
        {
            errorMessage = "ClassNotLoaded";
            return result;
        }
        //	Initialize the Loader
        if (!loader.Init(this))
        {
            errorMessage = loader.GetLastErrorMessage();
            errorDescription = loader.GetLastErrorDescription();
            return result;
        }
        //	Verify whether the data structure is valid
        if (!loader.IsValid())
        {
            errorMessage = loader.GetLastErrorMessage();
            errorDescription = loader.GetLastErrorDescription();
            return result;
        }
        //	Load statement lines
        if (!loader.LoadLines())
        {
            errorMessage = loader.GetLastErrorMessage();
            errorDescription = loader.GetLastErrorDescription();
            return result;
        }
        result = true;
        return result;
    }	//	loadLines

    /// <summary>
    /// Load a bank statement into the I_BankStatement table.
    /// </summary>
    /// <returns>Statement line was loaded successfully.</returns>
    /// <remarks>
    /// This method is called by the BankStatementLoadere whenever a complete statement line has been read.
    /// </remarks>
    public bool SaveLine()
    {
        s_log.Info("MBankStatementLoader.importLine");
        var result = false;
        X_I_BankStatement imp = new X_I_BankStatement(GetCtx(), 0, Get_TrxName());
        var loader = m_loader;
        if (loader == null)
        {
            errorMessage = "LoadError";
            return result;
        }
        //	Bank Account fields
        s_log.Config("MBankStatementLoader.importLine Bank Account=" + loader.GetBankAccountNo());
        imp.BankAccountNo = loader.GetBankAccountNo();
        s_log.Config("MBankStatementLoader.importLine Routing No=" + loader.GetRoutingNo());
        imp.RoutingNo = loader.GetRoutingNo();

        //	Statement fields
        s_log.Config("MBankStatementLoader.importLine EFT Statement Reference No=" + loader.GetStatementReference());
        imp.EftStatementReference = loader.GetStatementReference();
        s_log.Config("MBankStatementLoader.importLine EFT Statement Date=" + loader.GetStatementDate());
        imp.EftStatementDate = loader.GetStatementDate();
        s_log.Config("MBankStatementLoader.importLine Statement Date=" + loader.GetStatementDate());
        imp.StatementDate = loader.GetStatementDate();

        //	Statement Line fields
        s_log.Config("MBankStatementLoader.importLine EFT Transaction ID=" + loader.GetTrxID());
        imp.EftTrxID = loader.GetTrxID();
        s_log.Config("MBankStatementLoader.importLine Statement Line Date=" + loader.GetStatementLineDate());
        imp.StatementLineDate = loader.GetStatementLineDate();
        imp.EftStatementLineDate = loader.GetStatementLineDate();
        s_log.Config("MBankStatementLoader.importLine Valuta Date=" + loader.GetValutaDate());
        imp.ValutaDate = loader.GetValutaDate();
        imp.EftValutaDate = loader.GetValutaDate();
        s_log.Config("MBankStatementLoader.importLine Statement Amount=" + loader.GetStmtAmt());
        imp.StmtAmt = loader.GetStmtAmt();
        imp.EftAmt = loader.GetStmtAmt();
        s_log.Config("MBankStatementLoader.importLine Transaction Amount=" + loader.GetTrxAmt());
        imp.TrxAmt = loader.GetTrxAmt();
        s_log.Config("MBankStatementLoader.importLine Interest Amount=" + loader.GetInterestAmt());
        imp.InterestAmt = loader.GetInterestAmt();
        s_log.Config("MBankStatementLoader.importLine Reference No=" + loader.GetReference());
        imp.ReferenceNo = loader.GetReference();
        imp.EftReference = loader.GetReference();
        s_log.Config("MBankStatementLoader.importLine Check No=" + loader.GetCheckNo());
        imp.EftCheckNo = loader.GetCheckNo();
        s_log.Config("MBankStatementLoader.importLine Memo=" + loader.GetMemo());
        imp.Memo = loader.GetMemo();
        imp.EftMemo = loader.GetMemo();
        s_log.Config("MBankStatementLoader.importLine Payee Name=" + loader.GetPayeeName());
        imp.EftPayee = loader.GetPayeeName();
        s_log.Config("MBankStatementLoader.importLine Payee Account No=" + loader.GetPayeeAccountNo());
        imp.EftPayeeAccount = loader.GetPayeeAccountNo();
        s_log.Config("MBankStatementLoader.importLine EFT Transaction Type=" + loader.GetTrxType());
        imp.EftTrxType = loader.GetTrxType();
        s_log.Config("MBankStatementLoader.importLine Currency=" + loader.GetCurrency());
        imp.EftCurrency = loader.GetCurrency();
        imp.ISO_Code = loader.GetCurrency();
        s_log.Config("MBankStatementLoader.importLine Charge Name=" + loader.GetChargeName());
        imp.ChargeName = loader.GetChargeName();
        s_log.Config("MBankStatementLoader.importLine Charge Amount=" + loader.GetChargeAmt());
        imp.ChargeAmt = loader.GetChargeAmt();
        imp.LineDescription = loader.GetPayeeDescription();
        //
        imp.C_BankAccount_ID = C_BankAccount_ID;
        if (global::Compiere.Util.Util.IsEmpty(imp.ISO_Code))
        {
            MBankAccount account = MBankAccount.Get(GetCtx(), C_BankAccount_ID);
            imp.C_Currency_ID = account.C_Currency_ID;
        }
        imp.Processed = "N";
        imp.I_IsImported = "N";
        try
        {
            imp.SaveEx();
            loadCount++;
            result = true;
        }
        catch (Exception e)
        {
            errorMessage = e.Message;
        }
        return result;
    }	//	importLine

    /// <summary>
    /// Return the most recent error.
    /// </summary>
    /// <returns>Error message.</returns>
    /// <remarks>
    /// This error message will be handled as a Adempiere message, (e.g. it can be translated).
    /// </remarks>
    public string? GetErrorMessage()
    {
        return errorMessage;
    }	//	getErrorMessage

    /// <summary>
    /// Return the most recent error description.
    /// </summary>
    /// <returns>Error description.</returns>
    /// <remarks>
    /// This is an additional error description, it can be used to provided descriptive information, such as a file name
    /// or SQL error, that can not be translated by the Adempiere message system.
    /// </remarks>
    public string? GetErrorDescription()
    {
        return errorDescription;
    }	//	getErrorDescription

    /// <summary>
    /// The total number of statement lines loaded.
    /// </summary>
    /// <returns>Number of imported statement lines.</returns>
    public int GetLoadCount()
    {
        return loadCount;
    }	//	getLoadCount
}	//	MBankStatementLoader
