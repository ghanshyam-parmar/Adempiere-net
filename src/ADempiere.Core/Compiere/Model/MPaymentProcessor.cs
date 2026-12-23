using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Payment Processor Model.
/// Line-for-line port of <c>org.compiere.model.MPaymentProcessor</c> (208 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file into the compiled <c>Compiere/Model</c> folder at integration.</para>
/// <para><b>Base type</b>: extends the generated <see cref="X_C_PaymentProcessor"/>, exactly as Java extends
/// <c>X_C_PaymentProcessor</c>; the generated columns used here are the generated properties
/// (<c>Commission</c>, <c>CostPerTrx</c>, <c>Accept*</c>, <c>RequireVV</c>, <c>Name</c>), so no
/// <c>Set_ValueOfColumn</c> workaround is needed (all are read/write in this generator).</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <c>DbDataReader</c>; <c>ArrayList</c> → <see cref="List{T}"/> (<c>list.toArray(retValue)</c> →
/// <see cref="List{T}.ToArray()"/>); <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>BigDecimal</c> →
/// <see cref="decimal"/>?; flags stay the <c>"Y"</c>/<c>"N"</c> strings — <c>setAcceptVisa(false)</c> → <c>"N"</c>,
/// <c>isAcceptVisa()</c> → <c>AcceptVisa == "Y"</c>; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no
/// <c>ZERO</c>); <c>get_ID()</c> → <see cref="PO.GetID"/>, <c>getName()</c> → <c>Name</c>, and <c>toString</c> →
/// <see cref="object.ToString"/> override with a <see cref="StringBuilder"/>.</para>
/// <para><b>Reference-list constants gap</b>: Java reads <c>MPayment.TENDERTYPE_DirectDeposit</c> and
/// <c>MPayment.TENDERTYPE_DirectDebit</c> (inherited from Java's generated <c>X_C_Payment</c>). The C# generator emitted
/// only part of the reference-list constants on the ported <see cref="MPayment"/> (it has
/// <c>TENDERTYPE_CreditCard</c>/<c>TENDERTYPE_Check</c> and all <c>CREDITCARDTYPE_*</c> used here, but not the two
/// <c>TENDERTYPE_Direct*</c> values — the same generator gap documented for <c>X_AD_Chart</c>'s <c>TIMEUNIT_*</c> on
/// <see cref="MChartDatasource"/>), so they are declared in this class with the Java values from <c>X_C_Payment</c>:
/// DirectDeposit <c>"A"</c>, DirectDebit <c>"D"</c>. No value is invented; rebase to <c>MPayment</c> once the generator
/// emits them.</para>
/// <para><b>JDBC substitution</b>: <c>DB.prepareStatement(sql, trxName)</c> + <c>setInt</c>/<c>setBigDecimal</c> +
/// <c>executeQuery</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/> with the positional
/// parameter array and a <c>DbDataReader</c>; <c>rs.close()/pstmt.close()</c> → the <c>using</c> scopes. Java's checked
/// <c>SQLException</c> has no C# counterpart, so the block catches <see cref="Exception"/> and logs it with Java's
/// <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>; Java's <c>s_log.log(level, message, e)</c> →
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>.</para>
/// <para><b>Nullability</b>: Java's second <c>find</c> returns <see langword="null"/> on a SQL error (its Javadoc says
/// "or null"), so the ported return type is <c>MPaymentProcessor[]?</c>. The <c>tender</c>, <c>CCType</c> and
/// <c>trxName</c> parameters are nullable because Java compares the first two with <c>String.equals</c> (null-safe:
/// <c>"A".equals(null)</c> is false) and passes the transaction through to JDBC. <c>Amt</c> is <see cref="decimal"/>?
/// because it is a <c>setBigDecimal</c> JDBC parameter and may be NULL.</para>
/// <para><b>Java behaviour reproduced</b>: the public 8-argument <c>find</c> ignores its <c>AD_Org_ID</c> argument and
/// forwards to the protected 7-argument one (kept verbatim); no warning is logged for the ignored organization. The SQL
/// string and its appended optional <c>Accept*</c> clauses, the "not found"/"#" logging texts, and the default values of
/// the id-0 constructor are unchanged. The Javadoc mismatch in Java (it says "BankAccount &amp; PaymentProcessor" while
/// only processors are returned) is not corrected. Only <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// </remarks>
public class MPaymentProcessor : X_C_PaymentProcessor
{
    /// <summary>Java <c>MPayment.TENDERTYPE_DirectDeposit</c> (the generator does not emit it — see the type remarks).</summary>
    private const string TENDERTYPE_DirectDeposit = "A";

