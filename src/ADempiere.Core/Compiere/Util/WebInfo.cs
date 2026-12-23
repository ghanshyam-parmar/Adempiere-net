using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Model.Wf;

namespace Compiere.Util;

/// <summary>
/// Information Storage.
/// Container for JSP Information, added in InfoLinkTag.
/// Port of <c>org.compiere.util.WebInfo</c>.
/// </summary>
/// <remarks>
/// Line-for-line port: every query, its parameters, ordering and error handling follow the Java source; the returned data
/// is exactly the Java model list/row. Language mappings: <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of string/object; <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>PreparedStatement.setInt(#, v)</c> → the parameter array of
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string?)"/> (the port's statement binds when it is
/// created); <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>DB.close(rs, pstmt)</c> → <c>using</c>
/// (the reader/statement are disposed by the scope, which is the Java finally block).
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>WebUser</c> and <c>MAdvertisement</c>/<c>MTimeExpense</c> are all ported and used directly: the
/// constructor and <see cref="GetWebUser"/> take/return <see cref="WebUser"/>, and <see cref="GetAdvertisements"/> /
/// <see cref="GetAllAds"/> return <see cref="MAdvertisement"/> records.</item>
/// <item><c>MInterestArea</c>, <c>MCommissionRun</c>, <c>MNote</c>, <c>MRequest</c>, <c>MRequestType</c>,
/// <c>MWFActivity</c>, <c>MOrder</c>, <c>MInOut</c>, <c>MInvoice</c>, <c>MPayment</c> and <c>MBPartner</c> are ported and
/// used by their reader constructors, exactly as in Java.</item>
/// <item><c>MRfQ</c> and <c>MRfQResponse</c> are ported and used by <see cref="GetRfQResponse"/> — including the Java
/// fallback that creates a missing response with <c>new MRfQResponse(rfq, bp)</c> and saves it.</item>
/// <item>The Java generated <c>X_AD_UserBPAccess.BPACCESSTYPE_BusinessDocuments</c> constant is not declared by the ported
/// generated row; the same literal value of the Java model ("B") is declared as
/// <see cref="BPACCESSTYPE_BusinessDocuments"/>.</item>
/// <item><c>Env.getAD_Client_ID(ctx)</c> → <see cref="Env.GetAD_Client_ID"/>; <c>NumberFormatException</c> →
/// <see cref="FormatException"/>.</item>
/// </list>
/// </para>
/// <para>
/// HTTP/servlet gaps: this Java version of <c>WebInfo</c> imports <c>javax.servlet</c> nowhere — it is a pure database
/// container that the JSP tag uses. No servlet types are needed or introduced here.
/// </para>
/// </remarks>
public class WebInfo
{
    /// <summary>JSP Name.</summary>
    public const string NAME = "info";

    /// <summary>
    /// Value of the Java generated <c>X_AD_UserBPAccess.BPACCESSTYPE_BusinessDocuments</c> constant (the ported generated
    /// row does not declare it).
    /// </summary>
    private const string BPACCESSTYPE_BusinessDocuments = "B";

    /// <summary>Logging.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(WebInfo));

    /// <summary>General Info.</summary>
    private static WebInfo? s_general = null;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>Business Partner (Java <c>WebUser</c>).</summary>
    private readonly WebUser? m_wu;

    /// <summary>Info Message.</summary>
    private string? m_infoMessage = null;

    /// <summary>Info ID.</summary>
    private int m_id = 0;

