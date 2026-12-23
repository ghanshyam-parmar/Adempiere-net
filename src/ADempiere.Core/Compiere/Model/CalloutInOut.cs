using System.Globalization;
using System.Reflection;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Shipment/Receipt Callouts.
/// Port of <c>org.compiere.model.CalloutInOut</c> (688 Java lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Base class</b>: Java extends <c>CalloutEngine</c>. Neither <c>org.compiere.model.Callout</c>
/// nor <c>org.compiere.model.CalloutEngine</c> is ported (the ported <c>GridTab.ProcessCallout</c> documents the same
/// gap), so this class has no base class — exactly like the ported <see cref="CalloutOrder"/>/
/// <see cref="CalloutInvoice"/>. Its public <see cref="Start"/> reproduces
/// <c>CalloutEngine.start(Properties, String, int, GridTab, GridField, Object, Object)</c> — including the reflective
/// method lookup, the 5/6-argument contract and the exception-to-message conversion — and has exactly the signature the
/// ported <c>GridTab.ProcessCallout</c> locates by reflection
/// (<c>(IDictionary&lt;string,object?&gt;, string, int, GridTab, GridField, object?, object?)</c>).</description></item>
/// <item><description><b>Method names</b>: every ported member is PascalCase, while Java's callout names (and the
/// <c>AD_Column.Callout</c> strings, e.g. <c>org.compiere.model.CalloutInOut.docType</c>) are lowerCamelCase.
/// <see cref="Start"/> therefore tries the Java name and then its PascalCase form (<c>docType</c> →
/// <see cref="DocType"/>). <c>CalloutEngine.getMethod</c>'s "invalid no of arguments" check is kept.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context reads use the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c>/<c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with
/// <see cref="Env.TAB_INFO"/>, exactly the Java calls. The window-level <c>setContext</c>/<c>getContextAsDate</c> reads
/// keep their private helpers with the Java bodies (the same approach the ported <see cref="CalloutOrder"/> takes).</description></item>
/// <item><description><b>Absent model members</b>: <c>MSequence.getPreliminaryNoByYear</c> is not part of the ported
/// (static) <see cref="MSequence"/>, which only exposes <c>GetNextID</c>; <see cref="GetPreliminaryNoByYear"/> reproduces
/// its Java body. <c>Env.ZERO</c> is written as <c>0m</c> (the ported <see cref="Env"/> declares no <c>ZERO</c>).
/// The Java generated <c>DOCACTION_*</c> constants are not emitted by the C# generator, so the callout's literal action
/// values are written as the literal strings Java's constants hold.</description></item>
/// <item><description><b>Numeric types</b>: <c>BigDecimal</c> → <see cref="decimal"/>?,
/// <c>RoundingMode.HALF_UP</c> → <see cref="MidpointRounding.AwayFromZero"/> through
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/>, <c>Timestamp</c> → <see cref="DateTime"/>?,
/// <c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> with
/// <see cref="DbDataReader"/> and the JDBC-semantics accessors of <see cref="JdbcRead"/> (JDBC's 1-based column indexes
/// become 0-based, <c>rs.wasNull()</c> becomes <c>rs.IsDBNull(ordinal)</c>).</description></item>
/// <item><description><b>Null handling</b>: where Java's <c>String.equals(...)</c> on a result-set/context value would
/// raise an NPE on a null (e.g. <c>rs.getString("DocBaseType").equals("MMS")</c>), the port compares with
/// <c>==</c>/<see cref="string.Equals(string?, string?, StringComparison)"/>, which treats null as "not equal" — the
/// same result for every non-null value. The Java <c>(BigDecimal)mTab.getValue(...)</c> casts fall back to <c>0m</c>
/// (Java would throw a ClassCastException on null) and <c>((Integer)value).intValue()</c> becomes
/// <c>value as int? ?? 0</c>.</description></item>
/// </list>
/// </remarks>
public class CalloutInOut
{
    /// <summary>Logger (Java <c>CalloutEngine.log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(CalloutInOut));

