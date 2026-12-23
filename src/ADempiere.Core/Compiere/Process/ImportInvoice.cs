using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Invoice from I_Invoice.
/// Port of <c>org.compiere.process.ImportInvoice</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>PreparedStatement</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>Env.ZERO</c> → <c>0m</c>; <c>SQLException</c> catch →
/// <see cref="Exception"/> (no checked exceptions).
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>MInvoice</c>/<c>MInvoiceLine</c> → <see cref="X_C_Invoice"/>/<see cref="X_C_InvoiceLine"/>. The defaults of
/// the Java constructors <c>MInvoice(ctx, 0, trxName)</c> and <c>MInvoiceLine(MInvoice)</c> are reproduced in
/// <see cref="NewInvoice"/> and <see cref="NewInvoiceLine"/>. Generated columns that Java's model exposes with a setter
/// but the generated C# class emits getter-only (<c>C_Invoice_ID</c>, <c>DocumentNo</c>, <c>IsSOTrx</c>,
/// <c>IsApproved</c>, <c>IsPrinted</c>, <c>IsTransferred</c>, <c>IsPayScheduleValid</c>, <c>Processed</c>,
/// <c>TotalLines</c>, <c>GrandTotal</c>, <c>PriceActual</c>) are written with
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; the setter the Java generated class has is a
/// <c>set_Value</c>, so the same row value is written.</item>
/// <item><c>MBPartner</c>/<c>MBPartnerLocation</c> → <see cref="X_C_BPartner"/>/<see cref="X_C_BPartner_Location"/>.
/// <c>MBPartner.get(ctx, Value)</c> is the same query (<c>Value=? AND AD_Client_ID=?</c>);
/// <c>MBPartner.getLocations(true)</c> is the same query (<c>C_BPartner_ID=? AND IsActive='Y'</c>, ordered by
/// <c>C_BPartner_Location_ID</c>); the defaults of <c>new MBPartnerLocation(bp)</c> are reproduced in
/// <see cref="NewPartnerLocation"/>.</item>
/// <item><c>MBPartner.getContacts(true)</c> → <see cref="MUser.GetOfBPartner(IDictionary{string, object}, int, string)"/>
/// (<c>MUser</c> is on disk); <c>new MUser(bp)</c> is the ported <see cref="MUser"/> constructor.</item>
/// <item><c>ModelValidationEngine.get().fireImportValidate(...)</c> (after validate, before/after invoice and line) is
/// omitted everywhere: the engine is not ported (see <c>ModelValidator</c>).</item>
/// <item><c>MInvoiceLine.setPrice()</c> (price-list price via <c>MProductPricing</c>), <c>setTax()</c> (via
/// <c>Tax.get</c>) and <c>setTaxAmt()</c> are not reproduced: <c>MProductPricing</c>, <c>Tax</c> and <c>MPriceList</c>
/// are not on disk. The imported <c>PriceActual</c>/<c>TaxAmt</c>/<c>C_Tax_ID</c> are written as Java writes them; when
/// the import has none, the line keeps the empty values (Java would derive them from the price list and the default
/// tax).</item>
/// <item><c>MInvoice.processIt(m_docAction)</c> is not reproduced: <c>MInvoice</c> is the <c>DocAction</c>
/// implementation and is absent, and <see cref="DocumentEngine"/> needs a <c>DocAction</c> document (a generated
/// <see cref="X_C_Invoice"/> row is a plain <see cref="PO"/>). The requested action is stored in the
/// <c>DocAction</c> column (through <see cref="DocActionColumn"/>), so it is not silently lost, but no document status
/// workflow is executed.</item>
/// <item>Java keeps the <c>ResultSet</c> open while saving records; ADO.NET allows a single active reader per
/// connection, so the <c>I_Invoice</c> rows are materialized first and then processed in the same order.</item>
/// <item>Java's <c>((BigDecimal)para[i].getParameter()).intValue()</c> → <c>GetParameterAsInt()</c>;
/// <c>"Y".equals(para[i].getParameter())</c> → <c>GetParameterAsString() == "Y"</c>, as in the ported
/// <c>ImportBPartner</c>/<c>ImportProduct</c>.</item>
/// <item>Java creates the new partner with <c>new MBPartner(getCtx(), -1, trxName)</c> (a negative ID marks an unsaved
/// record); the port creates <c>new X_C_BPartner(GetCtx(), 0, trxName)</c>, which has the same effect.</item>
/// </list>
/// </para>
/// </remarks>
public class ImportInvoice : SvrProcess, ImportProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Organization to be imported to.</summary>
    private int m_AD_Org_ID;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    /// <summary>Document Action.</summary>
    private string? m_docAction = DocAction.ACTION_Prepare;

    /// <summary>Effective.</summary>
    private DateTime? m_DateValue;

    /// <summary>The payment rule "On Credit" (Java's <c>MInvoice.PAYMENTRULE_OnCredit</c>).</summary>
    private const string PaymentRuleOnCredit = "P";

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "AD_Org_ID")
            {
                m_AD_Org_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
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

        m_DateValue ??= DateTime.Now;
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>clear Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + m_AD_Client_ID;

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_Invoice "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(m_AD_Client_ID).Append("),"
                                + " AD_Org_ID = COALESCE (AD_Org_ID,").Append(m_AD_Org_ID).Append("),"
                                + " IsActive = COALESCE (IsActive, 'Y'),"
                                + " Created = COALESCE (Created, SysDate),"
                                + " CreatedBy = COALESCE (CreatedBy, 0),"
                                + " Updated = COALESCE (Updated, SysDate),"
                                + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                                + " I_ErrorMsg = ' ',"
                                + " I_IsImported = 'N' "
                                + "WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Reset=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0"
                                + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Org=" + no);
        }

        //	Document Type - PO - SO
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                + " AND d.DocBaseType IN ('API','APC') AND o.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND IsSOTrx='N' AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set PO DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                + " AND d.DocBaseType IN ('ARI','ARC') AND o.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND IsSOTrx='Y' AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set SO DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                + " AND d.DocBaseType IN ('API','ARI','APC','ARC') AND o.AD_Client_ID=d.AD_Client_ID) "
                                //+ "WHERE C_DocType_ID IS NULL AND IsSOTrx IS NULL AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").append (clientCheck);
                                + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid DocTypeName, ' "
                                + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid DocTypeName=" + no);
        }

        //	DocType Default
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault='Y'"
                                + " AND d.DocBaseType='API' AND o.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND IsSOTrx='N' AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set PO Default DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault='Y'"
                                + " AND d.DocBaseType='ARI' AND o.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND IsSOTrx='Y' AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set SO Default DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault='Y'"
                                + " AND d.DocBaseType IN('ARI','API') AND o.AD_Client_ID=d.AD_Client_ID) "
                                + "WHERE C_DocType_ID IS NULL AND IsSOTrx IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("Set Default DocType=" + no);
        }

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No DocType, ' "
                                + "WHERE C_DocType_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No DocType=" + no);
        }

        //	Set IsSOTrx
        sql = new StringBuilder("UPDATE I_Invoice o SET IsSOTrx='Y' "
                                + "WHERE EXISTS (SELECT * FROM C_DocType d WHERE o.C_DocType_ID=d.C_DocType_ID AND d.DocBaseType='ARI' AND o.AD_Client_ID=d.AD_Client_ID)"
                                + " AND C_DocType_ID IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsSOTrx=Y=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o SET IsSOTrx='N' "
                                + "WHERE EXISTS (SELECT * FROM C_DocType d WHERE o.C_DocType_ID=d.C_DocType_ID AND d.DocBaseType='API' AND o.AD_Client_ID=d.AD_Client_ID)"
                                + " AND C_DocType_ID IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsSOTrx=N=" + no);

        //	Sales Representative
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET SalesRep_ID=(SELECT u.AD_User_ID FROM AD_User u WHERE u.Name=o.SalesRep_Name"
                                + " AND o.AD_Client_ID=u.AD_Client_ID) "
                                + "WHERE SalesRep_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Sales Representative=" + no);

        //	Price List
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_PriceList_ID=(SELECT M_PriceList_ID FROM M_PriceList p WHERE p.Name=o.PriceListName"
                                + " AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_PriceList_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PriceList=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p WHERE p.IsDefault='Y'"
                                + " AND p.C_Currency_ID=o.C_Currency_ID AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_PriceList_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Default Currency PriceList=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p WHERE p.IsDefault='Y'"
                                + " AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_PriceList_ID IS NULL AND C_Currency_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Default PriceList=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p "
                                + " WHERE p.C_Currency_ID=o.C_Currency_ID AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_PriceList_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Currency PriceList=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p "
                                + " WHERE p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_PriceList_ID IS NULL AND C_Currency_ID IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PriceList=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No PriceList, ' "
                                + "WHERE M_PriceList_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No PriceList=" + no);
        }

        //	Payment Term
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_PaymentTerm_ID=(SELECT C_PaymentTerm_ID FROM C_PaymentTerm p"
                                + " WHERE o.PaymentTermValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE C_PaymentTerm_ID IS NULL AND PaymentTermValue IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set PaymentTerm=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_PaymentTerm_ID=(SELECT MAX(C_PaymentTerm_ID) FROM C_PaymentTerm p"
                                + " WHERE p.IsDefault='Y' AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE C_PaymentTerm_ID IS NULL AND o.PaymentTermValue IS NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Default PaymentTerm=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No PaymentTerm, ' "
                                + "WHERE C_PaymentTerm_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No PaymentTerm=" + no);
        }

        // globalqss - Add project and activity
        //	Project
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_Project_ID=(SELECT C_Project_ID FROM C_Project p"
                                + " WHERE o.ProjectValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE C_Project_ID IS NULL AND ProjectValue IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Project=" + no);

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Project, ' "
                                + "WHERE C_Project_ID IS NULL AND (ProjectValue IS NOT NULL)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Project=" + no);
        }

        //	Activity
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_Activity_ID=(SELECT C_Activity_ID FROM C_Activity p"
                                + " WHERE o.ActivityValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE C_Activity_ID IS NULL AND ActivityValue IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Activity=" + no);

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Activity, ' "
                                + "WHERE C_Activity_ID IS NULL AND (ActivityValue IS NOT NULL)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Activity=" + no);
        }

        // globalqss - add charge
        //	Charge
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_Charge_ID=(SELECT C_Charge_ID FROM C_Charge p"
                                + " WHERE o.ChargeName=p.Name AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE C_Charge_ID IS NULL AND ChargeName IS NOT NULL AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Charge=" + no);

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Charge, ' "
                                + "WHERE C_Charge_ID IS NULL AND (ChargeName IS NOT NULL)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Charge=" + no);
        }
        //

        //	BP from EMail
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET (C_BPartner_ID,AD_User_ID)=(SELECT C_BPartner_ID,AD_User_ID FROM AD_User u"
                                + " WHERE o.EMail=u.EMail AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL) "
                                + "WHERE C_BPartner_ID IS NULL AND EMail IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set BP from EMail=" + no);

        //	BP from ContactName
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET (C_BPartner_ID,AD_User_ID)=(SELECT C_BPartner_ID,AD_User_ID FROM AD_User u"
                                + " WHERE o.ContactName=u.Name AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL) "
                                + "WHERE C_BPartner_ID IS NULL AND ContactName IS NOT NULL"
                                + " AND EXISTS (SELECT Name FROM AD_User u WHERE o.ContactName=u.Name AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL GROUP BY Name HAVING COUNT(*)=1)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set BP from ContactName=" + no);

        //	BP from Value
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_BPartner_ID=(SELECT MAX(C_BPartner_ID) FROM C_BPartner bp"
                                + " WHERE o.BPartnerValue=bp.Value AND o.AD_Client_ID=bp.AD_Client_ID) "
                                + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set BP from Value=" + no);

        //	Default BP
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_BPartner_ID=(SELECT C_BPartnerCashTrx_ID FROM AD_ClientInfo c"
                                + " WHERE o.AD_Client_ID=c.AD_Client_ID) "
                                + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NULL AND Name IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Default BP=" + no);

        //	Existing Location ? Exact Match
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_BPartner_Location_ID=(SELECT C_BPartner_Location_ID"
                                + " FROM C_BPartner_Location bpl INNER JOIN C_Location l ON (bpl.C_Location_ID=l.C_Location_ID)"
                                + " WHERE o.C_BPartner_ID=bpl.C_BPartner_ID AND bpl.AD_Client_ID=o.AD_Client_ID"
                                + " AND DUMP(o.Address1)=DUMP(l.Address1) AND DUMP(o.Address2)=DUMP(l.Address2)"
                                + " AND DUMP(o.City)=DUMP(l.City) AND DUMP(o.Postal)=DUMP(l.Postal)"
                                + " AND o.C_Region_ID=l.C_Region_ID AND o.C_Country_ID=l.C_Country_ID) "
                                + "WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL"
                                + " AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Found Location=" + no);

        //	Set Location from BPartner
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_BPartner_Location_ID=(SELECT MAX(C_BPartner_Location_ID) FROM C_BPartner_Location l"
                                + " WHERE l.C_BPartner_ID=o.C_BPartner_ID AND o.AD_Client_ID=l.AD_Client_ID"
                                + " AND ((l.IsBillTo='Y' AND o.IsSOTrx='Y') OR o.IsSOTrx='N')"
                                + ") "
                                + "WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set BP Location from BP=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No BP Location, ' "
                                + "WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No BP Location=" + no);
        }

        //	Set Country
        /**
        sql = new StringBuffer ("UPDATE I_Invoice o "
                + "SET CountryCode=(SELECT MAX(CountryCode) FROM C_Country c WHERE c.IsDefault='Y'"
                + " AND c.AD_Client_ID IN (0, o.AD_Client_ID)) "
                + "WHERE C_BPartner_ID IS NULL AND CountryCode IS NULL AND C_Country_ID IS NULL"
                + " AND I_IsImported<>'Y'").append (clientCheck);
        no = DB.executeUpdate(sql.toString(), get_TrxName());
        log.fine("Set Country Default=" + no);
        **/
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_Country_ID=(SELECT C_Country_ID FROM C_Country c"
                                + " WHERE o.CountryCode=c.CountryCode AND c.AD_Client_ID IN (0, o.AD_Client_ID)) "
                                + "WHERE C_BPartner_ID IS NULL AND C_Country_ID IS NULL AND CountryCode IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Country=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Country, ' "
                                + "WHERE C_BPartner_ID IS NULL AND C_Country_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Country=" + no);
        }

        //	Set Region
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "Set RegionName=(SELECT MAX(Name) FROM C_Region r"
                                + " WHERE r.IsDefault='Y' AND r.C_Country_ID=o.C_Country_ID"
                                + " AND r.AD_Client_ID IN (0, o.AD_Client_ID)) "
                                + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL AND RegionName IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Region Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "Set C_Region_ID=(SELECT C_Region_ID FROM C_Region r"
                                + " WHERE r.Name=o.RegionName AND r.C_Country_ID=o.C_Country_ID"
                                + " AND r.AD_Client_ID IN (0, o.AD_Client_ID)) "
                                + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL AND RegionName IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Region=" + no);
        //
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Region, ' "
                                + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL "
                                + " AND EXISTS (SELECT * FROM C_Country c"
                                + " WHERE c.C_Country_ID=o.C_Country_ID AND c.HasRegion='Y')"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Region=" + no);
        }

        //	Product
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                + " WHERE o.ProductValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_Product_ID IS NULL AND ProductValue IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Product from Value=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                + " WHERE o.UPC=p.UPC AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_Product_ID IS NULL AND UPC IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Product from UPC=" + no);

        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                + " WHERE o.SKU=p.SKU AND o.AD_Client_ID=p.AD_Client_ID) "
                                + "WHERE M_Product_ID IS NULL AND SKU IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Product fom SKU=" + no);

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Product, ' "
                                + "WHERE M_Product_ID IS NULL AND (ProductValue IS NOT NULL OR UPC IS NOT NULL OR SKU IS NOT NULL)"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Product=" + no);
        }

        // globalqss - charge and product are exclusive
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Product and Charge, ' "
                                + "WHERE M_Product_ID IS NOT NULL AND C_Charge_ID IS NOT NULL "
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Product and Charge exclusive=" + no);
        }

        //	Tax
        sql = new StringBuilder("UPDATE I_Invoice o "
                                + "SET C_Tax_ID=(SELECT MAX(C_Tax_ID) FROM C_Tax t"
                                + " WHERE o.TaxIndicator=t.TaxIndicator AND o.AD_Client_ID=t.AD_Client_ID) "
                                + "WHERE C_Tax_ID IS NULL AND TaxIndicator IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Tax=" + no);

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Tax, ' "
                                + "WHERE C_Tax_ID IS NULL AND TaxIndicator IS NOT NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Tax=" + no);
        }

        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_AFTER_VALIDATE);
        //	omitted: the validation engine is not ported.
        CommitEx();

        //	-- New BPartner ---------------------------------------------------

        //	Go through Invoice Records w/o C_BPartner_ID
        sql = new StringBuilder("SELECT * FROM I_Invoice "
                                + "WHERE I_IsImported='N' AND C_BPartner_ID IS NULL").Append(clientCheck);
        try
        {
            // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_Invoice>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_Invoice(GetCtx(), rs, Get_TrxName()));
                }
            }

            foreach (var imp in imports)
            {
                if (imp.BPartnerValue is null)
                {
                    if (imp.EMail is not null)
                    {
                        imp.BPartnerValue = imp.EMail;
                    }
                    else if (imp.Name is not null)
                    {
                        imp.BPartnerValue = imp.Name;
                    }
                    else
                    {
                        continue;
                    }
                }

                if (imp.Name is null)
                {
                    if (imp.ContactName is not null)
                    {
                        imp.Name = imp.ContactName;
                    }
                    else
                    {
                        imp.Name = imp.BPartnerValue;
                    }
                }

                //	BPartner
                var bp = GetBusinessPartner(imp.BPartnerValue);
                if (bp is null)
                {
                    bp = new X_C_BPartner(GetCtx(), 0, Get_TrxName());
                    bp.SetClientOrg(imp.AD_Client_ID, imp.AD_Org_ID);
                    bp.Value = imp.BPartnerValue;
                    bp.Name = imp.Name;
                    if (!bp.Save())
                    {
                        continue;
                    }
                }

                imp.C_BPartner_ID = bp.C_BPartner_ID;

                //	BP Location
                X_C_BPartner_Location? bpl = null;
                var bpls = GetPartnerLocations(bp.C_BPartner_ID, Get_TrxName());
                for (var i = 0; bpl is null && i < bpls.Count; i++)
                {
                    if (imp.C_BPartner_Location_ID == bpls[i].C_BPartner_Location_ID)
                    {
                        bpl = bpls[i];
                    }
                    //	Same Location ID
                    else if (imp.C_Location_ID == bpls[i].C_Location_ID)
                    {
                        bpl = bpls[i];
                    }
                    //	Same Location Info
                    else if (imp.C_Location_ID == 0)
                    {
                        var loc = new MLocation(GetCtx(), bpls[i].C_Location_ID, Get_TrxName());
                        if (loc.Equals(imp.C_Country_ID, imp.C_Region_ID,
                                imp.Postal, "", imp.City,
                                imp.Address1, imp.Address2))
                        {
                            bpl = bpls[i];
                        }
                    }
                }

                if (bpl is null)
                {
                    //	New Location
                    var loc = new MLocation(GetCtx(), 0, Get_TrxName());
                    loc.Address1 = imp.Address1;
                    loc.Address2 = imp.Address2;
                    loc.City = imp.City;
                    loc.Postal = imp.Postal;
                    if (imp.C_Region_ID != 0)
                    {
                        loc.SetC_Region_ID(imp.C_Region_ID);
                    }

                    loc.SetC_Country_ID(imp.C_Country_ID);
                    if (!loc.Save())
                    {
                        continue;
                    }
                    //
                    bpl = NewPartnerLocation(bp, Get_TrxName());
                    bpl.C_Location_ID = imp.C_Location_ID > 0 ? imp.C_Location_ID : loc.C_Location_ID;
                    if (!bpl.Save())
                    {
                        continue;
                    }
                }

                imp.C_Location_ID = bpl.C_Location_ID;
                imp.C_BPartner_Location_ID = bpl.C_BPartner_Location_ID;

                //	User/Contact
                if (imp.ContactName is not null
                    || imp.EMail is not null
                    || imp.Phone is not null)
                {
                    var users = MUser.GetOfBPartner(GetCtx(), bp.C_BPartner_ID, Get_TrxName());
                    MUser? user = null;
                    for (var i = 0; user is null && i < users.Length; i++)
                    {
                        var name = users[i].Name;
                        if (string.Equals(name, imp.ContactName, StringComparison.Ordinal)
                            || string.Equals(name, imp.Name, StringComparison.Ordinal))
                        {
                            user = users[i];
                            imp.AD_User_ID = user.AD_User_ID;
                        }
                    }

                    if (user is null)
                    {
                        user = new MUser(bp);
                        if (imp.ContactName is null)
                        {
                            user.Name = imp.Name;
                        }
                        else
                        {
                            user.Name = imp.ContactName;
                        }

                        user.SetEMail(imp.EMail);
                        user.Phone = imp.Phone;
                        if (user.Save())
                        {
                            imp.AD_User_ID = user.AD_User_ID;
                        }
                    }
                }

                imp.Save();
            }   //	for all new BPartners
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "CreateBP", e);
        }

        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No BPartner, ' "
                                + "WHERE C_BPartner_ID IS NULL"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No BPartner=" + no);
        }

        CommitEx();

        //	-- New Invoices -----------------------------------------------------

        var noInsert = 0;
        var noInsertLine = 0;

        //	Go through Invoice Records w/o
        sql = new StringBuilder("SELECT * FROM I_Invoice "
                                + "WHERE I_IsImported='N'").Append(clientCheck)
            .Append(" ORDER BY C_BPartner_ID, C_BPartner_Location_ID, I_Invoice_ID");
        try
        {
            // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_Invoice>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_Invoice(GetCtx(), rs, null));
                }
            }

            //	Group Change
            var oldC_BPartner_ID = 0;
            var oldC_BPartner_Location_ID = 0;
            var oldDocumentNo = "";
            //
            X_C_Invoice? invoice = null;
            var lineNo = 0;
            foreach (var imp in imports)
            {
                var cmpDocumentNo = imp.DocumentNo ?? "";
                //	New Invoice
                if (oldC_BPartner_ID != imp.C_BPartner_ID
                    || oldC_BPartner_Location_ID != imp.C_BPartner_Location_ID
                    || !string.Equals(oldDocumentNo, cmpDocumentNo, StringComparison.Ordinal))
                {
                    if (invoice is not null)
                    {
                        //	Gap: invoice.processIt(m_docAction) is not reproduced; see the type remarks.
                        DocActionColumn(invoice, m_docAction);
                        invoice.SaveEx();
                    }

                    //	Group Change
                    oldC_BPartner_ID = imp.C_BPartner_ID;
                    oldC_BPartner_Location_ID = imp.C_BPartner_Location_ID;
                    oldDocumentNo = imp.DocumentNo ?? "";
                    //
                    invoice = NewInvoice(null);
                    invoice.SetClientOrg(imp.AD_Client_ID, imp.AD_Org_ID);
                    invoice.C_DocTypeTarget_ID = imp.C_DocType_ID;
                    invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsSOTrx, imp.IsSOTrx == "Y" ? "Y" : "N");
                    if (imp.DocumentNo is not null)
                    {
                        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_DocumentNo, imp.DocumentNo);
                    }
                    //
                    invoice.C_BPartner_ID = imp.C_BPartner_ID;
                    invoice.C_BPartner_Location_ID = imp.C_BPartner_Location_ID;
                    if (imp.AD_User_ID != 0)
                    {
                        invoice.AD_User_ID = imp.AD_User_ID;
                    }
                    //
                    if (imp.Description is not null)
                    {
                        invoice.Description = imp.Description;
                    }

                    invoice.C_PaymentTerm_ID = imp.C_PaymentTerm_ID;
                    invoice.M_PriceList_ID = imp.M_PriceList_ID;
                    //	SalesRep from Import or the person running the import
                    if (imp.SalesRep_ID != 0)
                    {
                        invoice.SalesRep_ID = imp.SalesRep_ID;
                    }

                    if (invoice.SalesRep_ID == 0)
                    {
                        invoice.SalesRep_ID = GetAD_User_ID();
                    }
                    //
                    if (imp.AD_OrgTrx_ID != 0)
                    {
                        invoice.AD_OrgTrx_ID = imp.AD_OrgTrx_ID;
                    }

                    if (imp.C_Activity_ID != 0)
                    {
                        invoice.C_Activity_ID = imp.C_Activity_ID;
                    }

                    if (imp.C_Campaign_ID != 0)
                    {
                        invoice.C_Campaign_ID = imp.C_Campaign_ID;
                    }

                    if (imp.C_Project_ID != 0)
                    {
                        invoice.C_Project_ID = imp.C_Project_ID;
                    }
                    //
                    if (imp.DateInvoiced is not null)
                    {
                        invoice.DateInvoiced = imp.DateInvoiced;
                    }

                    if (imp.DateAcct is not null)
                    {
                        invoice.DateAcct = imp.DateAcct;
                    }

                    //ADEMPIERE-84
                    if (imp.InvoiceCollectionType is not null)
                    {
                        invoice.InvoiceCollectionType = imp.InvoiceCollectionType;
                    }

                    if (imp.DunningGrace is not null)
                    {
                        invoice.DunningGrace = imp.DunningGrace;
                    }

                    if (imp.C_DunningLevel_ID != 0)
                    {
                        invoice.C_DunningLevel_ID = imp.C_DunningLevel_ID;
                    }
                    //
                    //Import Validation Before Invoice
                    //	ModelValidationEngine.get().fireImportValidate(this, imp, invoice, ImportValidator.TIMING_BEFORE_IMPORT);
                    //	omitted: the validation engine is not ported.
                    invoice.SaveEx();
                    noInsert++;
                    lineNo = 10;
                }

                imp.C_Invoice_ID = invoice!.C_Invoice_ID;
                //Import Validation After Invoice
                //	ModelValidationEngine.get().fireImportValidate(this, imp, invoice, ImportValidator.TIMING_AFTER_IMPORT);
                //	omitted: the validation engine is not ported.
                //	New InvoiceLine
                var line = NewInvoiceLine(invoice!);
                if (imp.LineDescription is not null)
                {
                    line.Description = imp.LineDescription;
                }

                line.Line = lineNo;
                lineNo += 10;
                if (imp.M_Product_ID != 0)
                {
                    SetLineProduct(line, imp.M_Product_ID);
                }

                // globalqss - import invoice with charges
                if (imp.C_Charge_ID != 0)
                {
                    line.C_Charge_ID = imp.C_Charge_ID;
                }

                // globalqss - [2855673] - assign dimensions to lines also in case they're different
                if (imp.C_Activity_ID != 0)
                {
                    line.C_Activity_ID = imp.C_Activity_ID;
                }

                if (imp.C_Campaign_ID != 0)
                {
                    line.C_Campaign_ID = imp.C_Campaign_ID;
                }

                if (imp.C_Project_ID != 0)
                {
                    line.C_Project_ID = imp.C_Project_ID;
                }
                //
                SetLineQty(line, imp.QtyOrdered);
                //	Gap: line.setPrice() (price-list price) is not reproduced; see the type remarks.
                var price = imp.PriceActual;
                if (price is decimal priceValue && priceValue != 0m)
                {
                    SetLinePrice(line, priceValue);
                }

                if (imp.C_Tax_ID != 0)
                {
                    line.C_Tax_ID = imp.C_Tax_ID;
                }
                else
                {
                    //	Gap: line.setTax() is not reproduced; see the type remarks.
                    imp.C_Tax_ID = line.C_Tax_ID;
                }

                var taxAmt = imp.TaxAmt;
                if (taxAmt is decimal taxAmtValue && taxAmtValue != 0m)
                {
                    line.TaxAmt = taxAmtValue;
                }

                //Import Validation Before Invoice Line
                //	ModelValidationEngine.get().fireImportValidate(this, imp, line, ImportValidator.TIMING_BEFORE_IMPORT);
                //	omitted: the validation engine is not ported.
                line.SaveEx();
                //Import Validation After Invoice Line
                //	ModelValidationEngine.get().fireImportValidate(this, imp, line, ImportValidator.TIMING_AFTER_IMPORT);
                //	omitted: the validation engine is not ported.
                //
                imp.C_InvoiceLine_ID = line.C_InvoiceLine_ID;
                imp.I_IsImported = "Y";
                imp.Processed = "Y";
                //
                if (imp.Save())
                {
                    noInsertLine++;
                }
            }

            if (invoice is not null)
            {
                //	Gap: invoice.processIt(m_docAction) is not reproduced; see the type remarks.
                DocActionColumn(invoice, m_docAction);
                invoice.SaveEx();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "CreateInvoice", e);
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_Invoice "
                                + "SET I_IsImported='N', Updated=SysDate "
                                + "WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        //
        AddLog(0, null, noInsert, "@C_Invoice_ID@: @Inserted@");
        AddLog(0, null, noInsertLine, "@C_InvoiceLine_ID@: @Inserted@");
        return "";
    }   //	doIt

    /// <summary>
    /// Creates a new invoice with the defaults of <c>MInvoice(ctx, 0, trxName)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MInvoice(getCtx(), 0, trxName)</c>: <c>MInvoice</c> is not on disk, so the row is a
    /// generated <see cref="X_C_Invoice"/> and the constructor defaults are written here. Columns the generated class
    /// emits getter-only are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.
    /// </remarks>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The new invoice, unsaved.</returns>
    private X_C_Invoice NewInvoice(string? trxName)
    {
        var invoice = new X_C_Invoice(GetCtx(), 0, trxName);
        invoice.DocStatus = DocAction.STATUS_Drafted;   //	Draft
        invoice.DocAction = DocAction.ACTION_Complete;
        //
        invoice.PaymentRule = PaymentRuleOnCredit;      //	Payment Terms

        var now = DateTime.Now;
        invoice.DateInvoiced = now;
        invoice.DateAcct = now;
        //
        invoice.ChargeAmt = 0m;
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_TotalLines, 0m);
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_GrandTotal, 0m);
        //
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsSOTrx, "Y");
        invoice.IsTaxIncluded = "N";
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsApproved, "N");
        invoice.IsDiscountPrinted = "N";
        invoice.IsPaid = "N";
        invoice.SendEMail = "N";
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsPrinted, "N");
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsTransferred, "N");
        invoice.IsSelfService = "N";
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_IsPayScheduleValid, "N");
        invoice.IsInDispute = "N";
        invoice.Posted = "N";
        invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_Processed, "N");
        invoice.Processing = "N";
        return invoice;
    }

    /// <summary>
    /// Creates a new invoice line with the defaults of <c>MInvoiceLine(MInvoice)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MInvoiceLine(invoice)</c>: <c>MInvoiceLine</c> is not on disk, so the row is a generated
    /// <see cref="X_C_InvoiceLine"/>. The Java constructor sets client/org, <c>C_Invoice_ID</c> and caches the price
    /// list, business partner, invoice date and SO flag used by <c>setPrice</c>/<c>setTax</c>; those cached values are
    /// not needed because those two methods are not reproduced (see the type remarks). <c>C_Invoice_ID</c> is
    /// getter-only in the generated class, hence <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.
    /// </remarks>
    /// <param name="invoice">Parent invoice.</param>
    /// <returns>The new invoice line, unsaved.</returns>
    private X_C_InvoiceLine NewInvoiceLine(X_C_Invoice invoice)
    {
        var line = new X_C_InvoiceLine(GetCtx(), 0, invoice.Get_TrxName());
        line.SetClientOrg(invoice.GetAD_Client_ID(), invoice.GetAD_Org_ID());
        line.Set_ValueOfColumn(X_C_InvoiceLine.COLUMNNAME_C_Invoice_ID, invoice.C_Invoice_ID);
        return line;
    }

    /// <summary>
    /// Sets the product (and product UOM) of an invoice line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MInvoiceLine.setM_Product_ID(int, true)</c> / <c>setProduct(MProduct)</c>: the product ID is
    /// written, <c>C_UOM_ID</c> is read from <c>M_Product</c> (generic read; <c>C_UOM_ID</c> is getter-only in the
    /// generated class) and <c>M_AttributeSetInstance_ID</c> is reset to 0, exactly as Java's <c>setProduct</c> does.
    /// </remarks>
    /// <param name="line">Invoice line.</param>
    /// <param name="m_Product_ID">Product.</param>
    private void SetLineProduct(X_C_InvoiceLine line, int m_Product_ID)
    {
        line.M_Product_ID = m_Product_ID;
        var uomId = DB.GetSQLValueEx(line.Get_TrxName(), "SELECT C_UOM_ID FROM M_Product WHERE M_Product_ID=?", m_Product_ID);
        if (uomId > 0)
        {
            line.Set_ValueOfColumn(X_C_InvoiceLine.COLUMNNAME_C_UOM_ID, uomId);
        }

        line.M_AttributeSetInstance_ID = 0;
    }

    /// <summary>
    /// Sets the quantity of an invoice line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MInvoiceLine.setQty(BigDecimal)</c> (which sets <c>QtyEntered</c> then
    /// <c>QtyInvoiced</c>): the UOM precision rounding of <c>setQtyEntered</c>/<c>setQtyInvoiced</c> needs
    /// <c>MUOM</c>/<c>MProduct</c> precision and is not reproduced, so the imported quantity is written unscaled.
    /// </remarks>
    /// <param name="line">Invoice line.</param>
    /// <param name="qty">Quantity.</param>
    private static void SetLineQty(X_C_InvoiceLine line, decimal? qty)
    {
        line.QtyEntered = qty;
        line.QtyInvoiced = line.QtyEntered;
    }

    /// <summary>
    /// Sets the price of an invoice line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MInvoiceLine.setPrice(BigDecimal)</c> (which sets <c>PriceEntered</c> then
    /// <c>PriceActual</c>); <c>PriceActual</c> is getter-only in the generated class.
    /// </remarks>
    /// <param name="line">Invoice line.</param>
    /// <param name="price">Price.</param>
    private static void SetLinePrice(X_C_InvoiceLine line, decimal price)
    {
        line.PriceEntered = price;
        line.Set_ValueOfColumn(X_C_InvoiceLine.COLUMNNAME_PriceActual, price);
    }

    /// <summary>
    /// Stores the requested document action on the invoice.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MInvoice.processIt(m_docAction)</c>: <c>MInvoice</c> is the <c>DocAction</c> implementation
    /// and is not on disk, and <see cref="DocumentEngine"/> cannot drive a generated <see cref="X_C_Invoice"/> row, so
    /// the action is stored in the <c>DocAction</c> column instead of being executed.
    /// </remarks>
    /// <param name="invoice">Invoice.</param>
    /// <param name="docAction">Document action.</param>
    private void DocActionColumn(X_C_Invoice invoice, string? docAction)
    {
        if (!global::Compiere.Util.Util.IsEmpty(docAction))
        {
            invoice.Set_ValueOfColumn(X_C_Invoice.COLUMNNAME_DocAction, docAction);
        }
    }

    /// <summary>
    /// Reads the business partner with the where clause of <c>MBPartner.get(ctx, Value)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MBPartner.get(getCtx(), value)</c>: <c>MBPartner</c> is not on disk; the same query is
    /// executed and returned as a generated <see cref="X_C_BPartner"/>. Java returns <see langword="null"/> for a
    /// null/empty value, which the same guard reproduces.
    /// </remarks>
    /// <param name="value">Business partner value.</param>
    /// <returns>The business partner, or <see langword="null"/>.</returns>
    private X_C_BPartner? GetBusinessPartner(string? value)
    {
        if (global::Compiere.Util.Util.IsEmpty(value))
        {
            return null;
        }

        return new Query(GetCtx(), I_C_BPartner.Table_Name, "Value=? AND AD_Client_ID=?", null)
            .SetParameters(value, Env.GetAD_Client_ID(GetCtx()))
            .First<X_C_BPartner>();
    }

    /// <summary>
    /// Reads the locations of a partner with the where clause of <c>MBPartner.getLocations(true)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MBPartner.getLocations(true)</c>: <c>MBPartner</c> is not on disk; the same rows are read
    /// (<c>C_BPartner_ID=? AND IsActive='Y' ORDER BY C_BPartner_Location_ID</c>) as generated
    /// <see cref="X_C_BPartner_Location"/> instances.
    /// </remarks>
    /// <param name="c_BPartner_ID">Business partner.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The partner locations.</returns>
    private List<X_C_BPartner_Location> GetPartnerLocations(int c_BPartner_ID, string? trxName)
        => new Query(GetCtx(), I_C_BPartner_Location.Table_Name,
                X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID + "=?", trxName)
            .SetParameters(c_BPartner_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_C_BPartner_Location.COLUMNNAME_C_BPartner_Location_ID)
            .List<X_C_BPartner_Location>();

    /// <summary>
    /// Creates a new partner location with the defaults of <c>new MBPartnerLocation(bp)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MBPartnerLocation(bp)</c>: <c>MBPartnerLocation</c> is not on disk, so the row is a
    /// generated <see cref="X_C_BPartner_Location"/> and the constructor defaults (name ".", ship-to/remit-to/pay-from/
    /// bill-to) are written here. <c>C_BPartner_ID</c> is getter-only in the generated class.
    /// </remarks>
    /// <param name="bp">Business partner.</param>
    /// <param name="trxName">Transaction name (the partner's transaction).</param>
    /// <returns>The new partner location, unsaved.</returns>
    private X_C_BPartner_Location NewPartnerLocation(X_C_BPartner bp, string? trxName)
    {
        var bpl = new X_C_BPartner_Location(GetCtx(), 0, trxName);
        bpl.SetClientOrg(bp);
        bpl.Name = ".";
        bpl.IsShipTo = "Y";
        bpl.IsRemitTo = "Y";
        bpl.IsPayFrom = "Y";
        bpl.IsBillTo = "Y";
        bpl.Set_ValueOfColumn(X_C_BPartner_Location.COLUMNNAME_C_BPartner_ID, bp.C_BPartner_ID);
        return bpl;
    }

    /// <summary>The table being imported into.</summary>
    /// <returns>The table name.</returns>
    public string? GetImportTableName() => I_I_Invoice.Table_Name;

    /// <summary>The where clause of the import.</summary>
    /// <returns>The where clause.</returns>
    public string? GetWhereClause() => " AND AD_Client_ID=" + m_AD_Client_ID;
}   //	ImportInvoice