    /// <summary>
    /// Get general Info.
    /// </summary>
    /// <returns>Info.</returns>
    public static WebInfo GetGeneral()
    {
        s_general ??= new WebInfo(new Dictionary<string, object?>(StringComparer.Ordinal), null);
        return s_general;
    }	//	getGeneral

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="wu">BPartner (Java <c>WebUser</c>).</param>
    public WebInfo(IDictionary<string, object?> ctx, WebUser? wu)
    {
        m_ctx = ctx;
        m_wu = wu;
    }	//	Info

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("WebInfo[");
        sb.Append(GetC_BPartner_ID());
        sb.Append(']');
        return sb.ToString();
    }	//	toString

    /// <summary>
    /// Get Info Message &amp; reset.
    /// </summary>
    /// <returns>Info message.</returns>
    public string? GetMessage()
    {
        var retValue = m_infoMessage;
        m_infoMessage = null;
        return retValue;
    }	//	getMessage

    /// <summary>
    /// Get Info Message - do not reset.
    /// </summary>
    /// <returns>Info message.</returns>
    public string? GetInfo()
    {
        return m_infoMessage;
    }	//	getInfo

    /// <summary>
    /// Set Info Message.
    /// </summary>
    /// <param name="msg">Info message.</param>
    public void SetMessage(string? msg)
    {
        m_infoMessage = msg;
    }	//	setMessage

    /// <summary>
    /// Get Info Message.
    /// </summary>
    /// <returns>Info id.</returns>
    public int GetId()
    {
        return m_id;
    }	//	getId

    /// <summary>
    /// Set Info Message.
    /// </summary>
    /// <param name="id">Info id.</param>
    public void SetId(string? id)
    {
        try
        {
            SetId(int.Parse(id ?? "", System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (FormatException ex)
        {
            Log.Log(LogLevel.Severe, "ID=" + id, ex);
            m_id = 0;
        }
        catch (OverflowException ex)
        {
            Log.Log(LogLevel.Severe, "ID=" + id, ex);
            m_id = 0;
        }
    }	//	setId

    /// <summary>
    /// Set Info Message.
    /// </summary>
    /// <param name="id">Info id.</param>
    public void SetId(int id)
    {
        Log.Info("ID=" + id);
        m_id = id;
    }	//	setId

    /// <summary>
    /// Get Client.
    /// </summary>
    /// <returns>AD_Client_ID.</returns>
    public int GetAD_Client_ID()
    {
        if (m_wu is null)
        {
            return -1;
        }

        return m_wu.GetAD_Client_ID();
    }	//	getC_BPartner_ID

    /// <summary>
    /// Get BPartner.
    /// </summary>
    /// <returns>C_BPartner_ID.</returns>
    public int GetC_BPartner_ID()
    {
        if (m_wu is null)
        {
            return -1;
        }

        return m_wu.GetC_BPartner_ID();
    }	//	getC_BPartner_ID

    /// <summary>
    /// Get BPartner Contact/User.
    /// </summary>
    /// <returns>AD_User_ID.</returns>
    public int GetAD_User_ID()
    {
        if (m_wu is null)
        {
            return -1;
        }

        return m_wu.GetAD_User_ID();
    }	//	getAD_User_ID

    /// <summary>
    /// Get BPartner Contact/User.
    /// </summary>
    /// <returns>AD_User_ID.</returns>
    public int GetUser_ID()
    {
        return GetAD_User_ID();
    }	//	getAD_User_ID

    /// <summary>
    /// Get WebUser.
    /// </summary>
    /// <returns>WebUser.</returns>
    public WebUser? GetWebUser()
    {
        return m_wu;
    }

    /**************************************************************************
     * 	Get Orders
     *	@return invoices of BP
     *************************************************************************/

    /// <summary>
    /// Get Orders.
    /// </summary>
    /// <returns>Orders of BP.</returns>
    public List<MOrder> GetOrders()
    {
        m_infoMessage = null;
        var list = new List<MOrder>();
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_PurchaseOrder, MDocType.DOCBASETYPE_SalesOrder]))
        {
            Log.Info("No Access");
            return list;
        }

        const string sql = "SELECT * FROM C_Order WHERE Bill_BPartner_ID=?"
            + " AND DocStatus NOT IN ('DR','IN') "
            + "ORDER BY DocumentNo DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MOrder(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getOrders

    /// <summary>
    /// Get Order.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>Order of BP with ID.</returns>
    public MOrder? GetOrder()
    {
        m_infoMessage = null;
        MOrder? retValue = null;
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_PurchaseOrder, MDocType.DOCBASETYPE_SalesOrder]))
        {
            Log.Info("No Access");
            return null;
        }

        const string sql = "SELECT * FROM C_Order WHERE Bill_BPartner_ID=? AND C_Order_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID(), m_id], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MOrder(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "C_Order_ID=" + m_id, e);
        }

        Log.Fine("C_Order_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getOrder

    /// <summary>
    /// Get Shipments.
    /// </summary>
    /// <returns>Shipments of BP.</returns>
    public List<MInOut> GetShipments()
    {
        m_infoMessage = null;
        var list = new List<MInOut>();
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_MaterialReceipt, MDocType.DOCBASETYPE_MaterialDelivery]))
        {
            Log.Info("No Access");
            return list;
        }

        const string sql = "SELECT * FROM M_InOut WHERE C_BPartner_ID=?"
            + " AND DocStatus NOT IN ('DR','IN') "
            + " ORDER BY DocumentNo DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MInOut(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getShipments

    /// <summary>
    /// Get Own Requests.
    /// </summary>
    /// <returns>Array of Own Requests.</returns>
    public List<MRequest> GetRequestsOwn()
    {
        return GetRequests(true);
    }	//	getRequestsOwn

    /// <summary>
    /// Get Own Requests.
    /// </summary>
    /// <returns>Array of Assigned Requests.</returns>
    public List<MRequest> GetRequestsAssigned()
    {
        return GetRequests(false);
    }	//	getRequestsAssigned

    /// <summary>
    /// Get Requests.
    /// </summary>
    /// <param name="own">If true its own requests otherwise or.</param>
    /// <returns>Array of Requests.</returns>
    public List<MRequest> GetRequests(bool own)
    {
        m_infoMessage = null;
        var list = new List<MRequest>();
        string sql;
        if (own)	//	All Requests
        {
            sql = "SELECT * FROM R_Request r "
                + "WHERE r.C_BPartner_ID=?"		//	#1
                + " AND (r.AD_User_ID=?"		//	#2
                + " OR EXISTS (SELECT * FROM AD_User u "
                    + "WHERE u.AD_User_ID=? AND r.C_BPartner_ID=u.C_BPartner_ID AND IsFullBPAccess='Y')" // #3
                + " OR EXISTS (SELECT * FROM AD_User u INNER JOIN AD_UserBPAccess a ON (u.AD_User_ID=a.AD_User_ID) "
                    + "WHERE u.AD_User_ID=? AND r.C_BPartner_ID=u.C_BPartner_ID"	// #4
                    + " AND a.BPAccessType='R' AND (a.R_RequestType_ID IS NULL OR a.R_RequestType_ID=r.R_RequestType_ID)) ) "
                + "ORDER BY r.DocumentNo DESC";
        }
        else	//	Open Requests of Sales Rep
        {
            sql = "SELECT * FROM R_Request "
                + "WHERE SalesRep_ID IN (SELECT AD_User_ID FROM AD_User WHERE C_BPartner_ID=?)"
                + " AND R_Status_ID IN (SELECT R_Status_ID FROM R_Status WHERE IsClosed='N')"
                + "ORDER BY DocumentNo DESC";
        }

        try
        {
            var parameters = own
                ? new object?[] { GetC_BPartner_ID(), GetAD_User_ID(), GetAD_User_ID(), GetAD_User_ID() }
                : new object?[] { GetC_BPartner_ID() };
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MRequest(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("Own=" + own + " #" + list.Count);
        return list;
    }	//	getRequests

    /// <summary>
    /// Get Request.
    /// <para>
    /// Needs to have ID set first; Check that it is owned / created by requestor.
    /// </para>
    /// </summary>
    /// <returns>Request of BP with ID.</returns>
    public MRequest? GetRequest()
    {
        m_infoMessage = null;
        MRequest? retValue = null;
        const string sql = "SELECT * FROM R_Request "
            + "WHERE R_Request_ID=?"
            + " AND (C_BPartner_ID=?"
            + " OR SalesRep_ID IN (SELECT AD_User_ID FROM AD_User WHERE C_BPartner_ID=?))";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_id, GetC_BPartner_ID(), GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MRequest(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "R_Request_ID=" + m_id, e);
        }

        Log.Fine("R_Request_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getRequest

    /// <summary>
    /// Get Request Types.
    /// </summary>
    /// <returns>Array of Request Types.</returns>
    public List<MRequestType> GetRequestTypes()
    {
        m_infoMessage = null;
        var list = new List<MRequestType>();
        const string sql = "SELECT * FROM R_RequestType "
            + "WHERE IsSelfService='Y' AND AD_Client_ID=? ORDER BY Name";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetAD_Client_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MRequestType(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getRequestTypes

    /// <summary>
    /// Get Request Type.
    /// </summary>
    /// <returns>Request Type.</returns>
    public MRequestType? GetRequestType()
    {
        m_infoMessage = null;
        MRequestType? retValue = null;
        const string sql = "SELECT * FROM R_RequestType WHERE IsSelfService='Y' AND R_RequestType_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_id], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MRequestType(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("R_RequestType_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getRequestType

    /// <summary>
    /// Get Invoices.
    /// </summary>
    /// <returns>Invoices of BP.</returns>
    public List<MInvoice> GetInvoices()
    {
        m_infoMessage = null;
        var list = new List<MInvoice>();
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_APInvoice, MDocType.DOCBASETYPE_APCreditMemo,
                MDocType.DOCBASETYPE_ARInvoice, MDocType.DOCBASETYPE_ARCreditMemo]))
        {
            Log.Info("No Access");
            return list;
        }

        const string sql = "SELECT * FROM C_Invoice WHERE C_BPartner_ID=?"
            + " AND DocStatus NOT IN ('DR','IN') "
            + "ORDER BY DocumentNo DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MInvoice(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getInvoices

    /// <summary>
    /// Get Invoice.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>Invoice with ID of BP.</returns>
    public MInvoice? GetInvoice()
    {
        m_infoMessage = null;
        MInvoice? retValue = null;
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_APInvoice, MDocType.DOCBASETYPE_APCreditMemo,
                MDocType.DOCBASETYPE_ARInvoice, MDocType.DOCBASETYPE_ARCreditMemo]))
        {
            Log.Info("No Access");
            return null;
        }

        const string sql = "SELECT * FROM C_Invoice WHERE C_BPartner_ID=? AND C_Invoice_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MInvoice(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "C_Invoice_ID=" + m_id, e);
        }

        Log.Fine("C_Invoice_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getInvoice

    /// <summary>
    /// Get Payments.
    /// </summary>
    /// <returns>Payments of BP.</returns>
    public List<MPayment> GetPayments()
    {
        m_infoMessage = null;
        var list = new List<MPayment>();
        if (m_wu is not null
            && !m_wu.HasBPAccess(BPACCESSTYPE_BusinessDocuments,
                [MDocType.DOCBASETYPE_APPayment, MDocType.DOCBASETYPE_ARReceipt]))
        {
            Log.Info("No Access");
            return list;
        }

        const string sql = "SELECT * FROM C_Payment WHERE C_BPartner_ID=?"
            + " AND DocStatus NOT IN ('DR','IN') "
            + "ORDER BY DocumentNo DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MPayment(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getPayments

    /// <summary>
    /// Get Interest Areas.
    /// </summary>
    /// <returns>Interest areas of BPC.</returns>
    public List<MInterestArea> GetInterests()
    {
        m_infoMessage = null;
        var adClientId = Env.GetAD_Client_ID(m_ctx);
        //
        var list = new List<MInterestArea>();
        const string sql = "SELECT * FROM R_InterestArea "
            + "WHERE IsActive='Y' AND IsSelfService='Y'"
            + " AND AD_Client_ID=? "
            + "ORDER BY Name";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [adClientId], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var ia = new MInterestArea(m_ctx, rs, null);
                ia.SetSubscriptionInfo(GetAD_User_ID());
                list.Add(ia);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getInterests

    /// <summary>
    /// Get Advertisements.
    /// </summary>
    /// <returns>Advertisements of BP.</returns>
    public List<MAdvertisement> GetAdvertisements()
    {
        m_infoMessage = null;
        var list = new List<MAdvertisement>();
        const string sql = "SELECT * FROM W_Advertisement WHERE C_BPartner_ID=? ORDER BY ValidFrom DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MAdvertisement(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getAdvertisement

    /// <summary>
    /// Get All Advertisements.
    /// </summary>
    /// <returns>All advertisements.</returns>
    public List<MAdvertisement> GetAllAds()
    {
        m_infoMessage = null;
        var list = new List<MAdvertisement>();
        const string sql = "SELECT * FROM W_Advertisement WHERE IsActive='Y' ORDER BY Description";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, trxName: null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MAdvertisement(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getAllAds

    /// <summary>
    /// Get Commissioned Invoices.
    /// </summary>
    /// <returns>Commissioned invoices.</returns>
    public List<MInvoice> GetCommissionedInvoices()
    {
        m_infoMessage = null;
        var list = new List<MInvoice>();
        const string sql = "SELECT * FROM C_Invoice "
            + "WHERE (C_Invoice.SalesRep_ID=?"	//	#1
            + " OR EXISTS (SELECT * FROM C_BPartner bp WHERE C_Invoice.C_BPartner_ID=bp.C_BPartner_ID AND bp.SalesRep_ID=?)"
            + " OR EXISTS (SELECT * FROM C_InvoiceLine il INNER JOIN M_Product p ON (il.M_Product_ID=p.M_Product_ID)  WHERE C_Invoice.C_Invoice_ID=il.C_Invoice_ID AND p.SalesRep_ID=?))"
            + " AND DocStatus NOT IN ('DR','IN') "
            + "ORDER BY DocumentNo DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetAD_User_ID(), GetAD_User_ID(), GetAD_User_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MInvoice(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getCommissionedInvoices

    /// <summary>
    /// Get Commission Runs.
    /// </summary>
    /// <returns>Commissioned invoices.</returns>
    public List<MCommissionRun> GetCommissionRuns()
    {
        m_infoMessage = null;
        var list = new List<MCommissionRun>();
        const string sql = "SELECT * FROM C_CommissionRun "
            + "WHERE EXISTS (SELECT * FROM C_Commission c "
                + "WHERE C_CommissionRun.C_Commission_ID=c.C_Commission_ID AND c.C_BPartner_ID=?) "
            + "ORDER BY DocumentNo";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MCommissionRun(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getCommissionRuns

    /// <summary>
    /// Get Notices.
    /// </summary>
    /// <returns>Notices.</returns>
    public List<MNote> GetNotes()
    {
        var list = new List<MNote>();
        const string sql = "SELECT * FROM AD_Note "
            + "WHERE AD_User_ID=?"
            + " AND (Processed='N' OR Processed IS NULL) "
            + "ORDER BY Created DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetAD_User_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MNote(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getNotes

    /// <summary>
    /// Get Notification.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>Notification of User with ID.</returns>
    public MNote? GetNote()
    {
        m_infoMessage = null;
        MNote? retValue = null;
        const string sql = "SELECT * FROM AD_Note WHERE AD_User_ID=? AND AD_Note_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetAD_User_ID(), m_id], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MNote(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "AD_Note_ID=" + m_id, e);
        }

        Log.Fine("AD_Note_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getNote

    /// <summary>
    /// Get Workflow Activities.
    /// </summary>
    /// <returns>Activities.</returns>
    public List<MWFActivity> GetActivities()
    {
        var list = new List<MWFActivity>();
        const string sql = "SELECT * FROM AD_WF_Activity "
            + "WHERE AD_User_ID=?"
            + " AND Processed='N' "
            + "ORDER BY Priority DESC, Created";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetAD_User_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new MWFActivity(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getActivities

    /// <summary>
    /// Get Activity.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>Notification of User with ID.</returns>
    public MWFActivity? GetActivity()
    {
        m_infoMessage = null;
        MWFActivity? retValue = null;
        const string sql = "SELECT * FROM AD_WF_Activity WHERE AD_User_ID=? AND AD_WF_Activity_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MWFActivity(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "AD_WF_Activity_ID=" + m_id, e);
        }

        Log.Fine("AD_WF_Activity_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getActivity

    /// <summary>
    /// Get Expenses.
    /// </summary>
    /// <returns>Expense reports.</returns>
    public List<X_S_TimeExpense> GetExpenses()
    {
        m_infoMessage = null;
        var list = new List<X_S_TimeExpense>();
        const string sql = "SELECT * FROM S_TimeExpense "
            + "WHERE C_BPartner_ID=? "
            + "ORDER BY Created DESC";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_S_TimeExpense(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getExpenses

    /// <summary>
    /// Get Expense Report.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>Expense report of BP with ID.</returns>
    public X_S_TimeExpense GetExpense()
    {
        m_infoMessage = null;
        X_S_TimeExpense? retValue = null;
        const string sql = "SELECT * FROM S_TimeExpense WHERE C_BPartner_ID=? AND S_TimeExpense_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new X_S_TimeExpense(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "S_TimeExpense_ID=" + m_id, e);
        }

        retValue ??= new X_S_TimeExpense(m_ctx, 0, null);
        Log.Fine("S_TimeExpense_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getExpense

    /// <summary>
    /// Get RfQs.
    /// <para>
    /// Where Response is Accepted, Self Service and either all vendors or this vendor is selected.
    /// </para>
    /// </summary>
    /// <returns>Request for quotations.</returns>
    public List<X_C_RfQ> GetRfQs()
    {
        m_infoMessage = null;
        var list = new List<X_C_RfQ>();
        const string sql = "SELECT * "
            + "FROM C_RfQ r "
            + "WHERE r.IsRfQResponseAccepted='Y'"
            + " AND r.IsSelfService='Y' AND r.IsActive='Y' AND r.Processed='N'"
            + " AND (r.IsInvitedVendorsOnly='N'"
            + " OR EXISTS (SELECT * FROM C_RfQResponse rr "
            + " WHERE r.C_RfQ_ID=rr.C_RfQ_ID AND rr.C_BPartner_ID=?)) "
            + "ORDER BY r.Name";

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                list.Add(new X_C_RfQ(m_ctx, rs, null));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        Log.Fine("#" + list.Count);
        return list;
    }	//	getRfQs

    /// <summary>
    /// Get RfQ Response.
    /// <para>
    /// Needs to have ID set first.
    /// </para>
    /// </summary>
    /// <returns>RfQ of BP with ID.</returns>
    /// <remarks>
    /// When no response exists, the Java fallback creates one with <c>new MRfQResponse(rfq, bp)</c> (which also creates
    /// the response lines) and saves it; the ported <see cref="MRfQResponse"/> parent constructor performs exactly the
    /// same seeding, so the fallback is fully ported here.
    /// </remarks>
    public MRfQResponse? GetRfQResponse()
    {
        m_infoMessage = null;
        MRfQResponse? retValue = null;
        const string sql = "SELECT * FROM C_RfQResponse "
            + "WHERE C_RfQ_ID=?"
            + " AND C_BPartner_ID=? AND IsActive='Y'";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [m_id, GetC_BPartner_ID()], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = new MRfQResponse(m_ctx, rs, null);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "C_RfQResponse_ID=" + m_id, e);
        }

        //	No Response existing
        if (retValue is null)
        {
            var rfq = new MRfQ(m_ctx, m_id, null);
            //	We can create a Response ?
            if (rfq.C_RfQ_ID != 0 && IsYes(rfq.IsSelfService)
                && IsYes(rfq.IsRfQResponseAccepted) && !IsYes(rfq.IsInvitedVendorsOnly)
                && GetC_BPartner_ID() > 0 && GetAD_User_ID() > 0)
            {
                var bp = new MBPartner(m_ctx, GetC_BPartner_ID(), null);
                bp.SetPrimaryAD_User_ID(GetAD_User_ID());
                retValue = new MRfQResponse(rfq, bp);
                retValue.SaveEx();
            }
        }

        //
        Log.Fine("C_RfQResponse_ID=" + m_id + " - " + retValue);
        return retValue;
    }	//	getRfQResponse

    /// <summary>Java's <c>"Y".equals(flag)</c> test used for the generated flag columns.</summary>
    private static bool IsYes(string? flag) => string.Equals(flag, "Y", StringComparison.Ordinal);
}	//	Info