    /// <summary>The tab being processed (Java <c>CalloutEngine.m_mTab</c>; only <see cref="IsCalloutActive"/> needs
    /// it).</summary>
    private GridTab? m_mTab;

    /// <summary>
    /// Start Callout (Java <c>CalloutEngine.start</c>, which implements <c>Callout.start</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="methodName">Method name, as listed in the callout definition.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <exception cref="ArgumentException">No method name, or the method does not exist / has a wrong argument count.</exception>
    public string? Start(IDictionary<string, object?> ctx, string methodName, int windowNo,
        GridTab mTab, GridField mField, object? value, object? oldValue)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        m_mTab = mTab;

        //
        string? retValue = "";
        var msg = new StringBuilder(methodName).Append(" - ")
            .Append(mField.GetColumnName())
            .Append('=').Append(value)
            .Append(" (old=").Append(oldValue)
            .Append(") {active=").Append(IsCalloutActive()).Append('}');
        if (!IsCalloutActive())
        {
            Log.Info(msg.ToString());
        }

        // Find Method
        var method = GetMethod(methodName);
        if (method is null)
        {
            throw new ArgumentException("Method not found: " + methodName);
        }

        var argLength = method.GetParameters().Length;
        if (argLength is not (5 or 6))
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        // Call Method
        try
        {
            object?[] args = argLength == 6
                ? [ctx, windowNo, mTab, mField, value, oldValue]
                : [ctx, windowNo, mTab, mField, value];
            retValue = (string?)method.Invoke(this, args);
        }
        catch (Exception e)
        {
            var ex = e.InnerException ?? e; // Java: InvocationTargetException.getCause()
            Log.Log(LogLevel.Severe, "start: " + methodName, ex);
            // Java: retValue = ex.getLocalizedMessage(); if (retValue == null) retValue = ex.toString();
            retValue = ex.Message;
        }
        finally
        {
            m_mTab = null;
        }

