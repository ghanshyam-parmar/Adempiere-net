using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Order from I_Order.
/// Port of <c>org.compiere.process.ImportOrder</c>.
/// </summary>
/// <remarks>
/// Line-for-line port. Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// string/object; <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Timestamp</c> → <see cref="DateTime"/>?;
/// <c>PreparedStatement</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object}, string)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>Env.ZERO</c> → <c>0m</c>;
/// <c>AtomicInteger</c>/<c>AtomicReference</c> → plain <see cref="int"/>/<see cref="List{T}"/> (the port is sequential);
/// <c>SQLException</c> catch → <see cref="Exception"/>.
/// <para>
/// The generated base class <c>ImportOrderAbstract</c> is not on disk, so its used members are inlined here: the
/// parameter-name constants, the five parameter fields, <c>prepare()</c> and the getters/setter the Java class calls
/// (<c>getClientId</c>, <c>getOrgId</c>, <c>getDocAction</c>/<c>setDocAction</c>, <c>isDeleteOldImported</c>,
/// <c>getUserId</c>). The generated base also reads nothing else that <c>ImportOrder.java</c> uses, and the unused
/// setters and the process id/value/name getters are not carried (unused members).
/// </para>
/// <para>
/// Substitutions for classes that are not on disk:
/// <list type="bullet">
/// <item><c>MOrder</c>/<c>MOrderLine</c> → <see cref="X_C_Order"/>/<see cref="X_C_OrderLine"/>. The defaults of
/// <c>MOrder(ctx, 0, trxName)</c> and of the <c>MOrderLine(MOrder)</c> constructor (which calls <c>setOrder</c>) are
/// reproduced in <see cref="NewOrder"/> and <see cref="NewOrderLine"/>. Generated columns that the Java model sets
/// through a setter but the generated C# class emits getter-only (<c>C_DocType_ID</c>, <c>DocumentNo</c>,
/// <c>IsApproved</c>, <c>IsPrinted</c>, <c>IsCreditApproved</c>, <c>IsDelivered</c>, <c>IsInvoiced</c>,
/// <c>IsTransferred</c>, <c>Processed</c>, <c>TotalLines</c>, <c>GrandTotal</c> on <c>C_Order</c>;
/// <c>C_Order_ID</c>, <c>C_BPartner_ID</c>, <c>C_Currency_ID</c>, <c>C_UOM_ID</c>, <c>PriceActual</c> on
/// <c>C_OrderLine</c>) are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item><c>MBPartner</c>/<c>MBPartnerLocation</c> → <see cref="X_C_BPartner"/>/<see cref="X_C_BPartner_Location"/>.
/// <c>MBPartner.get(ctx, Value)</c>, <c>MBPartner.getLocations(true)</c> and <c>new MBPartnerLocation(bp)</c> are
/// reproduced in <see cref="GetBusinessPartner"/>, <see cref="GetPartnerLocations"/> and
/// <see cref="NewPartnerLocation"/> with the same queries/defaults.</item>
/// <item><c>MBPartner.getContacts(true)</c> → <see cref="MUser.GetOfBPartner(IDictionary{string, object}, int, string)"/>
/// (<c>MUser</c> is on disk); <c>new MUser(bp)</c> is the ported <see cref="MUser"/> constructor.</item>
/// <item><c>MOrder.getC_OrderSource()</c> (the generated <c>get_ValueAsPO</c> accessor) is replaced by the import
/// column <c>C_OrderSourceValue</c>, which is the value Java's generated getter loads the order-source row from.</item>
/// <item><c>MOrderLine.setPrice()</c> (price-list price via <c>MProductPricing</c>) and <c>setTax()</c> (via
/// <c>Tax.get</c>) are not reproduced: <c>MProductPricing</c>, <c>Tax</c> and <c>MPriceList</c> are not on disk. The
/// imported <c>PriceActual</c>/<c>FreightAmt</c>/<c>C_Tax_ID</c> are written as Java writes them; when the import has no
/// price or tax, the line keeps empty values (Java would derive them from the price list and the default tax).
/// <c>setM_Product_ID(id, true)</c> is reproduced as product + product UOM (generic read of <c>M_Product.C_UOM_ID</c>) +
/// <c>M_AttributeSetInstance_ID = 0</c>.</item>
/// <item><c>MOrder.processIt(getDocAction())</c> from <c>applyDocumentAction</c> is not reproduced: <c>MOrder</c> is the
/// <c>DocAction</c> implementation and is absent, and <see cref="DocumentEngine"/> needs a <c>DocAction</c> document (a
/// generated <see cref="X_C_Order"/> row is a plain <see cref="PO"/>). The requested action is stored in the
/// <c>DocAction</c> column instead, so it is not silently lost, but no document status workflow is executed.</item>
/// <item><c>ModelValidationEngine</c> is not ported (<c>ImportOrder.java</c> does not call it either).</item>
/// <item>Java runs the grouping, the per-group creation and <c>setProcessing</c> on parallel streams; the port uses
/// sequential loops over the same collections (the per-group work still runs in its own <see cref="Trx"/> as Java's
/// <c>Trx.run</c> does). The counters are consequently plain <see cref="int"/> values.</item>
/// <item>Java's <c>DB.setParameter</c> binds a <see cref="bool"/> parameter as the string <c>"Y"</c>/<c>"N"</c>; the
/// port passes that same string through <see cref="FlagText"/> because the C# binder would otherwise send a
/// <see cref="bool"/>. The <c>List.of(...).appendAll(getClientCheckIds())</c> helper calls become
/// <see cref="WithClientParameters"/>.</item>
/// <item>Java's <c>importOrder.getPriceActual().compareTo(Env.ZERO)</c> throws a <c>NullPointerException</c> when the
/// import has no price; the port treats a missing <c>PriceActual</c> as zero (<c>?? 0m</c>) and skips the branch.</item>
/// <item>Java's <c>getDocumentNo().equals(documentNo)</c> in the group check throws a <c>NullPointerException</c> when
/// the import has no document number; the port compares with <see cref="string.Equals(string?, string?, StringComparison)"/>,
/// which treats two nulls as equal.</item>
/// <item>Java creates the new partner with <c>new MBPartner(getCtx(), -1, trxName)</c> (a negative ID marks an unsaved
/// record); the port creates <c>new X_C_BPartner(GetCtx(), 0, trxName)</c>, which has the same effect.</item>
/// </list>
/// </para>
/// </remarks>
public class ImportOrder : SvrProcess
{
    /// <summary>Parameter Name for Client.</summary>
    private const string AD_CLIENT_ID = "AD_Client_ID";

    /// <summary>Parameter Name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for Document Action.</summary>
    private const string DOCACTION = "DocAction";

    /// <summary>Parameter Name for Delete old imported records.</summary>
    private const string DELETEOLDIMPORTED = "DeleteOldImported";

    /// <summary>Parameter Name for User/Contact.</summary>
    private const string AD_USER_ID = "AD_User_ID";

    /// <summary>Delivery rule "Availability" (Java's <c>MOrder.DELIVERYRULE_Availability</c>).</summary>
    private const string DeliveryRuleAvailability = "A";

    /// <summary>Freight cost rule "Freight included" (Java's <c>MOrder.FREIGHTCOSTRULE_FreightIncluded</c>).</summary>
    private const string FreightCostRuleFreightIncluded = "I";

    /// <summary>Invoice rule "Immediate" (Java's <c>MOrder.INVOICERULE_Immediate</c>).</summary>
    private const string InvoiceRuleImmediate = "I";

    /// <summary>Payment rule "On Credit" (Java's <c>MOrder.PAYMENTRULE_OnCredit</c>).</summary>
    private const string PaymentRuleOnCredit = "P";

    /// <summary>Priority rule "Medium" (Java's <c>MOrder.PRIORITYRULE_Medium</c>).</summary>
    private const string PriorityRuleMedium = "5";

    /// <summary>Delivery via rule "Pickup" (Java's <c>MOrder.DELIVERYVIARULE_Pickup</c>).</summary>
    private const string DeliveryViaRulePickup = "P";

    /// <summary>Parameter Value for Client.</summary>
    private int clientId;

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool isDeleteOldImported;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Effective.</summary>
    private DateTime? dateValue;

    /// <summary>Cached client check clause.</summary>
    private string? clientCheck;

    /// <summary>Cached client check parameters.</summary>
    private readonly List<object?> clientParameters = new();

    /// <summary>Order Id → successfully imported flag.</summary>
    private readonly Dictionary<int, bool> ordersImported = new();

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    /// <remarks>Inlined <c>ImportOrderAbstract.prepare()</c> followed by <c>ImportOrder.prepare()</c>; see the type
    /// remarks.</remarks>
    protected override void Prepare()
    {
        clientId = GetParameterAsInt(AD_CLIENT_ID);
        orgId = GetParameterAsInt(AD_ORG_ID);
        docAction = GetParameterAsString(DOCACTION);
        isDeleteOldImported = GetParameterAsBoolean(DELETEOLDIMPORTED);
        userId = GetParameterAsInt(AD_USER_ID);

        //	ImportOrder.prepare()
        dateValue ??= DateTime.Now;
        //	Validate Document Action
        if (GetDocAction() is null)
        {
            SetDocAction(DocAction.ACTION_Prepare);
        }
    }   //	prepare

