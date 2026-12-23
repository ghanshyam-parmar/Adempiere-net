using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Payments.
/// Port of <c>org.compiere.process.ImportPayment</c> (579 lines).
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>.
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>MBankAccount</c> is not ported. <c>MBankAccount.get(ctx, id)</c> and the per-row
/// <c>MBankAccount.get(m_ctx, C_BankAccount_ID)</c> are reproduced by <see cref="GetBankAccount"/> as a generated
/// <see cref="X_C_BankAccount"/> loaded by ID; the Java model's only members used here are
/// <c>get_ID</c>/<c>getAD_Org_ID</c>/<c>getAD_Client_ID</c>/<c>getAccountNo</c>, all of which the generated class
/// exposes. The Java cache is not reproduced (the port always loads the row), and a missing ID yields the same
/// detected id 0, so the <c>@NotFound@</c> check is unchanged.</item>
/// <item><c>AdempiereUserError</c> is not ported; the failure is thrown as <see cref="AdempiereException"/> with the
/// same message (the process framework treats both as a process error).</item>
/// <item>The generated <c>X_I_Payment</c> is the same column set as Java's; it has <b>no</b> <c>Description</c>,
/// <c>C_ConversionType_ID</c> or <c>ConversionTypeValue</c> columns (Java's generated class does not have them
/// either). Java's <c>imp.get_ValueAsString(MPayment.COLUMNNAME_Description)</c> and
/// <c>imp.get_ValueAsInt(MPayment.COLUMNNAME_C_ConversionType_ID)</c> therefore read a null/0 value; the port uses
/// <see cref="PO.Get_Value(string?)"/> + <c>?.ToString()</c> and the index-based
/// <see cref="PO.Get_ValueAsInt(int)"/> (with <see cref="PO.GetColumnIndex(string?)"/>), because the port's
/// <c>PO.Get_ValueAsString(string?)</c> returns an empty string for a null value while Java returns
/// <see langword="null"/>.</item>
/// <item><c>payment.setSwipe(...)</c> has no MPayment counterpart and <c>Swipe</c> is getter-only in the generated
/// class, so the column is written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/> (the public equivalent
/// of the Java generated <c>set_Value</c>). The same applies to the payment-message columns, which MPayment already
/// exposes as <c>SetR_AuthCode</c>/<c>SetR_Info</c>/<c>SetR_PnRef</c>/<c>SetR_RespMsg</c>/<c>SetR_Result</c> (used
/// here) and to <c>setAD_Org_ID</c>, reproduced by <see cref="MPayment.SetAD_Org_ID(int)"/>.</item>
/// <item><c>MPayment</c> <b>is</b> on disk. Java's <c>payment.setDocumentNo</c>/<c>setPONum</c>/<c>setTrxType</c>/
/// <c>setTenderType</c>/<c>setDateAcct</c>/<c>setDateTrx</c>/<c>setDescription</c>/<c>setC_BPartner_ID</c>/
/// <c>setC_Invoice_ID</c>/<c>setC_DocType_ID</c>/<c>setC_Currency_ID</c>/<c>setC_ConversionType_ID</c>/
/// <c>setC_Charge_ID</c>/<c>setChargeAmt</c>/<c>setA_*</c>/<c>setOrig_TrxID</c>/<c>setVoiceAuthCode</c> are the
/// generated setters, reproduced by the matching generated properties; the model-specific setters
/// (<c>setC_BankAccount_ID</c>, <c>setCreditCardNumber</c>, <c>setCreditCardVV</c>, <c>setCreditCardExpMM</c>,
/// <c>setCreditCardExpYY</c>, <c>setMicr</c>, <c>setRoutingNo</c>, <c>setAccountNo</c>, <c>setCheckNo</c>,
/// <c>setPayAmt</c>, <c>setTaxAmt</c>, <c>setWriteOffAmt</c>, <c>setDiscountAmt</c>) are the ported MPayment
/// methods of the same names.</item>
/// <item><c>payment.processIt(m_docAction)</c>: <see cref="MPayment"/> implements <see cref="DocAction"/>, so the
/// port calls <see cref="MPayment.SetDocAction(string?)"/> then <see cref="MPayment.ProcessIt(string)"/>, which is
/// the ported document engine path (see the MPayment remarks).</item>
/// <item>Java keeps the <c>I_Payment</c> <c>ResultSet</c> open while saving payments; ADO.NET allows a single active
/// reader per connection, so the rows are materialized as <see cref="X_I_Payment"/> first and then processed in the
/// same order.</item>
/// <item>Java's <c>catch (SQLException)</c>/<c>throws Exception</c> have no checked counterpart; the block catches
/// <see cref="Exception"/>.</item>
/// <item>The private field <c>m_ctx</c> is assigned in <c>prepare</c> exactly as in Java; it is the context the
/// import rows are read with (Java: <c>Env.getCtx()</c>).</item>
/// </list>
/// </para>
/// </remarks>
public class ImportPayment : SvrProcess
{
    /// <summary>Organization to be imported to.</summary>
    private int p_AD_Org_ID;