        return retValue;
    }

    /// <summary>
    /// C_Order - Order Defaults.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Order(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        var cOrderId = value as int?;
        if (cOrderId is not { } orderId || orderId == 0)
        {
            return "";
        }

        //	No Callout Active to fire dependent values
        if (IsCalloutActive()) //	prevent recursive
        {
            return "";
        }

        //	Get Details
        var order = new MOrder(ctx, orderId, null);
        if (order.GetID() != 0)
        {
            mTab.SetValue("DateOrdered", order.DateOrdered);
            mTab.SetValue("POReference", order.POReference);
            mTab.SetValue("AD_Org_ID", order.AD_Org_ID);
            mTab.SetValue("AD_OrgTrx_ID", order.AD_OrgTrx_ID);
            mTab.SetValue("C_Activity_ID", order.C_Activity_ID);
            mTab.SetValue("C_Campaign_ID", order.C_Campaign_ID);
            mTab.SetValue("C_Project_ID", order.C_Project_ID);
            mTab.SetValue("User1_ID", order.User1_ID);
            mTab.SetValue("User2_ID", order.User2_ID);
            mTab.SetValue("User3_ID", order.User3_ID);
            mTab.SetValue("User4_ID", order.User4_ID);
            mTab.SetValue("M_Warehouse_ID", order.M_Warehouse_ID);
            //
            mTab.SetValue("DeliveryRule", order.DeliveryRule);
            mTab.SetValue("DeliveryViaRule", order.DeliveryViaRule);
            mTab.SetValue("M_Shipper_ID", order.M_Shipper_ID);
            mTab.SetValue("FreightCostRule", order.FreightCostRule);
            mTab.SetValue("FreightAmt", order.FreightAmt);

            mTab.SetValue("C_BPartner_ID", order.C_BPartner_ID);

            //[ 1867464 ]
            mTab.SetValue("C_BPartner_Location_ID", order.C_BPartner_Location_ID);

            if (order.AD_User_ID > 0)
            {
                mTab.SetValue("AD_User_ID", order.AD_User_ID);
            }
            else
            {
                mTab.SetValue("AD_User_ID", null);
            }
        }

        return "";
    } //	order

    /// <summary>
    /// M_RMA - RMA Defaults.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Rma(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        var mRmaId = value as int?;
        if (mRmaId is not { } rmaId || rmaId == 0)
        {
            return "";
        }

        //	No Callout Active to fire dependent values
        if (IsCalloutActive()) //	prevent recursive
        {
            return "";
        }

        //	Get Details
        var rma = new MRMA(ctx, rmaId, null);
        //	Java dereferences the shipment inside the block below (a null shipment raises an NPE there).
        var originalReceipt = rma.GetShipment()!;
        if (rma.GetID() != 0)
        {
            mTab.SetValue("DateOrdered", originalReceipt.DateOrdered);
            mTab.SetValue("POReference", originalReceipt.POReference);
            mTab.SetValue("AD_Org_ID", originalReceipt.AD_Org_ID);
            mTab.SetValue("AD_OrgTrx_ID", originalReceipt.AD_OrgTrx_ID);
            mTab.SetValue("C_Activity_ID", originalReceipt.C_Activity_ID);
            mTab.SetValue("C_Campaign_ID", originalReceipt.C_Campaign_ID);
            mTab.SetValue("C_Project_ID", originalReceipt.C_Project_ID);
            mTab.SetValue("User1_ID", originalReceipt.User1_ID);
            mTab.SetValue("User2_ID", originalReceipt.User2_ID);
            mTab.SetValue("User3_ID", originalReceipt.User3_ID);
            mTab.SetValue("User4_ID", originalReceipt.User4_ID);
            mTab.SetValue("M_Warehouse_ID", originalReceipt.M_Warehouse_ID);
            //
            mTab.SetValue("DeliveryRule", originalReceipt.DeliveryRule);
            mTab.SetValue("DeliveryViaRule", originalReceipt.DeliveryViaRule);
            mTab.SetValue("M_Shipper_ID", originalReceipt.M_Shipper_ID);
            mTab.SetValue("FreightCostRule", originalReceipt.FreightCostRule);
            mTab.SetValue("FreightAmt", originalReceipt.FreightAmt);

            mTab.SetValue("C_BPartner_ID", originalReceipt.C_BPartner_ID);

            //[ 1867464 ]
            mTab.SetValue("C_BPartner_Location_ID", originalReceipt.C_BPartner_Location_ID);

            if (originalReceipt.AD_User_ID > 0)
            {
                mTab.SetValue("AD_User_ID", originalReceipt.AD_User_ID);
            }
            else
            {
                mTab.SetValue("AD_User_ID", null);
            }
        }

        return "";
    } //	rma

    /// <summary>
    /// InOut - DocType.
    /// <para>- sets MovementType; - gets DocNo.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string DocType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cDocTypeId = value as int?;
        if (cDocTypeId is not { } docTypeId || docTypeId == 0)
        {
            return "";
        }

        const string Sql = "SELECT d.DocBaseType, d.IsDocNoControlled, s.CurrentNext, " //1..3
                           + "s.AD_Sequence_ID, s.StartNewYear, s.DateColumn, d.IsSOTrx " //4..7
                           + "FROM C_DocType d "
                           + "LEFT OUTER JOIN AD_Sequence s ON (d.DocNoSequence_ID=s.AD_Sequence_ID) "
                           + "WHERE C_DocType_ID=?"; //	1
        try
        {
            SetContext(ctx, windowNo, "C_DocTypeTarget_ID", docTypeId);
            using var pstmt = DB.PrepareStatement(Sql, [docTypeId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	Set Movement Type
                var docBaseType = JdbcRead.GetString(rs, "DocBaseType");
                // BF [2708789] Read IsSOTrx from C_DocType
                var trxFlag = JdbcRead.GetString(rs, 6);
                if (docBaseType == "MMS") //	Material Shipments
                /**solve 1648131 bug vpj-cd e-evolution */
                {
                    var isSOTrx = "Y".Equals(trxFlag, StringComparison.Ordinal);
                    if (isSOTrx)
                    {
                        mTab.SetValue("MovementType", "C-"); // Customer Shipments
                    }
                    else
                    {
                        mTab.SetValue("MovementType", "V-"); // Vendor Return
                    }
                }
                /**END vpj-cd e-evolution */
                else if (docBaseType == "MMR") //	Material Receipts
                /**solve 1648131 bug vpj-cd e-evolution  */
                {
                    var isSOTrx = "Y".Equals(trxFlag, StringComparison.Ordinal);
                    if (isSOTrx)
                    {
                        mTab.SetValue("MovementType", "C+"); // Customer Return
                    }
                    else
                    {
                        mTab.SetValue("MovementType", "V+"); // Vendor Receipts
                    }
                }

                if (!string.Equals(trxFlag, mTab.GetValue("IsSOTrx") as string, StringComparison.Ordinal))
                {
                    mTab.SetValue("IsSOTrx", trxFlag);
                }
                /**END vpj-cd e-evolution */

                //	DocumentNo
                if (JdbcRead.GetString(rs, "IsDocNoControlled") == "Y")
                {
                    if ("Y".Equals(JdbcRead.GetString(rs, 4), StringComparison.Ordinal))
                    {
                        var dateColumn = JdbcRead.GetString(rs, 5);
                        var adSequenceId = JdbcRead.GetInt(rs, 3);
                        mTab.SetValue("DocumentNo",
                            "<"
                            + GetPreliminaryNoByYear(mTab, adSequenceId, dateColumn, null)
                            + ">");
                    }
                    else
                    {
                        mTab.SetValue("DocumentNo", "<" + JdbcRead.GetString(rs, "CurrentNext") + ">");
                    }
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    } //	docType

    /// <summary>
    /// M_InOut - Defaults for BPartner: - Location - Contact.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string BPartner(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cBPartnerId = value as int?;
        if (cBPartnerId is not { } bPartnerId || bPartnerId == 0)
        {
            return "";
        }

        const string Sql = "SELECT p.AD_Language,p.C_PaymentTerm_ID,"
                           + "p.M_PriceList_ID,p.PaymentRule,p.POReference,"
                           + "p.SO_Description,p.IsDiscountPrinted,"
                           + "p.SO_CreditLimit-p.SO_CreditUsed AS CreditAvailable,"
                           + "l.C_BPartner_Location_ID,c.AD_User_ID "
                           + "FROM C_BPartner p, C_BPartner_Location l, AD_User c "
                           + "WHERE l.IsActive='Y' AND p.C_BPartner_ID=l.C_BPartner_ID(+)"
                           + " AND p.C_BPartner_ID=c.C_BPartner_ID(+)"
                           + " AND p.C_BPartner_ID=?"; //	1

        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [bPartnerId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //[ 1867464 ]
                var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
                if (!isSOTrx)
                {
                    //	Location
                    if (rs.IsDBNull(rs.GetOrdinal("C_BPartner_Location_ID")))
                    {
                        mTab.SetValue("C_BPartner_Location_ID", null);
                    }
                    else
                    {
                        mTab.SetValue("C_BPartner_Location_ID", JdbcRead.GetInt(rs, "C_BPartner_Location_ID"));
                    }

                    //	Contact
                    if (rs.IsDBNull(rs.GetOrdinal("AD_User_ID")))
                    {
                        mTab.SetValue("AD_User_ID", null);
                    }
                    else
                    {
                        mTab.SetValue("AD_User_ID", JdbcRead.GetInt(rs, "AD_User_ID"));
                    }
                }

                //Bugs item #1679818: checking for SOTrx only
                if (isSOTrx)
                {
                    //	CreditAvailable
                    var creditOrdinal = rs.GetOrdinal("CreditAvailable");
                    if (!rs.IsDBNull(creditOrdinal))
                    {
                        var creditAvailable = JdbcRead.GetDecimal(rs, creditOrdinal) ?? 0m;
                        if (creditAvailable < 0m)
                        {
                            mTab.FireDataStatusEEvent("CreditLimitOver",
                                DisplayType.GetNumberFormat(DisplayType.Amount).Format(creditAvailable),
                                false);
                        }
                    }
                } //
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    } //	bpartner

    /// <summary>
    /// M_Warehouse: Set Organization and Default Locator.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Warehouse(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        var mWarehouseId = value as int?;
        if (mWarehouseId is not { } warehouseId || warehouseId == 0)
        {
            return "";
        }

        const string Sql = "SELECT w.AD_Org_ID, l.M_Locator_ID "
                           + "FROM M_Warehouse w"
                           + " LEFT OUTER JOIN M_Locator l ON (l.M_Warehouse_ID=w.M_Warehouse_ID AND l.IsDefault='Y') "
                           + "WHERE w.M_Warehouse_ID=?"; //	1

        try
        {
            using var pstmt = DB.PrepareStatement(Sql, [warehouseId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                //	Org
                var orgId = JdbcRead.GetInt(rs, 0);
                var adOrgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
                if (adOrgId != orgId)
                {
                    mTab.SetValue("AD_Org_ID", orgId);
                }

                //	Locator
                if (rs.IsDBNull(1))
                {
                    SetContext(ctx, windowNo, 0, "M_Locator_ID", null);
                }
                else
                {
                    Log.Config("M_Locator_ID=" + JdbcRead.GetInt(rs, 1));
                    SetContext(ctx, windowNo, "M_Locator_ID", JdbcRead.GetInt(rs, 1));
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    } //	warehouse

    /**************************************************************************
     * 	OrderLine Callout
     */

    /// <summary>
    /// OrderLine Callout.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string OrderLine(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var cOrderLineId = value as int?;
        if (cOrderLineId is not { } orderLineId || orderLineId == 0)
        {
            return "";
        }

        //	Get Details
        var ol = new MOrderLine(ctx, orderLineId, null);
        if (ol.GetID() != 0)
        {
            if (ol.C_Charge_ID > 0 && ol.M_Product_ID <= 0)
            {
                mTab.SetValue("C_Charge_ID", ol.C_Charge_ID);
            }
            else
            {
                mTab.SetValue("M_Product_ID", ol.M_Product_ID);
                mTab.SetValue("M_AttributeSetInstance_ID", ol.M_AttributeSetInstance_ID);
            }

            //
            mTab.SetValue("C_UOM_ID", ol.C_UOM_ID);
            var movementQty = (ol.QtyOrdered ?? 0m) - (ol.QtyDelivered ?? 0m);
            mTab.SetValue("MovementQty", movementQty);
            var qtyEntered = movementQty;
            if ((ol.QtyEntered ?? 0m) != (ol.QtyOrdered ?? 0m))
            {
                qtyEntered = SetScale(qtyEntered * (ol.QtyEntered ?? 0m) / (ol.QtyOrdered ?? 0m), 12);
            }

            mTab.SetValue("QtyEntered", qtyEntered);
            //
            mTab.SetValue("C_Activity_ID", ol.C_Activity_ID);
            mTab.SetValue("C_Campaign_ID", ol.C_Campaign_ID);
            mTab.SetValue("C_Project_ID", ol.C_Project_ID);
            mTab.SetValue("C_ProjectPhase_ID", ol.C_ProjectPhase_ID);
            mTab.SetValue("C_ProjectTask_ID", ol.C_ProjectTask_ID);
            mTab.SetValue("AD_OrgTrx_ID", ol.AD_OrgTrx_ID);
            mTab.SetValue("User1_ID", ol.User1_ID);
            mTab.SetValue("User2_ID", ol.User2_ID);
            mTab.SetValue("User3_ID", ol.User3_ID);
            mTab.SetValue("User4_ID", ol.User4_ID);
        }

        return "";
    } //	orderLine

    /**************************************************************************
     * 	RMALine Callout
     */

    /// <summary>
    /// RMALine Callout.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string RmaLine(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var mRmaLineId = value as int?;
        if (mRmaLineId is not { } rmaLineId || rmaLineId == 0)
        {
            return "";
        }

        //	Get Details
        var rl = new MRMALine(ctx, rmaLineId, null);
        if (rl.GetID() != 0)
        {
            //	The RMA line derives product/UOM/organization values from its shipment line (MRMALine accessors).
            var mProductId = rl.GetM_Product_ID();
            if (rl.C_Charge_ID > 0 && mProductId <= 0)
            {
                mTab.SetValue("C_Charge_ID", rl.C_Charge_ID);
            }
            else
            {
                mTab.SetValue("M_Product_ID", mProductId);
                mTab.SetValue("M_AttributeSetInstance_ID", rl.GetM_AttributeSetInstance_ID());
            }

            //
            mTab.SetValue("C_UOM_ID", rl.GetC_UOM_ID());
            var movementQty = (rl.Qty ?? 0m) - (rl.QtyDelivered ?? 0m);
            mTab.SetValue("MovementQty", movementQty);
            var qtyEntered = movementQty;
            mTab.SetValue("QtyEntered", qtyEntered);
            //
            mTab.SetValue("C_Activity_ID", rl.GetC_Activity_ID());
            mTab.SetValue("C_Campaign_ID", rl.GetC_Campaign_ID());
            mTab.SetValue("C_Project_ID", rl.GetC_Project_ID());
            mTab.SetValue("C_ProjectPhase_ID", rl.GetC_ProjectPhase_ID());
            mTab.SetValue("C_ProjectTask_ID", rl.GetC_ProjectTask_ID());
            mTab.SetValue("AD_OrgTrx_ID", rl.GetAD_OrgTrx_ID());
            mTab.SetValue("User1_ID", rl.GetUser1_ID());
            mTab.SetValue("User2_ID", rl.GetUser2_ID());
            mTab.SetValue("User3_ID", rl.GetUser3_ID());
            mTab.SetValue("User4_ID", rl.GetUser4_ID());
        }

        return "";
    } //	rmaLine

    /// <summary>
    /// M_InOutLine - Default UOM/Locator for Product.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        var mProductId = value as int?;
        if (mProductId is not { } productId || productId == 0)
        {
            return "";
        }

        //	Set Attribute & Locator
        var mLocatorId = 0;
        if (Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_Product_ID") == productId
            && Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID") != 0)
        {
            mTab.SetValue("M_AttributeSetInstance_ID",
                Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID"));
            mLocatorId = Env.GetContextAsInt(ctx, windowNo, Env.TAB_INFO, "M_Locator_ID");
            if (mLocatorId != 0)
            {
                mTab.SetValue("M_Locator_ID", mLocatorId);
            }
        }
        else
        {
            mTab.SetValue("M_AttributeSetInstance_ID", null);
        }

        //
        var mWarehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
        var isSOTrx = Env.GetContext(ctx, windowNo, "IsSOTrx") == "Y";
        if (isSOTrx)
        {
            return "";
        }

        //	Set UOM/Locator/Qty
        var product = MProduct.Get(ctx, productId)!;
        mTab.SetValue("C_UOM_ID", product.C_UOM_ID);
        var qtyEntered = mTab.GetValue("QtyEntered") as decimal? ?? 0m;
        mTab.SetValue("MovementQty", qtyEntered);
        if (mLocatorId != 0)
        {
            //	already set
        }
        else if (product.M_Locator_ID != 0)
        {
            var loc = MLocator.Get(ctx, product.M_Locator_ID)!;
            if (mWarehouseId == loc.M_Warehouse_ID)
            {
                mTab.SetValue("M_Locator_ID", product.M_Locator_ID);
            }
            else
            {
                Log.Fine("No Locator for M_Product_ID=" + productId + " and M_Warehouse_ID=" + mWarehouseId);
            }
        }
        else
        {
            Log.Fine("No Locator for M_Product_ID=" + productId);
        }

        return "";
    } //	product

    /// <summary>
    /// InOut Line - Quantity.
    /// <para>- called from C_UOM_ID, QtyEntered, MovementQty; - enforces qty UOM relationship.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model.</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Qty(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        //	log.log(Level.WARNING,"qty - init - M_Product_ID=" + M_Product_ID);
        decimal? movementQty;
        decimal qtyEntered;

        //	No Product
        if (mProductId == 0)
        {
            qtyEntered = mTab.GetValue("QtyEntered") as decimal? ?? 0m;
            mTab.SetValue("MovementQty", qtyEntered);
        }
        //	UOM Changed - convert from Entered -> Product
        else if (mField.GetColumnName() == "C_UOM_ID")
        {
            var cUomToId = value as int? ?? 0;
            qtyEntered = mTab.GetValue("QtyEntered") as decimal? ?? 0m;
            var qtyEntered1 = SetScale(qtyEntered, MUOM.GetPrecision(ctx, cUomToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUomToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            movementQty = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUomToId, qtyEntered);
            if (movementQty is null)
            {
                movementQty = qtyEntered;
            }

            var conversion = qtyEntered != movementQty;
            Log.Fine("UOM=" + cUomToId
                     + ", QtyEntered=" + qtyEntered
                     + " -> " + conversion
                     + " MovementQty=" + movementQty);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("MovementQty", movementQty);
        }
        //	No UOM defined
        else if (GetContextAsInt(ctx, windowNo, "C_UOM_ID") == 0)
        {
            qtyEntered = mTab.GetValue("QtyEntered") as decimal? ?? 0m;
            mTab.SetValue("MovementQty", qtyEntered);
        }
        //	QtyEntered changed - calculate MovementQty
        else if (mField.GetColumnName() == "QtyEntered")
        {
            var cUomToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            qtyEntered = value as decimal? ?? 0m;
            var qtyEntered1 = SetScale(qtyEntered, MUOM.GetPrecision(ctx, cUomToId));
            if (qtyEntered != qtyEntered1)
            {
                Log.Fine("Corrected QtyEntered Scale UOM=" + cUomToId
                         + "; QtyEntered=" + qtyEntered + "->" + qtyEntered1);
                qtyEntered = qtyEntered1;
                mTab.SetValue("QtyEntered", qtyEntered);
            }

            movementQty = MUOMConversion.ConvertProductFrom(ctx, mProductId,
                cUomToId, qtyEntered);
            if (movementQty is null)
            {
                movementQty = qtyEntered;
            }

            var conversion = qtyEntered != movementQty;
            Log.Fine("UOM=" + cUomToId
                     + ", QtyEntered=" + qtyEntered
                     + " -> " + conversion
                     + " MovementQty=" + movementQty);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("MovementQty", movementQty);
        }
        //	MovementQty changed - calculate QtyEntered (should not happen)
        else if (mField.GetColumnName() == "MovementQty")
        {
            var cUomToId = GetContextAsInt(ctx, windowNo, "C_UOM_ID");
            movementQty = value as decimal? ?? 0m;
            var precision = MProduct.Get(ctx, mProductId)!.GetUOMPrecision();
            var movementQty1 = SetScale(movementQty ?? 0m, precision);
            if (movementQty != movementQty1)
            {
                Log.Fine("Corrected MovementQty "
                         + movementQty + "->" + movementQty1);
                movementQty = movementQty1;
                mTab.SetValue("MovementQty", movementQty);
            }

            qtyEntered = MUOMConversion.ConvertProductTo(ctx, mProductId,
                cUomToId, movementQty) ?? movementQty ?? 0m;
            var conversion = movementQty != qtyEntered;
            Log.Fine("UOM=" + cUomToId
                     + ", MovementQty=" + movementQty
                     + " -> " + conversion
                     + " QtyEntered=" + qtyEntered);
            SetContext(ctx, windowNo, "UOMConversion", conversion ? "Y" : "N");
            mTab.SetValue("QtyEntered", qtyEntered);
        }

        //
        return "";
    } //	qty

    /// <summary>
    /// M_InOutLine - ASI.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab model.</param>
    /// <param name="mField">Field model (unused by the Java body).</param>
    /// <param name="value">New value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Asi(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        var mAsiId = value as int?;
        if (mAsiId is not { } asiId || asiId == 0)
        {
            return "";
        }

        //
        var mProductId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        var mWarehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
        var mLocatorId = GetContextAsInt(ctx, windowNo, "M_Locator_ID");
        Log.Fine("M_Product_ID=" + mProductId
                 + ", M_ASI_ID=" + asiId
                 + " - M_Warehouse_ID=" + mWarehouseId
                 + ", M_Locator_ID=" + mLocatorId);
        //	Check Selection
        var mAttributeSetInstanceId =
            Env.GetContextAsInt(Env.GetCtx(), windowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID");
        if (asiId == mAttributeSetInstanceId)
        {
            var selectedMLocatorId = Env.GetContextAsInt(Env.GetCtx(), windowNo, Env.TAB_INFO, "M_Locator_ID");
            if (selectedMLocatorId != 0)
            {
                Log.Fine("Selected M_Locator_ID=" + selectedMLocatorId);
                mTab.SetValue("M_Locator_ID", selectedMLocatorId);
            }
        }

        return "";
    } //	asi

    /**************************************************************************
     *  Helpers reproducing the unported CalloutEngine / Env / MSequence members
     *************************************************************************/

    /// <summary>
    /// Is the current callout being called in the middle of another callout doing her works
    /// (Java <c>CalloutEngine.isCalloutActive</c>).
    /// </summary>
    /// <returns><see langword="true"/> if active.</returns>
    private bool IsCalloutActive()
        // greater than 1 instead of 0 to discount this callout instance
        => m_mTab is not null && m_mTab.GetActiveCallouts().Length > 1;

    /// <summary>Gets the callout method by name (Java <c>CalloutEngine.getMethod</c>).</summary>
    /// <param name="methodName">Java (lowerCamelCase) method name.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private MethodInfo? GetMethod(string methodName)
    {
        foreach (var candidate in new[] { methodName, Capitalize(methodName) })
        {
            foreach (var method in GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.Name == candidate)
                {
                    return method;
                }
            }
        }

        return null;
    }

    /// <summary>Capitalizes the first character (Java lowerCamelCase → port PascalCase).</summary>
    /// <param name="name">Name.</param>
    /// <returns>The PascalCase name.</returns>
    private static string Capitalize(string name)
        => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>Java <c>BigDecimal.setScale(scale, RoundingMode.HALF_UP)</c>.</summary>
    /// <param name="value">Value.</param>
    /// <param name="scale">New scale.</param>
    /// <returns>The rounded value.</returns>
    private static decimal SetScale(decimal value, int scale)
        => Math.Round(value, scale, MidpointRounding.AwayFromZero);

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }

    /// <summary>Sets a window context value from an <see cref="int"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, int value)
        => SetContext(ctx, windowNo, context, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Sets a window/tab context value (Java
    /// <c>Env.setContext(Properties, int, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null/empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context,
        string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + tabNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + tabNo + "|" + context] = value;
        }
    }

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }

    /// <summary>
    /// Gets the preliminary document no by year (Java <c>MSequence.getPreliminaryNoByYear</c>, which the ported
    /// <see cref="MSequence"/> does not expose).
    /// </summary>
    /// <param name="tab">Tab.</param>
    /// <param name="adSequenceId">AD_Sequence.</param>
    /// <param name="dateColumn">Date column of the tab.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The preliminary document no.</returns>
    private static string? GetPreliminaryNoByYear(GridTab tab, int adSequenceId, string? dateColumn, string? trxName)
    {
        var value = dateColumn is null ? null : tab.GetValue(dateColumn);
        var d = value as DateTime? ?? DateTime.Now;
        var calendarYear = d.ToString("yyyy", CultureInfo.InvariantCulture);
        const string Sql = "SELECT CurrentNext FROM AD_Sequence_No WHERE AD_Sequence_ID = ? AND CalendarYear = ?";
        return DB.GetSQLValueStringEx(trxName, Sql, adSequenceId, calendarYear);
    }
}