    /// <summary>Parameter Value for Client.</summary>
    /// <returns>Client.</returns>
    private int GetClientId() => clientId;

    /// <summary>Parameter Value for Organization.</summary>
    /// <returns>Organization.</returns>
    private int GetOrgId() => orgId;

    /// <summary>Parameter Value for Document Action.</summary>
    /// <returns>Document action.</returns>
    private string? GetDocAction() => docAction;

    /// <summary>Parameter Value for Document Action.</summary>
    /// <param name="value">Document action.</param>
    private void SetDocAction(string? value) => docAction = value;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    /// <returns>Delete old imported.</returns>
    private bool IsDeleteOldImported() => isDeleteOldImported;

    /// <summary>Parameter Value for User/Contact.</summary>
    /// <returns>User.</returns>
    private int GetUserId() => userId;

    /// <summary>
    /// The cached client check clause.
    /// </summary>
    /// <returns>The clause with positional parameters.</returns>
    private string GetClientCheck()
    {
        if (clientCheck is not null)
        {
            return clientCheck;
        }

        var check = " AND AD_Client_ID = ? ";
        //	for user
        if (GetUserId() != 0)
        {
            check += " AND CreatedBy = ? ";
        }

        clientCheck = check;
        return check;
    }

    /// <summary>
    /// The cached client check parameters.
    /// </summary>
    /// <returns>The parameter values matching <see cref="GetClientCheck"/>.</returns>
    private List<object?> GetClientCheckIds()
    {
        if (clientParameters.Count > 0)
        {
            return clientParameters;
        }

        clientParameters.Add(GetClientId());
        //	for user
        if (GetUserId() != 0)
        {
            clientParameters.Add(GetUserId());
        }

        return clientParameters;
    }

    /// <summary>
    /// Builds the parameter list of a statement: the given parameters followed by the client check parameters.
    /// </summary>
    /// <param name="parameters">Statement specific parameters.</param>
    /// <returns>The bound parameter values.</returns>
    /// <remarks>Java builds this with <c>List.of(...).appendAll(getClientCheckIds())</c>.</remarks>
    private List<object?> WithClientParameters(params object?[] parameters)
    {
        var values = new List<object?>(parameters);
        values.AddRange(GetClientCheckIds());
        return values;
    }

    /// <summary>
    /// The text Java's <c>DB.setParameter</c> binds for a <see cref="bool"/> parameter.
    /// </summary>
    /// <param name="value">Boolean value.</param>
    /// <returns><c>"Y"</c> or <c>"N"</c>.</returns>
    private static string FlagText(bool value) => value ? "Y" : "N";

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        //	****	Prepare	****
        //	Delete Old Imported
        if (IsDeleteOldImported())
        {
            Trx.Run(trxName =>
            {
                var sql = "DELETE I_Order "
                          + "WHERE I_IsImported = ? " +
                          GetClientCheck();
                var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
                log.Fine("Delete Old Imported =" + no);
            });
        }

        //	Set Client, Org, IsActive, Created/Updated
        SetClientInfo();
        //Update Invalid Org
        SetErrorWithInvalidOrg();
        //	Document Type - PO - SO
        SetDocumentType();
        // Error Invalid Doc Type Name
        SetErrorWithInvalidDocumentTypeName();
        //	DocType Default
        SetDocumentTypeDefault();
        // Error Document Type Default
        SetErrorDocumentTypeDefault();
        //	Set IsSOTrx
        SetIsSOTrx();
        //	Price List
        SetPriceList();
        //No PriceList
        SetErrorWithNotExistsPriceList();
        //Update Order Source
        SetOrderSource();
        // Set proper error message
        SetErrorWithNotFoundOrderSource();
        //	Payment Term
        SetPaymentTerm();
        //Error No Payment Term
        SetErrorWithNotExistsPaymentTerm();
        //	Warehouse
        SetWarehouse();
        //ERR=No Warehouse
        SetErrorNotExistsWarehouse();
        // Update partner from email
        SetPartnerFromEmail();
        //	BP from ContactName
        SetPartnerFromContactName();
        //	BP from Value
        SetPartnerFromValue();
        //	Existing Location ? Exact Match
        SetExistingLocationWithExactMatch();
        //ERR=No BP Location
        SetErrorWithNotExistsPartnerLocation();
        //	Set Country
        SetCountry();
        // Invalid Country
        SetErrorWithInvalidCountry();
        //	Set Region
        SetRegion();
        //Invalid Region
        SetErrorWithExistsInvalidRegion();
        //	Product
        SetProduct();
        // Invalid Product
        SetErrorWithInvalidProduct();
        //	Charge
        SetCharge();
        // Invalid Charge
        SetErrorWithInvalidCharge();
        //Error Invalid Product And Charge(
        SetErrorWithInvalidProductAndCharge();
        //Update Tax
        SetTax();
        //Invalid Tax
        SetErrorWithInvalidTax();
        //Create Business Partner
        CreatePartner();
        //Update with error that not exists Partner
        SetErrorWithThatNotExistsPartner();
        //Crate new Order
        var noInsertOrders = 0;
        var noInsertOrderLines = 0;
        // Get a map with a tuple by  AD_Org_ID , C_BPartner_ID , C_BPartner_Location_ID , BillTo_ID , C_DocType_ID , DocumentNo
        // with a list the lines to import into an Order
        var ordersImportGroup = GetOrderImportByDocumentNo()
            .GroupBy(row => new OrderImportGroupKey(row.AD_OrgId, row.C_BPartnerId, row.C_BPartnerLocationId,
                row.BillToId, row.C_DocTypeId, row.DocumentNo))
            //Create a List with ImportOrderId by combination
            .ToDictionary(group => group.Key, group => group.Select(row => row.I_OrderId).ToList());
        // Marked as Processing the Import Orders
        SetProcessing(ordersImportGroup, true);
        // Executes in parallel the creation of orders and their lines
        foreach (var groupEntry in ordersImportGroup)
        {
            var ordersGroup = groupEntry.Key;
            var groupOrgId = ordersGroup.AD_OrgId;
            var partnerId = ordersGroup.C_BPartnerId;
            var partnerLocationId = ordersGroup.C_BPartnerLocationId;
            var billToId = ordersGroup.BillToId;
            var documentTypeId = ordersGroup.C_DocTypeId;
            var documentNo = ordersGroup.DocumentNo;
            try
            {
                //Create new transaction by order for each group lines
                Trx.Run(trxName =>
                {
                    //Get or create Order
                    var order = GetOrCreateOrder(GetCtx(), groupOrgId, documentNo, documentTypeId, partnerId,
                        partnerLocationId, billToId, trxName);
                    noInsertOrders += 1;
                    var firstImportOrderId = groupEntry.Value.Count > 0 ? groupEntry.Value[0] : 0;
                    //for each Order Import group lines
                    foreach (var importOrderId in groupEntry.Value)
                    {
                        //Get Import Order Model
                        var importOrder = new X_I_Order(GetCtx(), importOrderId, trxName);
                        if (importOrder.C_BPartner_ID == partnerId
                            && importOrder.C_BPartner_Location_ID == partnerLocationId
                            && importOrder.BillTo_ID == billToId
                            && importOrder.C_DocType_ID == documentTypeId
                            && string.Equals(importOrder.DocumentNo, documentNo, StringComparison.Ordinal))
                        {
                            //Update the Attributes Order with first import Order
                            if (firstImportOrderId > 0 && importOrderId == firstImportOrderId)
                            {
                                UpdateOrder(order, importOrder);
                            }

                            //	New OrderLine
                            try
                            {
                                var orderLine = CreateOrderLine(importOrder, order);
                                importOrder.C_Order_ID = order.C_Order_ID;
                                importOrder.C_Tax_ID = orderLine.C_Tax_ID;
                                importOrder.C_OrderLine_ID = orderLine.C_OrderLine_ID;
                                importOrder.I_IsImported = "Y";
                                importOrder.Processed = "Y";
                                importOrder.SaveEx();
                                noInsertOrderLines += 1;
                            }
                            catch (Exception ex)
                            {
                                importOrder.I_IsImported = "N";
                                importOrder.I_ErrorMsg = ex.Message;
                                importOrder.SaveEx();
                                ordersImported[order.C_Order_ID] = false;
                            }
                        }
                        else
                        {
                            importOrder.I_IsImported = "N";
                            importOrder.I_ErrorMsg = "@I_Order_ID@ @NotValid@";
                            importOrder.SaveEx();
                            ordersImported[order.C_Order_ID] = false;
                        }
                    }
                });
            }
            catch (Exception exception)
            {
                AddLog(exception.Message);
            }
        }