    /// <summary>Default Bank Account.</summary>
    private int p_C_BankAccount_ID;

    /// <summary>Delete old Imported.</summary>
    private bool p_deleteOldImported;

    /// <summary>Document Action.</summary>
    private string? m_docAction;

    /// <summary>Properties.</summary>
    private IDictionary<string, object?> m_ctx = null!;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>
    /// Java reads <c>((BigDecimal)para[i].getParameter()).intValue()</c> and
    /// <c>"Y".equals(para[i].getParameter())</c>; the port uses the parameter's typed accessors, as in the ported
    /// <c>ImportBPartner</c>/<c>ImportInvoice</c>.
    /// </remarks>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (name == "AD_Org_ID")
            {
                p_AD_Org_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "C_BankAccount_ID")
            {
                p_C_BankAccount_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                p_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "DocAction")
            {
                m_docAction = parameters[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        m_ctx = Env.GetCtx();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>info.</returns>
    protected override string? DoIt()
    {
        log.Info("C_BankAccount_ID" + p_C_BankAccount_ID);
        var ba = GetBankAccount(p_C_BankAccount_ID);
        if (p_C_BankAccount_ID == 0 || ba.GetID() != p_C_BankAccount_ID)
        {
            throw new AdempiereException("@NotFound@ @C_BankAccount_ID@ - " + p_C_BankAccount_ID);
        }

        if (p_AD_Org_ID != ba.AD_Org_ID && ba.AD_Org_ID != 0)
        {
            p_AD_Org_ID = ba.AD_Org_ID;
        }

        log.Info("AD_Org_ID=" + p_AD_Org_ID);

        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + ba.AD_Client_ID;

        //	****	Prepare	****

        //	Delete Old Imported
        if (p_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_Payment "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(ba.AD_Client_ID).Append("),"
                                + " AD_Org_ID = COALESCE (AD_Org_ID,").Append(p_AD_Org_ID).Append("),");
        sql.Append(" IsActive = COALESCE (IsActive, 'Y'),"
                   + " Created = COALESCE (Created, SysDate),"
                   + " CreatedBy = COALESCE (CreatedBy, 0),"
                   + " Updated = COALESCE (Updated, SysDate),"
                   + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                   + " I_ErrorMsg = ' ',"
                   + " I_IsImported = ? "
                   + "WHERE I_IsImported<>? OR I_IsImported IS NULL OR AD_Client_ID IS NULL OR AD_Org_ID IS NULL OR AD_Client_ID=0 OR AD_Org_ID=0");
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "N", "Y" }, Get_TrxName());
        log.Info("Reset=" + no);

        sql = new StringBuilder("UPDATE I_Payment o "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0"
                                + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Org=" + no);
        }