    /// <summary>Java <c>MPayment.TENDERTYPE_DirectDebit</c> (the generator does not emit it — see the type remarks).</summary>
    private const string TENDERTYPE_DirectDebit = "D";

    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MPaymentProcessor));

    /// <summary>
    /// Get BankAccount &amp; PaymentProcessor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tender">optional Tender see <c>TENDER_</c>.</param>
    /// <param name="CCType">optional CC Type see <c>CC_</c>.</param>
    /// <param name="AD_Client_ID">Client.</param>
    /// <param name="AD_Org_ID">Organization (ignored by the Java body).</param>
    /// <param name="C_Currency_ID">Currency (ignored).</param>
    /// <param name="Amt">Amount (ignored).</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Array of PaymentProcessor, or <see langword="null"/> (as Java's Javadoc says).</returns>
    public static MPaymentProcessor[]? Find(IDictionary<string, object?> ctx,
        string? tender, string? CCType,
        int AD_Client_ID, int AD_Org_ID, int C_Currency_ID, decimal? Amt, string? trxName)
    {
        return Find(ctx, tender, CCType, AD_Client_ID, C_Currency_ID, Amt, trxName);
    }

    /// <summary>
    /// Get BankAccount &amp; PaymentProcessor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tender">optional Tender see <c>TENDER_</c>.</param>
    /// <param name="CCType">optional CC Type see <c>CC_</c>.</param>
    /// <param name="AD_Client_ID">Client.</param>
    /// <param name="C_Currency_ID">Currency (ignored).</param>
    /// <param name="Amt">Amount (ignored).</param>
    /// <param name="trxName">transaction.</param>
    /// <returns>Array of PaymentProcessor, or <see langword="null"/> on a SQL error.</returns>
    protected static MPaymentProcessor[]? Find(IDictionary<string, object?> ctx,
        string? tender, string? CCType,
        int AD_Client_ID, int C_Currency_ID, decimal? Amt, string? trxName)
    {
        var list = new List<MPaymentProcessor>();
        var sql = new StringBuilder("SELECT * "
                                   + "FROM C_PaymentProcessor "
                                   + "WHERE AD_Client_ID=? AND IsActive='Y'"				//	#1
                                   + " AND (C_Currency_ID IS NULL OR C_Currency_ID=?)"		//	#2
                                   + " AND (MinimumAmt IS NULL OR MinimumAmt = 0 OR MinimumAmt <= ?)");	//	#3
        if (TENDERTYPE_DirectDeposit == tender)
        {
            sql.Append(" AND AcceptDirectDeposit='Y'");
        }
        else if (TENDERTYPE_DirectDebit == tender)
        {
            sql.Append(" AND AcceptDirectDebit='Y'");
        }
        else if (MPayment.TENDERTYPE_Check == tender)
        {
            sql.Append(" AND AcceptCheck='Y'");
        }
        //  CreditCards
        else if (MPayment.CREDITCARDTYPE_ATM == CCType)
        {
            sql.Append(" AND AcceptATM='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_Amex == CCType)
        {
            sql.Append(" AND AcceptAMEX='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_Visa == CCType)
        {
            sql.Append(" AND AcceptVISA='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_MasterCard == CCType)
        {
            sql.Append(" AND AcceptMC='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_Diners == CCType)
        {
            sql.Append(" AND AcceptDiners='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_Discover == CCType)
        {
            sql.Append(" AND AcceptDiscover='Y'");
        }
        else if (MPayment.CREDITCARDTYPE_PurchaseCard == CCType)
        {
            sql.Append(" AND AcceptCORPORATE='Y'");
        }

        //
        try
        {
            object?[] parameters = [AD_Client_ID, C_Currency_ID, Amt];
            using var pstmt = DB.PrepareStatement(sql.ToString(), parameters, trxName);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MPaymentProcessor(ctx, rs, trxName));
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, "find - " + sql, e);
            return null;
        }

        //
        if (list.Count == 0)
        {
            s_log.Warning("find - not found - AD_Client_ID=" + AD_Client_ID
                          + ", C_Currency_ID=" + C_Currency_ID + ", Amt=" + Amt);
        }
        else
        {
            s_log.Fine("find - #" + list.Count + " - AD_Client_ID=" + AD_Client_ID
                       + ", C_Currency_ID=" + C_Currency_ID + ", Amt=" + Amt);
        }

        return list.ToArray();
    }   //  find

    /// <summary>
    /// Payment Processor Model.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_PaymentProcessor_ID">payment processor.</param>
    /// <param name="trxName">transaction.</param>
    public MPaymentProcessor(IDictionary<string, object?> ctx, int C_PaymentProcessor_ID, string? trxName)
        : base(ctx, C_PaymentProcessor_ID, trxName)
    {
        if (C_PaymentProcessor_ID == 0)
        {
            //	setC_BankAccount_ID (0);		//	Parent
            //	setUserID (null);
            //	setPassword (null);
            //	setHostAddress (null);
            //	setHostPort (0);
            Commission = 0m; //	setCommission (Env.ZERO)
            AcceptVisa = "N"; //	setAcceptVisa (false)
            AcceptMC = "N"; //	setAcceptMC (false)
            AcceptAMEX = "N"; //	setAcceptAMEX (false)
            AcceptDiners = "N"; //	setAcceptDiners (false)
            CostPerTrx = 0m; //	setCostPerTrx (Env.ZERO)
            AcceptCheck = "N"; //	setAcceptCheck (false)
            RequireVV = "N"; //	setRequireVV (false)
            AcceptCorporate = "N"; //	setAcceptCorporate (false)
            AcceptDiscover = "N"; //	setAcceptDiscover (false)
            AcceptATM = "N"; //	setAcceptATM (false)
            AcceptDirectDeposit = "N"; //	setAcceptDirectDeposit (false)
            AcceptDirectDebit = "N"; //	setAcceptDirectDebit (false)
            //	setName (null);
        }
    }	//	MPaymentProcessor

    /// <summary>
    /// Payment Processor Model.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MPaymentProcessor(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MPaymentProcessor

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MPaymentProcessor[")
            .Append(GetID()).Append('-').Append(Name)
            .Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Does Payment Processor accepts tender / CC.
    /// </summary>
    /// <param name="TenderType">tender type.</param>
    /// <param name="CreditCardType">credit card type.</param>
    /// <returns><see langword="true"/> if accepted.</returns>
    public bool Accepts(string? TenderType, string? CreditCardType)
    {
        if ((TENDERTYPE_DirectDeposit == TenderType && AcceptDirectDeposit == "Y")
            || (TENDERTYPE_DirectDebit == TenderType && AcceptDirectDebit == "Y")
            || (MPayment.TENDERTYPE_Check == TenderType && AcceptCheck == "Y")
            //
            || (MPayment.CREDITCARDTYPE_ATM == CreditCardType && AcceptATM == "Y")
            || (MPayment.CREDITCARDTYPE_Amex == CreditCardType && AcceptAMEX == "Y")
            || (MPayment.CREDITCARDTYPE_PurchaseCard == CreditCardType && AcceptCorporate == "Y")
            || (MPayment.CREDITCARDTYPE_Diners == CreditCardType && AcceptDiners == "Y")
            || (MPayment.CREDITCARDTYPE_Discover == CreditCardType && AcceptDiscover == "Y")
            || (MPayment.CREDITCARDTYPE_MasterCard == CreditCardType && AcceptMC == "Y")
            || (MPayment.CREDITCARDTYPE_Visa == CreditCardType && AcceptVisa == "Y"))
        {
            return true;
        }

        return false;
    }	//	accepts
}	//	MPaymentProcessor