        //Set not import Order
        SetNotImportOrder();
        // Apply Document Action to Orders without errors
        ApplyDocumentAction();
        // Unmarked as Processing the Import Orders
        SetProcessing(ordersImportGroup, false);
        AddLog(0, null, noInsertOrders, "@C_Order_ID@: @Inserted@");
        AddLog(0, null, noInsertOrderLines, "@C_OrderLine_ID@: @Inserted@");
        return "#" + noInsertOrders + "/" + noInsertOrderLines;
    }   //	doIt

    /// <summary>
    /// setProcessing.
    /// </summary>
    /// <param name="ordersImportGroup">Import order groups.</param>
    /// <param name="processing">Processing flag.</param>
    private void SetProcessing(Dictionary<OrderImportGroupKey, List<int>> ordersImportGroup, bool processing)
    {
        var processingValue = processing ? "'Y'" : "'N'";
        foreach (var groupEntry in ordersImportGroup)
        {
            foreach (var importOrderId in groupEntry.Value)
            {
                Trx.Run(trxName =>
                {
                    var sql = "UPDATE I_Order SET Processing = " + processingValue
                              + " WHERE I_Order_ID = ? " + GetClientCheck();
                    DB.ExecuteUpdateEx(sql, WithClientParameters(importOrderId), trxName);
                });
            }
        }
    }

    /// <summary>
    /// Update Order.
    /// </summary>
    /// <param name="order">Order.</param>
    /// <param name="importOrder">Import Order.</param>
    private void UpdateOrder(X_C_Order order, X_I_Order importOrder)
    {
        order.SetClientOrg(importOrder.AD_Client_ID, importOrder.AD_Org_ID);
        order.C_DocTypeTarget_ID = importOrder.C_DocType_ID;
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_C_DocType_ID, importOrder.C_DocType_ID);
        order.IsSOTrx = importOrder.IsSOTrx == "Y" ? "Y" : "N";
        if (importOrder.DeliveryRule is not null)
        {
            order.DeliveryRule = importOrder.DeliveryRule;
        }

        if (importOrder.DocumentNo is not null)
        {
            order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_DocumentNo, importOrder.DocumentNo);
        }

        //	Ship Partner
        order.C_BPartner_ID = importOrder.C_BPartner_ID;
        order.C_BPartner_Location_ID = importOrder.C_BPartner_Location_ID;
        if (importOrder.AD_User_ID != 0)
        {
            order.AD_User_ID = importOrder.AD_User_ID;
        }

        //	Bill Partner
        order.Bill_BPartner_ID = importOrder.C_BPartner_ID;
        order.Bill_Location_ID = importOrder.BillTo_ID;
        //
        if (importOrder.Description is not null)
        {
            order.Description = importOrder.Description;
        }

        order.C_PaymentTerm_ID = importOrder.C_PaymentTerm_ID;
        order.M_PriceList_ID = importOrder.M_PriceList_ID;
        order.M_Warehouse_ID = importOrder.M_Warehouse_ID;
        if (importOrder.M_Shipper_ID != 0)
        {
            order.M_Shipper_ID = importOrder.M_Shipper_ID;
        }

        //	SalesRep from Import or the person running the import
        if (importOrder.SalesRep_ID != 0)
        {
            order.SalesRep_ID = importOrder.SalesRep_ID;
        }

        if (order.SalesRep_ID == 0)
        {
            order.SalesRep_ID = GetAD_User_ID();
        }

        //
        if (importOrder.AD_OrgTrx_ID != 0)
        {
            order.AD_OrgTrx_ID = importOrder.AD_OrgTrx_ID;
        }

        if (importOrder.C_Activity_ID != 0)
        {
            order.C_Activity_ID = importOrder.C_Activity_ID;
        }

        if (importOrder.C_Campaign_ID != 0)
        {
            order.C_Campaign_ID = importOrder.C_Campaign_ID;
        }

        if (importOrder.C_Project_ID != 0)
        {
            order.C_Project_ID = importOrder.C_Project_ID;
        }

        //
        if (importOrder.DateOrdered is not null)
        {
            order.DateOrdered = importOrder.DateOrdered;
        }

        if (importOrder.DateAcct is not null)
        {
            order.DateAcct = importOrder.DateAcct;
        }

        // Set Order Source
        if (importOrder.C_OrderSourceValue is not null)
        {
            order.C_OrderSource_ID = importOrder.C_OrderSource_ID;
        }

        if (order.Is_Changed())
        {
            order.SaveEx();
        }
    }

    /// <summary>
    /// Get or Create Order.
    /// </summary>
    /// <remarks>Java wraps the result in <c>Option</c>; the <c>getOrCreateOrder</c> option is always a <c>Some</c>
    /// because <c>createOrder</c> never returns <see langword="null"/>, so the order is returned directly.</remarks>
    /// <param name="ctx">Context.</param>
    /// <param name="organizationId">Organization ID.</param>
    /// <param name="documentNo">DocumentNo.</param>
    /// <param name="documentTypeId">DocumentType ID.</param>
    /// <param name="partnerId">Partner ID.</param>
    /// <param name="partnerLocationId">Partner Location ID.</param>
    /// <param name="billToId">Bill To ID.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The order.</returns>
    private X_C_Order GetOrCreateOrder(
        IDictionary<string, object?> ctx,
        int organizationId,
        string? documentNo,
        int documentTypeId,
        int partnerId,
        int partnerLocationId,
        int billToId,
        string? trxName)
        => GetOrder(ctx, organizationId, documentNo, documentTypeId, partnerId, partnerLocationId, billToId, trxName)
           ?? CreateOrder(ctx, organizationId, documentNo, documentTypeId, partnerId, partnerLocationId, billToId, trxName);

    /// <summary>
    /// Get Order.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="organizationId">Organization ID.</param>
    /// <param name="documentNo">DocumentNo.</param>
    /// <param name="documentTypeId">DocumentType ID.</param>
    /// <param name="partnerId">PartnerId.</param>
    /// <param name="partnerLocationId">Partner Location ID.</param>
    /// <param name="billToId">Bill To ID.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The order, or <see langword="null"/>.</returns>
    private X_C_Order? GetOrder(
        IDictionary<string, object?> ctx,
        int organizationId,
        string? documentNo,
        int documentTypeId,
        int partnerId,
        int partnerLocationId,
        int billToId,
        string? trxName)
    {
        var whereClause =
            X_C_Order.COLUMNNAME_AD_Org_ID + " = ? AND " +
            X_C_Order.COLUMNNAME_DocumentNo + " = ? AND " +
            X_C_Order.COLUMNNAME_C_DocType_ID + " = ? AND " +
            X_C_Order.COLUMNNAME_C_BPartner_ID + " = ? AND " +
            X_C_Order.COLUMNNAME_C_BPartner_Location_ID + " = ? AND " +
            X_C_Order.COLUMNNAME_Bill_BPartner_ID + " = ? AND " +
            X_C_Order.COLUMNNAME_DocStatus + " IN ( ? , ? ) ";
        return new Query(ctx, X_C_Order.Table_Name, whereClause, trxName)
            .SetClient_ID()
            .SetParameters(
                organizationId,
                documentNo,
                documentTypeId,
                partnerId,
                partnerLocationId,
                billToId,
                DocAction.STATUS_Drafted,
                DocAction.STATUS_InProgress
            )
            .First<X_C_Order>();
    }

    /// <summary>
    /// Create Order.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="organizationId">Organization ID.</param>
    /// <param name="documentNo">DocumentNo.</param>
    /// <param name="documentTypeId">Document Type ID.</param>
    /// <param name="partnerId">Partner ID.</param>
    /// <param name="partnerLocationId">Partner Location ID.</param>
    /// <param name="billToId">Bill To ID.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>Order.</returns>
    private X_C_Order CreateOrder(
        IDictionary<string, object?> ctx,
        int organizationId,
        string? documentNo,
        int documentTypeId,
        int partnerId,
        int partnerLocationId,
        int billToId,
        string? trxName)
    {
        var order = NewOrder(trxName);
        order.AD_Org_ID = organizationId;
        order.C_DocTypeTarget_ID = documentTypeId;
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_C_DocType_ID, documentTypeId);
        if (documentNo is not null)
        {
            order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_DocumentNo, documentNo);
        }

        //	Ship Partner
        order.C_BPartner_ID = partnerId;
        order.C_BPartner_Location_ID = partnerLocationId;
        order.Bill_BPartner_ID = billToId;
        order.SaveEx();
        ordersImported[order.C_Order_ID] = true;
        return order;
    }

    /// <summary>
    /// Creates a new order with the defaults of <c>MOrder(ctx, 0, trxName)</c>.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MOrder(ctx, 0, trxName)</c>: <c>MOrder</c> is not on disk, so the row is a generated
    /// <see cref="X_C_Order"/> and the constructor defaults are written here. Columns the generated class emits
    /// getter-only are written with <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.
    /// </remarks>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The new order, unsaved.</returns>
    private X_C_Order NewOrder(string? trxName)
    {
        var order = new X_C_Order(GetCtx(), 0, trxName);
        order.DocStatus = DocAction.STATUS_Drafted;
        order.DocAction = DocAction.ACTION_Prepare;
        //
        order.DeliveryRule = DeliveryRuleAvailability;
        order.FreightCostRule = FreightCostRuleFreightIncluded;
        order.InvoiceRule = InvoiceRuleImmediate;
        order.PaymentRule = PaymentRuleOnCredit;
        order.PriorityRule = PriorityRuleMedium;
        order.DeliveryViaRule = DeliveryViaRulePickup;
        //
        order.IsDiscountPrinted = "N";
        order.IsSelected = "N";
        order.IsTaxIncluded = "N";
        order.IsSOTrx = "Y";
        order.IsDropShip = "N";
        order.SendEMail = "N";
        //
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsApproved, "N");
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsPrinted, "N");
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsCreditApproved, "N");
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsDelivered, "N");
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsInvoiced, "N");
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_IsTransferred, "N");
        order.IsSelfService = "N";
        //
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_Processed, "N");
        order.Processing = "N";
        order.Posted = "N";

        var now = DateTime.Now;
        order.DateAcct = now;
        order.DatePromised = now;
        order.DateOrdered = now;

        order.FreightAmt = 0m;
        order.ChargeAmt = 0m;
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_TotalLines, 0m);
        order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_GrandTotal, 0m);
        return order;
    }

    /// <summary>
    /// Creates a new order line with the defaults of <c>MOrderLine(MOrder)</c> (which calls <c>setOrder</c>).
    /// </summary>
    /// <remarks>
    /// Substitution for <c>new MOrderLine(order)</c>: <c>MOrderLine</c> is not on disk, so the row is a generated
    /// <see cref="X_C_OrderLine"/> and the constructor/<c>setOrder</c> values are written here (client/org, order,
    /// business partner, partner location, warehouse, dates, currency). <c>C_Order_ID</c>, <c>C_BPartner_ID</c> and
    /// <c>C_Currency_ID</c> are getter-only in the generated class.
    /// </remarks>
    /// <param name="order">Parent order.</param>
    /// <returns>The new order line, unsaved.</returns>
    private X_C_OrderLine NewOrderLine(X_C_Order order)
    {
        var line = new X_C_OrderLine(GetCtx(), 0, order.Get_TrxName());
        line.SetClientOrg(order);
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_Order_ID, order.C_Order_ID);
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_BPartner_ID, order.C_BPartner_ID);
        line.C_BPartner_Location_ID = order.C_BPartner_Location_ID;
        line.M_Warehouse_ID = order.M_Warehouse_ID;
        line.DateOrdered = order.DateOrdered;
        line.DatePromised = order.DatePromised;
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_Currency_ID, order.C_Currency_ID);
        return line;
    }

    /// <summary>
    /// Create Order Line.
    /// </summary>
    /// <param name="importOrder">Import Order.</param>
    /// <param name="order">Order.</param>
    /// <returns>Order Line.</returns>
    private X_C_OrderLine CreateOrderLine(X_I_Order importOrder, X_C_Order order)
    {
        var line = NewOrderLine(order);
        if (importOrder.M_Product_ID != 0)
        {
            SetLineProduct(line, importOrder.M_Product_ID);
        }

        if (importOrder.C_Charge_ID != 0)
        {
            line.C_Charge_ID = importOrder.C_Charge_ID;
        }

        SetLineQty(line, importOrder.QtyOrdered);
        //	Gap: line.setPrice() (price-list price via MProductPricing) is not reproduced; see the type remarks.
        var priceActual = importOrder.PriceActual ?? 0m;
        if (priceActual != 0m)
        {
            SetLinePrice(line, priceActual);
        }

        if (importOrder.C_Tax_ID != 0)
        {
            line.C_Tax_ID = importOrder.C_Tax_ID;
        }
        else
        {
            //	Gap: line.setTax() (default tax via Tax.get) is not reproduced; see the type remarks.
        }

        if (importOrder.FreightAmt is decimal freightAmt)
        {
            line.FreightAmt = freightAmt;
        }

        if (importOrder.LineDescription is not null)
        {
            line.Description = importOrder.LineDescription;
        }

        line.SaveEx();
        return line;
    }

    /// <summary>
    /// Sets the product (and product UOM) of an order line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MOrderLine.setM_Product_ID(int, true)</c> / <c>setProduct(MProduct)</c>: the product ID is
    /// written, <c>C_UOM_ID</c> is read from <c>M_Product</c> (generic read; <c>C_UOM_ID</c> is getter-only in the
    /// generated class) and <c>M_AttributeSetInstance_ID</c> is reset to 0, exactly as Java's <c>setProduct</c> does.
    /// </remarks>
    /// <param name="line">Order line.</param>
    /// <param name="m_Product_ID">Product.</param>
    private void SetLineProduct(X_C_OrderLine line, int m_Product_ID)
    {
        line.M_Product_ID = m_Product_ID;
        var uomId = DB.GetSQLValueEx(line.Get_TrxName(),
            "SELECT C_UOM_ID FROM M_Product WHERE M_Product_ID=?", m_Product_ID);
        if (uomId > 0)
        {
            line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_C_UOM_ID, uomId);
        }

        line.M_AttributeSetInstance_ID = 0;
    }

    /// <summary>
    /// Sets the quantity of an order line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MOrderLine.setQty(BigDecimal)</c> (which sets <c>QtyEntered</c> then <c>QtyOrdered</c>): the
    /// UOM precision rounding needs <c>MUOM</c>/<c>MProduct</c> precision and is not reproduced, so the imported
    /// quantity is written unscaled.
    /// </remarks>
    /// <param name="line">Order line.</param>
    /// <param name="qty">Quantity.</param>
    private static void SetLineQty(X_C_OrderLine line, decimal? qty)
    {
        line.QtyEntered = qty;
        line.QtyOrdered = line.QtyEntered;
    }

    /// <summary>
    /// Sets the price of an order line.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MOrderLine.setPrice(BigDecimal)</c> (which sets <c>PriceEntered</c> then
    /// <c>PriceActual</c>); <c>PriceActual</c> is getter-only in the generated class.
    /// </remarks>
    /// <param name="line">Order line.</param>
    /// <param name="price">Price.</param>
    private static void SetLinePrice(X_C_OrderLine line, decimal price)
    {
        line.PriceEntered = price;
        line.Set_ValueOfColumn(X_C_OrderLine.COLUMNNAME_PriceActual, price);
    }

    /// <summary>
    /// Apply Document Action.
    /// </summary>
    /// <remarks>
    /// Substitution for the Java loop calling <c>order.processIt(getDocAction())</c>: <c>MOrder</c> is the
    /// <c>DocAction</c> implementation and is not on disk, and <see cref="DocumentEngine"/> cannot drive a generated
    /// <see cref="X_C_Order"/> row, so the action is stored in the <c>DocAction</c> column instead of being executed.
    /// </remarks>
    private void ApplyDocumentAction()
    {
        if (global::Compiere.Util.Util.IsEmpty(GetDocAction()))
        {
            return;
        }

        foreach (var entryOrder in ordersImported)
        {
            if (!entryOrder.Value)
            {
                continue;
            }

            Trx.Run(trxName =>
            {
                var order = new X_C_Order(GetCtx(), entryOrder.Key, trxName);
                order.Set_ValueOfColumn(X_C_Order.COLUMNNAME_DocAction, GetDocAction());
                order.SaveEx();
            });
        }
    }

    /// <summary>
    /// Get Order Import By DocumentNo.
    /// </summary>
    /// <returns>List with Order Import.</returns>
    /// <remarks>The Java <c>DB.runResultSetFunction</c>/<c>ResultSetIterable</c> becomes the same select read into a
    /// list; the boolean parameters are bound as <c>"N"</c> (see <see cref="FlagText"/>).</remarks>
    private List<OrderImportRow> GetOrderImportByDocumentNo()
    {
        var whereClause = "I_IsImported = ? AND (Processing = ? OR Processing IS NULL ) " + GetClientCheck();
        var orderBy = "ORDER BY AD_Org_Id , C_BPartner_ID, BillTo_ID, C_BPartner_Location_ID , C_DocType_ID , DocumentNo , I_Order_ID";
        var sql = "SELECT  I_Order_ID , AD_Org_ID , C_BPartner_ID , C_BPartner_Location_ID , BillTo_ID  , C_DocType_ID , DocumentNo FROM "
                  + X_I_Order.Table_Name + " WHERE " + whereClause + orderBy;
        var rows = new List<OrderImportRow>();
        using var statement = DB.PrepareStatement(sql, WithClientParameters(FlagText(false), FlagText(false)), null);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            rows.Add(new OrderImportRow(
                GetInt32OrZero(reader, 0),   // I_Order_ID
                GetInt32OrZero(reader, 1),   // AD_Org_ID
                GetInt32OrZero(reader, 2),   // C_BPartner_ID
                GetInt32OrZero(reader, 3),   // C_BPartner_Location_ID
                GetInt32OrZero(reader, 4),   // BillTo_ID
                GetInt32OrZero(reader, 5),   // C_DocType_ID
                reader.IsDBNull(6) ? null : reader.GetString(6)));   // DocumentNo
        }

        return rows;
    }

    /// <summary>
    /// Reads an integer column, treating SQL <c>NULL</c> as 0 (as Java's <c>ResultSet.getInt</c> does).
    /// </summary>
    /// <param name="reader">Reader.</param>
    /// <param name="index">Column index.</param>
    /// <returns>The value or 0.</returns>
    /// <remarks>The ADempiere ID columns are <c>numeric</c> in the database, so the value is converted from
    /// <see cref="DbDataReader.GetValue(int)"/> instead of using <see cref="DbDataReader.GetInt32(int)"/>.</remarks>
    private static int GetInt32OrZero(DbDataReader reader, int index)
        => reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index));

    /// <summary>
    /// Get Import OrderIds For Partner Not Exists.
    /// </summary>
    /// <returns>I_Order_ID[].</returns>
    private int[] GetImportOrderIdsForPartnerNotExists()
    {
        var whereClause = "I_IsImported = ? AND C_BPartner_ID IS NULL " + GetClientCheck();
        return new Query(GetCtx(), X_I_Order.Table_Name, whereClause, null)
            .SetParameters(WithClientParameters(FlagText(false)).ToArray())
            .GetIDsAsList()
            .ToArray();
    }

    /// <summary>
    /// Get Valid Import Order.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="importOrderId">Import Order Id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The import order, or <see langword="null"/>.</returns>
    private X_I_Order? GetValidImportOrder(IDictionary<string, object?> ctx, int importOrderId, string? trxName)
    {
        var importOrder = new X_I_Order(ctx, importOrderId, trxName);
        if (importOrder.BPartnerValue is null)
        {
            if (importOrder.EMail is not null)
            {
                importOrder.BPartnerValue = importOrder.EMail;
            }
            else if (importOrder.Name is not null)
            {
                importOrder.BPartnerValue = importOrder.Name;
            }
            else
            {
                return null;
            }
        }

        if (importOrder.Name is null)
        {
            if (importOrder.ContactName is not null)
            {
                importOrder.Name = importOrder.ContactName;
            }
            else
            {
                importOrder.Name = importOrder.BPartnerValue;
            }
        }

        return importOrder;
    }

    /// <summary>
    /// Create Partner.
    /// </summary>
    private void CreatePartner()
    {
        //	-- New BPartner ---------------------------------------------------
        //	Go through Order Records w/o C_BPartner_ID
        foreach (var importOrderId in GetImportOrderIdsForPartnerNotExists())
        {
            Trx.Run(trxName =>
            {
                var importOrder = GetValidImportOrder(GetCtx(), importOrderId, trxName);
                if (importOrder is null)
                {
                    return;
                }

                //	BPartner
                var partner = GetBusinessPartner(importOrder.BPartnerValue);
                try
                {
                    if (partner is null)
                    {
                        partner = new X_C_BPartner(GetCtx(), 0, trxName);
                        partner.SetClientOrg(importOrder.AD_Client_ID, importOrder.AD_Org_ID);
                        partner.Value = importOrder.BPartnerValue;
                        partner.Name = importOrder.Name;
                        partner.SaveEx();
                    }

                    importOrder.C_BPartner_ID = partner.C_BPartner_ID;

                    //	BP Location
                    X_C_BPartner_Location? partnerLocation = null;
                    var partnerLocations = GetPartnerLocations(partner.C_BPartner_ID, trxName);
                    for (var i = 0; partnerLocation is null && i < partnerLocations.Count; i++)
                    {
                        if (importOrder.C_BPartner_Location_ID == partnerLocations[i].C_BPartner_Location_ID)
                        {
                            partnerLocation = partnerLocations[i];
                        }

                        //	Same Location ID
                        else if (importOrder.C_Location_ID == partnerLocations[i].C_Location_ID)
                        {
                            partnerLocation = partnerLocations[i];
                        }

                        //	Same Location Info
                        else if (importOrder.C_Location_ID == 0)
                        {
                            var loc = new MLocation(GetCtx(), partnerLocations[i].C_Location_ID, trxName);
                            if (loc.Equals(importOrder.C_Country_ID, importOrder.C_Region_ID,
                                    importOrder.Postal, "", importOrder.City,
                                    importOrder.Address1, importOrder.Address2))
                            {
                                partnerLocation = partnerLocations[i];
                            }
                        }
                    }

                    if (partnerLocation is null)
                    {
                        //	New Location
                        var location = new MLocation(GetCtx(), 0, trxName);
                        location.Address1 = importOrder.Address1;
                        location.Address2 = importOrder.Address2;
                        location.City = importOrder.City;
                        location.Postal = importOrder.Postal;
                        if (importOrder.C_Region_ID != 0)
                        {
                            location.SetC_Region_ID(importOrder.C_Region_ID);
                        }

                        location.SetC_Country_ID(importOrder.C_Country_ID);
                        location.SaveEx();
                        //
                        partnerLocation = NewPartnerLocation(partner, trxName);
                        partnerLocation.C_Location_ID = location.C_Location_ID;
                        partnerLocation.SaveEx();
                    }

                    importOrder.C_Location_ID = partnerLocation.C_Location_ID;
                    importOrder.BillTo_ID = partnerLocation.C_BPartner_Location_ID;
                    importOrder.C_BPartner_Location_ID = partnerLocation.C_BPartner_Location_ID;

                    //	User/Contact
                    if (importOrder.ContactName is not null
                        || importOrder.EMail is not null
                        || importOrder.Phone is not null)
                    {
                        var users = MUser.GetOfBPartner(GetCtx(), partner.C_BPartner_ID, trxName);
                        MUser? user = null;
                        for (var i = 0; user is null && i < users.Length; i++)
                        {
                            var name = users[i].Name;
                            if (string.Equals(name, importOrder.ContactName, StringComparison.Ordinal)
                                || string.Equals(name, importOrder.Name, StringComparison.Ordinal))
                            {
                                user = users[i];
                                importOrder.AD_User_ID = user.AD_User_ID;
                            }
                        }

                        if (user is null)
                        {
                            user = new MUser(partner);
                            if (importOrder.ContactName is null)
                            {
                                user.Name = importOrder.Name;
                            }
                            else
                            {
                                user.Name = importOrder.ContactName;
                            }

                            user.SetEMail(importOrder.EMail);
                            user.Phone = importOrder.Phone;
                            if (user.Save())
                            {
                                importOrder.AD_User_ID = user.AD_User_ID;
                            }
                        }
                    }

                    importOrder.SaveEx();
                }
                catch (Exception exception)
                {
                    importOrder.I_IsImported = "N";
                    importOrder.I_ErrorMsg = exception.Message;
                    importOrder.SaveEx();
                }
            });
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

    /// <summary>
    /// Set Client Info.
    /// </summary>
    private void SetClientInfo()
    {
        //	Set Client, Org, IsActive, Created/Updated
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET AD_Client_ID = COALESCE (AD_Client_ID," +
                      GetClientId() + "),"
                      + " AD_Org_ID = COALESCE (AD_Org_ID," +
                      GetOrgId() + "),"
                      + " IsActive = COALESCE (IsActive, 'Y'),"
                      + " Created = COALESCE (Created, SysDate),"
                      + " CreatedBy = COALESCE (CreatedBy, 0),"
                      + " Updated = COALESCE (Updated, SysDate),"
                      + " UpdatedBy = COALESCE (UpdatedBy, 0),"
                      + " I_ErrorMsg = ' ',"
                      + " I_IsImported = 'N' "
                      + "WHERE I_IsImported <> ?  OR I_IsImported IS NULL ";
            //	Java binds only the boolean here (no client parameters).
            var no = DB.ExecuteUpdateEx(sql, new List<object?> { FlagText(true) }, trxName);
            log.Info("Reset=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid Org.
    /// </summary>
    private void SetErrorWithInvalidOrg()
    {
        //Update Invalid Org
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                      + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID = ? "
                      + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary= ?  OR oo.IsActive = ? )))"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql,
                WithClientParameters(0, FlagText(true), FlagText(false), FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Org=" + no);
            }
        });
    }

    /// <summary>
    /// Set DocumentType.
    /// </summary>
    private void SetDocumentType()
    {
        //	Document Type - PO - SO
        Trx.Run(trxName =>
        {
            //	PO Document Type Name
            var setPODocumentTypeId = "UPDATE I_Order o "    //	PO Document Type Name
                                      + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                      + " AND d.DocBaseType = ?  AND o.AD_Client_ID=d.AD_Client_ID) "
                                      + "WHERE C_DocType_ID IS NULL AND IsSOTrx = ?  AND DocTypeName IS NOT NULL AND I_IsImported <> ? " +
                                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(setPODocumentTypeId,
                WithClientParameters("POO", FlagText(false), FlagText(true)), trxName);
            log.Fine("Set PO DocType=" + no);
            //	SO Document Type Name
            var setSODocumentTypeId = "UPDATE I_Order o "    //	SO Document Type Name
                                      + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                      + " AND d.DocBaseType = ? AND o.AD_Client_ID=d.AD_Client_ID) "
                                      + "WHERE C_DocType_ID IS NULL AND IsSOTrx = ? AND DocTypeName IS NOT NULL AND I_IsImported <> ? " +
                                      GetClientCheck();
            no = DB.ExecuteUpdateEx(setSODocumentTypeId,
                WithClientParameters("SOO", FlagText(true), FlagText(true)), trxName);

            log.Fine("Set SO DocType=" + no);
            //+ "WHERE C_DocType_ID IS NULL AND IsSOTrx IS NULL AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").append (getClientCheck());
            var setDocumentTypeId = "UPDATE I_Order o "
                                    + "SET C_DocType_ID=(SELECT C_DocType_ID FROM C_DocType d WHERE d.Name=o.DocTypeName"
                                    + " AND d.DocBaseType IN ( ? , ? ) AND o.AD_Client_ID=d.AD_Client_ID) "
                                    //+ "WHERE C_DocType_ID IS NULL AND IsSOTrx IS NULL AND DocTypeName IS NOT NULL AND I_IsImported<>'Y'").append (getClientCheck());
                                    + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL AND I_IsImported <> ? " +
                                    GetClientCheck();
            no = DB.ExecuteUpdateEx(setDocumentTypeId,
                WithClientParameters("SOO", "POO", FlagText(true)), trxName);
            log.Fine("Set DocType=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid DocumentType Name.
    /// </summary>
    private void SetErrorWithInvalidDocumentTypeName()
    {
        Trx.Run(trxName =>
        {
            //	Error Invalid Doc Type Name
            var sql = "UPDATE I_Order "    //	Error Invalid Doc Type Name
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid DocTypeName, ' "
                      + "WHERE C_DocType_ID IS NULL AND DocTypeName IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid DocTypeName=" + no);
            }
        });
    }

    /// <summary>
    /// Set DocumentType Default.
    /// </summary>
    private void SetDocumentTypeDefault()
    {
        //	DocType Default
        Trx.Run(trxName =>
        {
            //	Default PO
            var setPODocumentTypeDefault = "UPDATE I_Order o "    //	Default PO
                                           + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault = ? "
                                           + " AND d.DocBaseType = ? AND o.AD_Client_ID=d.AD_Client_ID) "
                                           + "WHERE C_DocType_ID IS NULL AND IsSOTrx = ? AND I_IsImported <> ? " +
                                           GetClientCheck();
            var no = DB.ExecuteUpdateEx(setPODocumentTypeDefault,
                WithClientParameters(FlagText(true), "POO", FlagText(false), FlagText(true)), trxName);
            log.Fine("Set PO Default DocType=" + no);
            //	Default SO
            var setSODocumentTypeDefault = "UPDATE I_Order o "    //	Default SO
                                           + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault = ? "
                                           + " AND d.DocBaseType = ? AND o.AD_Client_ID=d.AD_Client_ID) "
                                           + "WHERE C_DocType_ID IS NULL AND IsSOTrx = ? AND I_IsImported <> ? " +
                                           GetClientCheck();
            no = DB.ExecuteUpdateEx(setSODocumentTypeDefault,
                WithClientParameters(FlagText(true), "SOO", FlagText(true), FlagText(true)), trxName);
            log.Fine("Set SO Default DocType=" + no);
            var setDocumentTypeDefault = "UPDATE I_Order o "
                                         + "SET C_DocType_ID=(SELECT MAX(C_DocType_ID) FROM C_DocType d WHERE d.IsDefault = ? "
                                         + " AND d.DocBaseType IN( ? , ? ) AND o.AD_Client_ID=d.AD_Client_ID) "
                                         + "WHERE C_DocType_ID IS NULL AND IsSOTrx IS NULL AND I_IsImported<> ? " +
                                         GetClientCheck();
            no = DB.ExecuteUpdateEx(setDocumentTypeDefault,
                WithClientParameters(FlagText(true), "SOO", "POO", FlagText(true)), trxName);
            log.Fine("Set Default DocType=" + no);
        });
    }

    /// <summary>
    /// Set Error DocumentType Default.
    /// </summary>
    private void SetErrorDocumentTypeDefault()
    {
        Trx.Run(trxName =>
        {
            // No DocType
            var sql = "UPDATE I_Order "    // No DocType
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No DocType, ' "
                      + "WHERE C_DocType_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No DocType=" + no);
            }
        });
    }

    /// <summary>
    /// Set Is SOTrx.
    /// </summary>
    private void SetIsSOTrx()
    {
        //	Set IsSOTrx
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o SET IsSOTrx='Y' "
                      + "WHERE EXISTS (SELECT * FROM C_DocType d WHERE o.C_DocType_ID=d.C_DocType_ID AND d.DocBaseType='SOO' AND o.AD_Client_ID=d.AD_Client_ID)"
                      + " AND C_DocType_ID IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set IsSOTrx=Y=" + no);
            var setPOTrx = "UPDATE I_Order o SET IsSOTrx='N' "
                           + "WHERE EXISTS (SELECT * FROM C_DocType d WHERE o.C_DocType_ID=d.C_DocType_ID AND d.DocBaseType='POO' AND o.AD_Client_ID=d.AD_Client_ID)"
                           + " AND C_DocType_ID IS NOT NULL"
                           + " AND I_IsImported <> ? " +
                           GetClientCheck();
            no = DB.ExecuteUpdateEx(setPOTrx, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set IsSOTrx=N=" + no);
        });
    }

    /// <summary>
    /// Set Price List.
    /// </summary>
    private void SetPriceList()
    {
        //	Price List
        Trx.Run(trxName =>
        {
            var setDefaultCurrencyPriceListId = "UPDATE I_Order o "
                                                + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p WHERE p.IsDefault = ?"
                                                + " AND p.C_Currency_ID=o.C_Currency_ID AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                                + "WHERE M_PriceList_ID IS NULL AND I_IsImported <> ? " +
                                                GetClientCheck();
            var no = DB.ExecuteUpdateEx(setDefaultCurrencyPriceListId,
                WithClientParameters(FlagText(true), FlagText(true)), trxName);
            log.Fine("Set Default Currency PriceList=" + no);
            var setDefaultPriceListId = "UPDATE I_Order o "
                                        + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p WHERE p.IsDefault = ? "
                                        + " AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                        + "WHERE M_PriceList_ID IS NULL AND C_Currency_ID IS NULL AND I_IsImported<> ? " +
                                        GetClientCheck();
            no = DB.ExecuteUpdateEx(setDefaultPriceListId,
                WithClientParameters(FlagText(true), FlagText(true)), trxName);
            log.Fine("Set Default PriceList=" + no);
            var setCurrencyPriceList = "UPDATE I_Order o "
                                       + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p "
                                       + " WHERE p.C_Currency_ID=o.C_Currency_ID AND p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                                       + "WHERE M_PriceList_ID IS NULL AND I_IsImported <> ?" +
                                       GetClientCheck();
            no = DB.ExecuteUpdateEx(setCurrencyPriceList, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Currency PriceList=" + no);
            var setPriceList = "UPDATE I_Order o "
                               + "SET M_PriceList_ID=(SELECT MAX(M_PriceList_ID) FROM M_PriceList p "
                               + " WHERE p.IsSOPriceList=o.IsSOTrx AND o.AD_Client_ID=p.AD_Client_ID) "
                               + "WHERE M_PriceList_ID IS NULL AND C_Currency_ID IS NULL AND I_IsImported <> ? " +
                               GetClientCheck();
            no = DB.ExecuteUpdateEx(setPriceList, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set PriceList=" + no);
        });
    }

    /// <summary>
    /// Set Error With Not Exists Price List.
    /// </summary>
    private void SetErrorWithNotExistsPriceList()
    {
        //No PriceList
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No PriceList, ' "
                      + "WHERE M_PriceList_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No PriceList=" + no);
            }
        });
    }

    /// <summary>
    /// Set Order Source.
    /// </summary>
    private void SetOrderSource()
    {
        //Update Order Source
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_OrderSource_ID=(SELECT C_OrderSource_ID FROM C_OrderSource p"
                      + " WHERE o.C_OrderSourceValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                      + "WHERE C_OrderSource_ID IS NULL AND C_OrderSourceValue IS NOT NULL AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Order Source=" + no);
        });
    }

    /// <summary>
    /// Set Error With Not Found Order Source.
    /// </summary>
    private void SetErrorWithNotFoundOrderSource()
    {
        // Set proper error message
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Not Found Order Source, ' "
                      + "WHERE C_OrderSource_ID IS NULL AND C_OrderSourceValue IS NOT NULL AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No OrderSource=" + no);
            }
        });
    }

    /// <summary>
    /// Set Payment Term.
    /// </summary>
    private void SetPaymentTerm()
    {
        //	Payment Term
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_PaymentTerm_ID=(SELECT C_PaymentTerm_ID FROM C_PaymentTerm p"
                      + " WHERE o.PaymentTermValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                      + "WHERE C_PaymentTerm_ID IS NULL AND PaymentTermValue IS NOT NULL AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set PaymentTerm=" + no);
            var setDefaultPaymentTerm = "UPDATE I_Order o "
                                        + "SET C_PaymentTerm_ID=(SELECT MAX(C_PaymentTerm_ID) FROM C_PaymentTerm p"
                                        + " WHERE p.IsDefault = ? AND o.AD_Client_ID=p.AD_Client_ID) "
                                        + "WHERE C_PaymentTerm_ID IS NULL AND o.PaymentTermValue IS NULL AND I_IsImported <> ? " +
                                        GetClientCheck();
            no = DB.ExecuteUpdateEx(setDefaultPaymentTerm,
                WithClientParameters(FlagText(true), FlagText(true)), trxName);
            log.Fine("Set Default PaymentTerm=" + no);
        });
    }

    /// <summary>
    /// Set Error With Not Exists Payment Term.
    /// </summary>
    private void SetErrorWithNotExistsPaymentTerm()
    {
        //Error No Payment Term
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No PaymentTerm, ' "
                      + "WHERE C_PaymentTerm_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No PaymentTerm=" + no);
            }
        });
    }

    /// <summary>
    /// Set Warehouse.
    /// </summary>
    private void SetWarehouse()
    {
        //	Warehouse
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET M_Warehouse_ID=(SELECT MAX(M_Warehouse_ID) FROM M_Warehouse w"
                      + " WHERE o.AD_Client_ID=w.AD_Client_ID AND o.AD_Org_ID=w.AD_Org_ID) "
                      + "WHERE M_Warehouse_ID IS NULL AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);    //	Warehouse for Org
            if (no != 0)
            {
                log.Fine("Set Warehouse=" + no);
            }

            var setClientWarehouse = "UPDATE I_Order o "
                                     + "SET M_Warehouse_ID=(SELECT M_Warehouse_ID FROM M_Warehouse w"
                                     + " WHERE o.AD_Client_ID=w.AD_Client_ID) "
                                     + "WHERE M_Warehouse_ID IS NULL"
                                     + " AND EXISTS (SELECT AD_Client_ID FROM M_Warehouse w WHERE w.AD_Client_ID=o.AD_Client_ID GROUP BY AD_Client_ID HAVING COUNT(*)=1)"
                                     + " AND I_IsImported <> ? " +
                                     GetClientCheck();
            no = DB.ExecuteUpdateEx(setClientWarehouse, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Fine("Set Only Client Warehouse=" + no);
            }
        });
    }

    /// <summary>
    /// Set Error Not Exists Warehouse.
    /// </summary>
    private void SetErrorNotExistsWarehouse()
    {
        //ERR=No Warehouse
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Warehouse, ' "
                      + "WHERE M_Warehouse_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No Warehouse=" + no);
            }
        });
    }

    /// <summary>
    /// Set Partner From Email.
    /// </summary>
    private void SetPartnerFromEmail()
    {
        Trx.Run(trxName =>
        {
            //	BP from EMail
            var sql = "UPDATE I_Order o "
                      + "SET (C_BPartner_ID,AD_User_ID)=(SELECT C_BPartner_ID,AD_User_ID FROM AD_User u"
                      + " WHERE o.EMail=u.EMail AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL) "
                      + "WHERE C_BPartner_ID IS NULL AND EMail IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set BP from EMail=" + no);
        });
    }

    /// <summary>
    /// Set Partner From Contact Name.
    /// </summary>
    private void SetPartnerFromContactName()
    {
        //	BP from ContactName
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET (C_BPartner_ID,AD_User_ID)=(SELECT C_BPartner_ID,AD_User_ID FROM AD_User u"
                      + " WHERE o.ContactName=u.Name AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL) "
                      + "WHERE C_BPartner_ID IS NULL AND ContactName IS NOT NULL"
                      + " AND EXISTS (SELECT Name FROM AD_User u WHERE o.ContactName=u.Name AND o.AD_Client_ID=u.AD_Client_ID AND u.C_BPartner_ID IS NOT NULL GROUP BY Name HAVING COUNT(*)=1)"
                      + " AND I_IsImported <> ?" +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set BP from ContactName=" + no);
        });
    }

    /// <summary>
    /// Set Partner From Value.
    /// </summary>
    private void SetPartnerFromValue()
    {
        //	BP from Value
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_BPartner_ID=(SELECT MAX(C_BPartner_ID) FROM C_BPartner bp"
                      + " WHERE o.BPartnerValue=bp.Value AND o.AD_Client_ID=bp.AD_Client_ID) "
                      + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set BP from Value=" + no);
            //	Default BP
            var setDefaultPartnerFromValue = "UPDATE I_Order o "
                                             + "SET C_BPartner_ID=(SELECT C_BPartnerCashTrx_ID FROM AD_ClientInfo c"
                                             + " WHERE o.AD_Client_ID=c.AD_Client_ID) "
                                             + "WHERE C_BPartner_ID IS NULL AND BPartnerValue IS NULL AND Name IS NULL"
                                             + " AND I_IsImported <> ? " +
                                             GetClientCheck();
            no = DB.ExecuteUpdateEx(setDefaultPartnerFromValue, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Default BP=" + no);
        });
    }

    /// <summary>
    /// Set Existing Location With Exact Match.
    /// </summary>
    private void SetExistingLocationWithExactMatch()
    {
        //	Existing Location ? Exact Match
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET (BillTo_ID,C_BPartner_Location_ID)=(SELECT C_BPartner_Location_ID,C_BPartner_Location_ID"
                      + " FROM C_BPartner_Location bpl INNER JOIN C_Location l ON (bpl.C_Location_ID=l.C_Location_ID)"
                      + " WHERE o.C_BPartner_ID=bpl.C_BPartner_ID AND bpl.AD_Client_ID=o.AD_Client_ID"
                      + " AND DUMP(o.Address1)=DUMP(l.Address1) AND DUMP(o.Address2)=DUMP(l.Address2)"
                      + " AND DUMP(o.City)=DUMP(l.City) AND DUMP(o.Postal)=DUMP(l.Postal)"
                      + " AND o.C_Region_ID=l.C_Region_ID AND o.C_Country_ID=l.C_Country_ID) "
                      + "WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL"
                      + " AND I_IsImported = ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(false)), trxName);
            log.Fine("Found Location=" + no);
            //	Set Bill Location from BPartner
            var setBillToFromPartner = "UPDATE I_Order o "
                                       + "SET BillTo_ID=(SELECT MAX(C_BPartner_Location_ID) FROM C_BPartner_Location l"
                                       + " WHERE l.C_BPartner_ID=o.C_BPartner_ID AND o.AD_Client_ID=l.AD_Client_ID"
                                       + " AND ((l.IsBillTo = ?  AND o.IsSOTrx = ? ) OR (l.IsPayFrom = ? AND o.IsSOTrx = ? ))"
                                       + ") "
                                       + "WHERE C_BPartner_ID IS NOT NULL AND BillTo_ID IS NULL"
                                       + " AND I_IsImported <> ? " +
                                       GetClientCheck();
            no = DB.ExecuteUpdateEx(setBillToFromPartner,
                WithClientParameters(FlagText(true), FlagText(true), FlagText(true), FlagText(false), FlagText(true)),
                trxName);
            log.Fine("Set BP BillTo from BP=" + no);
            //	Set Location from BPartner
            var setPartnerLocationFromPartner = "UPDATE I_Order o "
                                                + "SET C_BPartner_Location_ID=(SELECT MAX(C_BPartner_Location_ID) FROM C_BPartner_Location l"
                                                + " WHERE l.C_BPartner_ID=o.C_BPartner_ID AND o.AD_Client_ID=l.AD_Client_ID"
                                                + " AND ((l.IsShipTo = ? AND o.IsSOTrx = ? ) OR o.IsSOTrx = ? )"
                                                + ") "
                                                + "WHERE C_BPartner_ID IS NOT NULL AND C_BPartner_Location_ID IS NULL"
                                                + " AND I_IsImported <> ? " +
                                                GetClientCheck();
            no = DB.ExecuteUpdateEx(setPartnerLocationFromPartner,
                WithClientParameters(FlagText(true), FlagText(true), FlagText(false), FlagText(true)), trxName);
            log.Fine("Set BP Location from BP=" + no);
        });
    }

    /// <summary>
    /// Set Error With Not Exists Partner Location.
    /// </summary>
    private void SetErrorWithNotExistsPartnerLocation()
    {
        //ERR=No BP Location
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No BP Location, ' "
                      + "WHERE C_BPartner_ID IS NOT NULL AND (BillTo_ID IS NULL OR C_BPartner_Location_ID IS NULL)"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No BP Location=" + no);
            }
        });
    }

    /// <summary>
    /// Set Country.
    /// </summary>
    private void SetCountry()
    {
        //	Set Country
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_Country_ID=(SELECT C_Country_ID FROM C_Country c"
                      + " WHERE o.CountryCode=c.CountryCode AND c.AD_Client_ID IN (0, o.AD_Client_ID)) "
                      + "WHERE C_BPartner_ID IS NULL AND C_Country_ID IS NULL AND CountryCode IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Country=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid Country.
    /// </summary>
    private void SetErrorWithInvalidCountry()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Country, ' "
                      + "WHERE C_BPartner_ID IS NULL AND C_Country_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Country=" + no);
            }
        });
    }

    /// <summary>
    /// Set Region.
    /// </summary>
    private void SetRegion()
    {
        //	Set Region
        Trx.Run(trxName =>
        {
            var setDefaultRegion = "UPDATE I_Order o "
                                   + "Set RegionName=(SELECT MAX(Name) FROM C_Region r"
                                   + " WHERE r.IsDefault='Y' AND r.C_Country_ID=o.C_Country_ID"
                                   + " AND r.AD_Client_ID IN (0, o.AD_Client_ID)) "
                                   + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL AND RegionName IS NULL"
                                   + " AND I_IsImported <> ? " +
                                   GetClientCheck();
            var no = DB.ExecuteUpdateEx(setDefaultRegion, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Region Default=" + no);
            //
            var setRegion = "UPDATE I_Order o "
                            + "Set C_Region_ID=(SELECT C_Region_ID FROM C_Region r"
                            + " WHERE r.Name=o.RegionName AND r.C_Country_ID=o.C_Country_ID"
                            + " AND r.AD_Client_ID IN (0, o.AD_Client_ID)) "
                            + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL AND RegionName IS NOT NULL"
                            + " AND I_IsImported <> ?" +
                            GetClientCheck();
            no = DB.ExecuteUpdateEx(setRegion, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Region=" + no);
        });
    }

    /// <summary>
    /// Set Error With Exists Invalid Region.
    /// </summary>
    private void SetErrorWithExistsInvalidRegion()
    {
        //Invalid Region
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Region, ' "
                      + "WHERE C_BPartner_ID IS NULL AND C_Region_ID IS NULL "
                      + " AND EXISTS (SELECT * FROM C_Country c"
                      + " WHERE c.C_Country_ID=o.C_Country_ID AND c.HasRegion = ? )"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql,
                WithClientParameters(FlagText(true), FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Region=" + no);
            }
        });
    }

    /// <summary>
    /// Set Product.
    /// </summary>
    private void SetProduct()
    {
        //	Product
        Trx.Run(trxName =>
        {
            var setProductFromValue = "UPDATE I_Order o "
                                      + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                      + " WHERE o.ProductValue=p.Value AND o.AD_Client_ID=p.AD_Client_ID) "
                                      + "WHERE M_Product_ID IS NULL AND ProductValue IS NOT NULL"
                                      + " AND I_IsImported <> ? " +
                                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(setProductFromValue, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Product from Value=" + no);
            var setProductIdFromUPC = "UPDATE I_Order o "
                                      + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                      + " WHERE o.UPC=p.UPC AND o.AD_Client_ID=p.AD_Client_ID) "
                                      + "WHERE M_Product_ID IS NULL AND UPC IS NOT NULL"
                                      + " AND I_IsImported <> ?" +
                                      GetClientCheck();
            no = DB.ExecuteUpdateEx(setProductIdFromUPC, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Product from UPC=" + no);
            var setProductIdFromSKU = "UPDATE I_Order o "
                                      + "SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p"
                                      + " WHERE o.SKU=p.SKU AND o.AD_Client_ID=p.AD_Client_ID) "
                                      + "WHERE M_Product_ID IS NULL AND SKU IS NOT NULL"
                                      + " AND I_IsImported <> ? " +
                                      GetClientCheck();
            no = DB.ExecuteUpdateEx(setProductIdFromSKU, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Product fom SKU=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid Product.
    /// </summary>
    private void SetErrorWithInvalidProduct()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Product, ' "
                      + "WHERE M_Product_ID IS NULL AND (ProductValue IS NOT NULL OR UPC IS NOT NULL OR SKU IS NOT NULL)"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Product=" + no);
            }
        });
    }

    /// <summary>
    /// Set Charge.
    /// </summary>
    private void SetCharge()
    {
        //	Charge
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_Charge_ID=(SELECT C_Charge_ID FROM C_Charge c"
                      + " WHERE o.ChargeName=c.Name AND o.AD_Client_ID=c.AD_Client_ID) "
                      + "WHERE C_Charge_ID IS NULL AND ChargeName IS NOT NULL AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Charge=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid Charge.
    /// </summary>
    private void SetErrorWithInvalidCharge()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Charge, ' "
                      + "WHERE C_Charge_ID IS NULL AND (ChargeName IS NOT NULL)"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Charge=" + no);
            }
        });
    }

    /// <summary>
    /// Set Error With Invalid Product And Charge.
    /// </summary>
    private void SetErrorWithInvalidProductAndCharge()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Product and Charge, ' "
                      + "WHERE M_Product_ID IS NOT NULL AND C_Charge_ID IS NOT NULL "
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Product and Charge exclusive=" + no);
            }
        });
    }

    /// <summary>
    /// Set Tax.
    /// </summary>
    private void SetTax()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order o "
                      + "SET C_Tax_ID=(SELECT MAX(C_Tax_ID) FROM C_Tax t"
                      + " WHERE o.TaxIndicator=t.TaxIndicator AND o.AD_Client_ID=t.AD_Client_ID) "
                      + "WHERE C_Tax_ID IS NULL AND TaxIndicator IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            log.Fine("Set Tax=" + no);
        });
    }

    /// <summary>
    /// Set Error With Invalid Tax.
    /// </summary>
    private void SetErrorWithInvalidTax()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Tax, ' "
                      + "WHERE C_Tax_ID IS NULL AND TaxIndicator IS NOT NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Invalid Tax=" + no);
            }
        });
    }

    /// <summary>
    /// Set Error With That Not Exists Partner.
    /// </summary>
    private void SetErrorWithThatNotExistsPartner()
    {
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No BPartner, ' "
                      + "WHERE C_BPartner_ID IS NULL"
                      + " AND I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("No BPartner=" + no);
            }
        });
    }

    /// <summary>
    /// Set Not ImportOrder.
    /// </summary>
    private void SetNotImportOrder()
    {
        //	Set Error to indicator to not imported
        Trx.Run(trxName =>
        {
            var sql = "UPDATE I_Order "
                      + "SET I_IsImported = 'N' , Updated=SysDate "
                      + "WHERE I_IsImported <> ? " +
                      GetClientCheck();
            var no = DB.ExecuteUpdateEx(sql, WithClientParameters(FlagText(true)), trxName);
            if (no != 0)
            {
                log.Warning("Order No Import =" + no);
                AddLog(0, null, no, "@Errors@");
            }
        });
    }

    /// <summary>One row of the <c>I_Order</c> grouping select (Java's <c>Tuple7</c>).</summary>
    /// <param name="I_OrderId">I_Order_ID.</param>
    /// <param name="AD_OrgId">AD_Org_ID.</param>
    /// <param name="C_BPartnerId">C_BPartner_ID.</param>
    /// <param name="C_BPartnerLocationId">C_BPartner_Location_ID.</param>
    /// <param name="BillToId">BillTo_ID.</param>
    /// <param name="C_DocTypeId">C_DocType_ID.</param>
    /// <param name="DocumentNo">DocumentNo.</param>
    private readonly record struct OrderImportRow(
        int I_OrderId,
        int AD_OrgId,
        int C_BPartnerId,
        int C_BPartnerLocationId,
        int BillToId,
        int C_DocTypeId,
        string? DocumentNo);

    /// <summary>The grouping key of the order import (Java's <c>Tuple6</c>).</summary>
    /// <param name="AD_OrgId">AD_Org_ID.</param>
    /// <param name="C_BPartnerId">C_BPartner_ID.</param>
    /// <param name="C_BPartnerLocationId">C_BPartner_Location_ID.</param>
    /// <param name="BillToId">BillTo_ID.</param>
    /// <param name="C_DocTypeId">C_DocType_ID.</param>
    /// <param name="DocumentNo">DocumentNo.</param>
    private readonly record struct OrderImportGroupKey(
        int AD_OrgId,
        int C_BPartnerId,
        int C_BPartnerLocationId,
        int BillToId,
        int C_DocTypeId,
        string? DocumentNo);
}   //	ImportOrder