        //	Set Bank Account
        sql = new StringBuilder("UPDATE I_Payment i "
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
                                + "AND i.I_IsImported<>? "
                                + "OR i.I_IsImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account (With Routing No)=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment i "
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
                                + "AND i.I_isImported<>? "
                                + "OR i.I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account (Without Routing No)=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_BankAccount_ID=(SELECT C_BankAccount_ID FROM C_BankAccount a WHERE a.C_BankAccount_ID=").Append(p_C_BankAccount_ID);
        sql.Append(" and a.AD_Client_ID=i.AD_Client_ID) "
                   + "WHERE i.C_BankAccount_ID IS NULL "
                   + "AND i.BankAccountNo IS NULL "
                   + "AND i.I_isImported<>? "
                   + "OR i.I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Bank Account=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_isImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Bank Account, ' "
                                + "WHERE C_BankAccount_ID IS NULL "
                                + "AND I_isImported<>? "
                                + "OR I_isImported IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Bank Account=" + no);
        }

        //	Set Currency
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_Currency_ID=(SELECT C_Currency_ID FROM C_Currency c"
                                + " WHERE i.ISO_Code=c.ISO_Code AND c.AD_Client_ID IN (0,i.AD_Client_ID)) "
                                + "WHERE C_Currency_ID IS NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Set Currency=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_Currency_ID=(SELECT C_Currency_ID FROM C_BankAccount WHERE C_BankAccount_ID=i.C_BankAccount_ID) "
                                + "WHERE i.C_Currency_ID IS NULL "
                                + "AND i.ISO_Code IS NULL").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Set Currency=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=No Currency,' "
                                + "WHERE C_Currency_ID IS NULL "
                                + "AND I_IsImported<>? "
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Currency=" + no);
        }

        //	Set Amount
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET ChargeAmt=0 "
                                + "WHERE ChargeAmt IS NULL "
                                + "AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Charge Amount=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET TaxAmt=0 "
                                + "WHERE TaxAmt IS NULL "
                                + "AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Tax Amount=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET WriteOffAmt=0 "
                                + "WHERE WriteOffAmt IS NULL "
                                + "AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("WriteOff Amount=" + no);
        }

        //
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET DiscountAmt=0 "
                                + "WHERE DiscountAmt IS NULL "
                                + "AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Info("Discount Amount=" + no);
        }

        //	Set Date
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET DateTrx=Created "
                                + "WHERE DateTrx IS NULL "
                                + "AND I_isImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Trx Date=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET DateAcct=DateTrx "
                                + "WHERE DateAcct IS NULL "
                                + "AND I_isImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Acct Date=" + no);
        }

        //	Invoice
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_Invoice_ID=(SELECT MAX(C_Invoice_ID) FROM C_Invoice ii"
                                + " WHERE i.InvoiceDocumentNo=ii.DocumentNo AND i.AD_Client_ID=ii.AD_Client_ID) "
                                + "WHERE C_Invoice_ID IS NULL AND InvoiceDocumentNo IS NOT NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set Invoice from DocumentNo=" + no);
        }

        //	BPartner
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_BPartner_ID=(SELECT MAX(C_BPartner_ID) FROM C_BPartner bp"
                                + " WHERE i.BPartnerValue=bp.Value AND i.AD_Client_ID=bp.AD_Client_ID) "
                                + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NOT NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set BP from Value=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_BPartner_ID=(SELECT MAX(C_BPartner_ID) FROM C_Invoice ii"
                                + " WHERE i.C_Invoice_ID=ii.C_Invoice_ID AND i.AD_Client_ID=ii.AD_Client_ID) "
                                + "WHERE C_BPartner_ID IS NULL AND C_Invoice_ID IS NOT NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set BP from Invoice=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=No BPartner,' "
                                + "WHERE C_BPartner_ID IS NULL "
                                + "AND I_IsImported<>? "
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("No BPartner=" + no);
        }

        // Charge - begin - https://adempiere.atlassian.net/browse/ADEMPIERE-170
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_Charge_ID=(SELECT MAX(C_Charge_ID) FROM C_Charge charge"
                                + " WHERE i.ChargeName=charge.Name AND i.AD_Client_ID=charge.AD_Client_ID) "
                                + "WHERE C_Charge_ID IS NULL AND ChargeName IS NOT NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set Charge from Name=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=No Charge,' "
                                + "WHERE C_Charge_ID IS NULL "
                                + " AND I_IsImported<>? "
                                + " AND ChargeName IS NOT NULL "
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("No ChargeName=" + no);
        }
        // Charge - end

        //	Check Payment<->Invoice combination
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'Err=Invalid Payment<->Invoice, ' "
                                + "WHERE I_Payment_ID IN "
                                + "(SELECT I_Payment_ID "
                                + "FROM I_Payment i"
                                + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                + "WHERE i.C_Invoice_ID IS NOT NULL "
                                + " AND p.C_Invoice_ID IS NOT NULL "
                                + " AND p.C_Invoice_ID<>i.C_Invoice_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Payment<->Invoice Mismatch=" + no);
        }

        //	Check Payment<->BPartner combination
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'Err=Invalid Payment<->BPartner, ' "
                                + "WHERE I_Payment_ID IN "
                                + "(SELECT I_Payment_ID "
                                + "FROM I_Payment i"
                                + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                + "WHERE i.C_BPartner_ID IS NOT NULL "
                                + " AND p.C_BPartner_ID IS NOT NULL "
                                + " AND p.C_BPartner_ID<>i.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Payment<->BPartner Mismatch=" + no);
        }

        //	Check Invoice<->BPartner combination
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'Err=Invalid Invoice<->BPartner, ' "
                                + "WHERE I_Payment_ID IN "
                                + "(SELECT I_Payment_ID "
                                + "FROM I_Payment i"
                                + " INNER JOIN C_Invoice v ON (i.C_Invoice_ID=v.C_Invoice_ID) "
                                + "WHERE i.C_BPartner_ID IS NOT NULL "
                                + " AND v.C_BPartner_ID IS NOT NULL "
                                + " AND v.C_BPartner_ID<>i.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Invoice<->BPartner Mismatch=" + no);
        }

        //	Check Invoice.BPartner<->Payment.BPartner combination
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'Err=Invalid Invoice.BPartner<->Payment.BPartner, ' "
                                + "WHERE I_Payment_ID IN "
                                + "(SELECT I_Payment_ID "
                                + "FROM I_Payment i"
                                + " INNER JOIN C_Invoice v ON (i.C_Invoice_ID=v.C_Invoice_ID)"
                                + " INNER JOIN C_Payment p ON (i.C_Payment_ID=p.C_Payment_ID) "
                                + "WHERE p.C_Invoice_ID<>v.C_Invoice_ID"
                                + " AND v.C_BPartner_ID<>p.C_BPartner_ID) ")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("Invoice.BPartner<->Payment.BPartner Mismatch=" + no);
        }

        //	TrxType
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET TrxType='S' "	//	MPayment.TRXTYPE_Sales
                                + "WHERE TrxType IS NULL "
                                + "AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("TrxType Default=" + no);
        }

        //	TenderType
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET TenderType='K' "	//	MPayment.TENDERTYPE_Check
                                + "WHERE TenderType IS NULL "
                                + "AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Info("TenderType Default=" + no);
        }

        //	Document Type
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=i.DocTypeName"
                                + " AND d.DocBaseType IN ('ARR','APP') AND i.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=Invalid DocTypeName, ' "
                                + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid DocTypeName=" + no);
        }

        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported=?, I_ErrorMsg=I_ErrorMsg||'ERR=No DocType, ' "
                                + "WHERE C_DocType_ID IS NULL"
                                + " AND I_IsImported<>?").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("No DocType=" + no);
        }

        //	Set Conversion Type
        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET ConversionTypeValue='S' "
                                + " WHERE C_ConversionType_ID IS NULL AND ConversionTypeValue IS NULL "
                                + " AND I_IsImported=? ").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "N" }, Get_TrxName());
        log.Fine("Set CurrencyType Value to Spot =" + no);

        sql = new StringBuilder("UPDATE I_Payment i "
                                + "SET C_ConversionType_ID=(SELECT c.C_ConversionType_ID FROM C_ConversionType c "
                                + " WHERE c.Value=i.ConversionTypeValue AND c.AD_Client_ID IN (0,i.AD_Client_ID)) "
                                + " WHERE C_ConversionType_ID IS NULL AND ConversionTypeValue IS NOT NULL"
                                + " AND I_IsImported<>? ").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "Y" }, Get_TrxName());
        log.Fine("Set CurrencyType from Value=" + no);

        sql = new StringBuilder("UPDATE I_Payment i "
                                + " SET I_IsImported=?, I_ErrorMsg=COALESCE(I_ErrorMsg,'')	||' ERR=Invalid CurrencyType, ' "
                                + " WHERE (C_ConversionType_ID IS NULL OR C_ConversionType_ID=0) AND ConversionTypeValue IS NOT NULL "
                                + " AND I_IsImported<>? ").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), new object?[] { "E", "Y" }, Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid CurrencyTypeValue=" + no);
        }

        CommitEx();

        //Import Bank Statement
        sql = new StringBuilder("SELECT * FROM I_Payment"
                                + " WHERE I_IsImported='N'"
                                + " ORDER BY C_BankAccount_ID, CheckNo, DateTrx, R_AuthCode");
        var importSql = sql.ToString();

        X_C_BankAccount? account = null;
        var noInsert = 0;
        try
        {
            //	Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_Payment>();
            using (var pstmt = DB.PrepareStatement(importSql, trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_Payment(m_ctx, rs, Get_TrxName()));
                }
            }

            foreach (var imp in imports)
            {
                //	Get the bank account
                if (account is null || account.C_BankAccount_ID != imp.C_BankAccount_ID)
                {
                    account = GetBankAccount(imp.C_BankAccount_ID);
                    log.Info("New Account=" + account.AccountNo);
                }

                //	New Payment
                var payment = new MPayment(m_ctx, 0, Get_TrxName());
                payment.SetAD_Org_ID(imp.AD_Org_ID);
                payment.DocumentNo = imp.DocumentNo;
                payment.PONum = imp.PONum;

                payment.TrxType = imp.TrxType;
                payment.TenderType = imp.TenderType;

                payment.SetC_BankAccount_ID(imp.C_BankAccount_ID);
                payment.SetRoutingNo(imp.RoutingNo);
                payment.SetAccountNo(imp.AccountNo);
                payment.SetCheckNo(imp.CheckNo);
                payment.SetMicr(imp.Micr);

                if (imp.CreditCardType is not null)
                {
                    payment.SetCreditCardType(imp.CreditCardType);
                }

                payment.SetCreditCardNumber(imp.CreditCardNumber);
                if (imp.CreditCardExpMM != 0)
                {
                    payment.SetCreditCardExpMM(imp.CreditCardExpMM);
                }

                if (imp.CreditCardExpYY != 0)
                {
                    payment.SetCreditCardExpYY(imp.CreditCardExpYY);
                }

                payment.SetCreditCardVV(imp.CreditCardVV);
                payment.Set_ValueOfColumn(MPayment.COLUMNNAME_Swipe, imp.Swipe);

                payment.DateAcct = imp.DateAcct;
                payment.DateTrx = imp.DateTrx;
                payment.Description = imp.Get_Value(MPayment.COLUMNNAME_Description)?.ToString();
                //
                payment.C_BPartner_ID = imp.C_BPartner_ID;
                payment.C_Invoice_ID = imp.C_Invoice_ID;
                payment.C_DocType_ID = imp.C_DocType_ID;
                payment.C_Currency_ID = imp.C_Currency_ID;
                payment.C_ConversionType_ID = imp.Get_ValueAsInt(imp.GetColumnIndex(MPayment.COLUMNNAME_C_ConversionType_ID));
                payment.C_Charge_ID = imp.C_Charge_ID;
                payment.ChargeAmt = imp.ChargeAmt;
                payment.SetTaxAmt(imp.TaxAmt);

                payment.SetPayAmt(imp.PayAmt);
                payment.SetWriteOffAmt(imp.WriteOffAmt);
                payment.SetDiscountAmt(imp.DiscountAmt);
                payment.SetWriteOffAmt(imp.WriteOffAmt);

                //	Copy statement line reference data
                payment.A_City = imp.A_City;
                payment.A_Country = imp.A_Country;
                payment.A_EMail = imp.A_EMail;
                payment.A_Ident_DL = imp.A_Ident_DL;
                payment.A_Ident_SSN = imp.A_Ident_SSN;
                payment.A_Name = imp.A_Name;
                payment.A_State = imp.A_State;
                payment.A_Street = imp.A_Street;
                payment.A_Zip = imp.A_Zip;
                payment.SetR_AuthCode(imp.R_AuthCode);
                payment.SetR_Info(imp.R_Info);
                payment.SetR_PnRef(imp.R_PnRef);
                payment.SetR_RespMsg(imp.R_RespMsg);
                payment.SetR_Result(imp.R_Result);
                payment.Orig_TrxID = imp.Orig_TrxID;
                payment.VoiceAuthCode = imp.VoiceAuthCode;

                //	Save payment
                if (payment.Save())
                {
                    imp.C_Payment_ID = payment.C_Payment_ID;
                    imp.I_IsImported = "Y";
                    imp.Processed = "Y";
                    imp.SaveEx();
                    noInsert++;

                    if (m_docAction is not null && m_docAction.Length > 0)
                    {
                        payment.SetDocAction(m_docAction);
                        payment.ProcessIt(m_docAction);
                        payment.SaveEx();
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, importSql, e);
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_Payment "
                                + "SET I_IsImported='N', Updated=SysDate "
                                + "WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        //
        AddLog(0, null, noInsert, "@C_Payment_ID@: @Inserted@");
        return "";
    }   //	doIt

    /// <summary>
    /// Reads the bank account with the semantics of <c>MBankAccount.get(ctx, C_BankAccount_ID)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for the absent <c>MBankAccount</c>: the same <c>C_BankAccount</c> row is loaded as a generated
    /// <see cref="X_C_BankAccount"/>. Java's cache is not reproduced; a missing record yields id 0 either way.
    /// </remarks>
    /// <param name="c_BankAccount_ID">Bank account ID.</param>
    /// <returns>The bank account row.</returns>
    private X_C_BankAccount GetBankAccount(int c_BankAccount_ID)
        => new(m_ctx, c_BankAccount_ID, trxName: null);
}   //	ImportPayment
