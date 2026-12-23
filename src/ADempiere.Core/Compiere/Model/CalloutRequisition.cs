using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Requisition Callouts (Java <c>org.compiere.model.CalloutRequisition</c>, 259 Java lines; Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>businessPartner</c>/<c>product</c>/<c>amt</c>/<c>tax</c> names held by <c>AD_Column.Callout</c> dispatch to
/// <see cref="BusinessPartner"/>, <see cref="Product"/>, <see cref="Amt"/> and <see cref="Tax"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Bean wrapper</b>: Java writes
/// <c>GridTabWrapper.create(gridTab.getParentTab(), I_M_Requisition.class)</c> and
/// <c>GridTabWrapper.create(gridTab, I_M_RequisitionLine.class)</c>. The ported
/// <see cref="Adempiere.Model.GridTabWrapper"/> is a dispatch proxy whose invocation handler resolves the Java accessor
/// names (<c>getQty</c>/<c>setQty</c>), while the generated interfaces expose C# properties
/// (<c>get_Qty</c>/<c>set_Qty</c>), so wrapping the tab would not reach the columns. As in the ported
/// <see cref="CalloutColumn"/>, the same reads/writes are performed directly through
/// <see cref="GridTab.GetValue(string?)"/>/<see cref="GridTab.SetValue(string?, object?)"/> on the generated
/// <see cref="I_M_Requisition"/>/<see cref="I_M_RequisitionLine"/> column-name constants; <see cref="SetPrice"/>
/// receives the parent tab and the line tab instead of the two beans.</description></item>
/// <item><description><b>Read-only interface member</b>: <c>I_M_RequisitionLine.C_UOM_ID</c> is get-only in the
/// generated C# interface, so the Java <c>requisitionLine.setC_UOM_ID(...)</c> is written as the identical
/// <c>gridTab.SetValue(I_M_RequisitionLine.COLUMNNAME_C_UOM_ID, ...)</c> — the call the wrapper performs.</description></item>
/// <item><description><b>Env helpers</b>: the tab-context read uses the ported
/// <c>Env.GetContext(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java call; the
/// window-context helpers below carry the remaining Java bodies (the same approach the ported
/// <see cref="CalloutInvoice"/>/<see cref="CalloutInOut"/> take). <c>Env.ZERO</c> is written as <c>0m</c> (the ported
/// <see cref="Env"/> declares no <c>ZERO</c>).</description></item>
/// <item><description><b>Tax call</b>: the Java <c>Tax.get(...)</c> call is written fully qualified
/// (<c>Compiere.Model.Documents.Tax.Get</c>) because this class defines a <see cref="Tax"/> method of its own, exactly as
/// the ported <see cref="CalloutInvoice"/>/<see cref="CalloutOrder"/> do. The ported <see cref="Tax.Get"/> has no
/// 10-argument overload, so the 11-argument one is used with <see langword="null"/> for the transaction name.</description></item>
/// <item><description><b>SQL</b>: Java's <c>DB.prepareStatement</c> + <c>ResultSet</c> in
/// <see cref="BusinessPartner"/> becomes the ported <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/>
/// with a <see cref="System.Data.Common.DbDataReader"/>; the single selected column is read through
/// <see cref="JdbcRead.GetInt(System.Data.Common.DbDataReader,string)"/>. <c>DB.close(...)</c> needs no counterpart in
/// C# because the <c>using</c> scope disposes both objects.</description></item>
/// <item><description><b>Numeric types</b>: <c>BigDecimal</c> → <see cref="decimal"/>/<see cref="decimal"/>?,
/// <c>Timestamp</c> → <see cref="DateTime"/>?, <c>RoundingMode.HALF_UP</c> →
/// <see cref="MidpointRounding.AwayFromZero"/>. <c>BigDecimal.scale()</c> has no <see cref="decimal"/> counterpart, so
/// <see cref="DecimalScale"/> reads the CLR scale from the bits (the same helper the ported
/// <see cref="CalloutInvoiceBatch"/> documents).</description></item>
/// <item><description><b>Null values</b>: the Java bean getters return <see langword="null"/> for unset amounts and the
/// multiplication then NPEs; the port reaches the same tab values with <c>as decimal?</c> and treats an unset amount as
/// <c>0m</c> (the substitution the ported <see cref="CalloutInOut"/>/<see cref="CalloutInvoiceBatch"/> already use for
/// the same situation).</description></item>
/// <item><description><b>Generated constants</b>: <c>I_M_Requisition.COLUMNNAME_*</c>/<c>I_M_RequisitionLine.COLUMNNAME_*</c>
/// are the identical constants of the ported generated interfaces; the Java literals for tab fields that have no
/// interface constant here (<c>M_Product_ID</c>, <c>C_Charge_ID</c>, <c>C_BPartner_Location_ID</c>, …) are kept as the
/// literals the Java source uses.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutRequisition : CalloutEngine
{
    /// <summary>
    /// Business Partner - sets the ship-to location of the requisition line (Java <c>businessPartner</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value (the <c>C_BPartner_ID</c>).</param>
    /// <returns><c>""</c> or error message.</returns>
    public string BusinessPartner(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var partnerId = value as int?;
        if (partnerId is not { } businessPartnerId || businessPartnerId == 0)
        {
            return "";
        }

        const string Sql = "SELECT lship.C_BPartner_Location_ID "
                           + "FROM C_BPartner p "
                           + "LEFT OUTER JOIN C_BPartner_Location lship ON (p.C_BPartner_ID=lship.C_BPartner_ID AND lship.IsShipTo=? AND lship.IsActive=?) "
                           + "WHERE p.C_BPartner_ID=? AND p.IsActive=?";

        try
        {
            using var preparedStatement = DB.PrepareStatement(Sql, ["Y", "Y", businessPartnerId, "Y"], null);
            using var resultSet = preparedStatement.ExecuteReader();
            if (resultSet.Read())
            {
                // Ship-To Location
                var shipToId = JdbcRead.GetInt(resultSet, "C_BPartner_Location_ID");
                if (businessPartnerId.ToString(CultureInfo.InvariantCulture)
                    == Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_ID"))
                {
                    var locationId = Env.GetContext(ctx, windowNo, Env.TAB_INFO, "C_BPartner_Location_ID");
                    if (locationId.Length > 0)
                    {
                        shipToId = int.Parse(locationId, NumberStyles.Integer, CultureInfo.InvariantCulture);
                    }
                }
                if (shipToId == 0)
                {
                    gridTab.SetValue("C_BPartner_Location_ID", null);
                }
                else
                {
                    gridTab.SetValue("C_BPartner_Location_ID", shipToId);
                }
            }
        }
        catch (System.Data.Common.DbException e)
        {
            //	Java: catch (SQLException e) { log.log(Level.SEVERE, sql, e); return e.getLocalizedMessage(); }
            //	java.sql.SQLException → System.Data.Common.DbException (the port's substitution everywhere else).
            Log.Log(LogLevel.Severe, Sql, e);
            return e.Message;
        }

        return "";
    } //	BusinessPartner


    /// <summary>
    /// Requisition Line - Product: sets the price, the UOM and the attribute set instance and calls the tax callout
    /// (Java <c>product</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value (the <c>M_Product_ID</c>).</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Product(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        var productId = value as int?;
        if (productId is not { } mProductId || mProductId == 0)
        {
            return "";
        }

        //	Java wraps gridTab.getParentTab() in I_M_Requisition and gridTab in I_M_RequisitionLine; the port reads and
        //	writes the same columns of the two tabs directly (see class remarks).
        var requisitionTab = gridTab.GetParentTab()!;
        SetPrice(ctx, windowNo, requisitionTab, gridTab);
        var product = MProduct.Get(ctx, mProductId)!;
        gridTab.SetValue(I_M_RequisitionLine.COLUMNNAME_C_UOM_ID, product.C_UOM_ID);
        gridTab.SetValue(I_M_RequisitionLine.COLUMNNAME_M_AttributeSetInstance_ID, product.M_AttributeSetInstance_ID);
        Tax(ctx, windowNo, gridTab, gridField, value);
        return "";
    } //	Product

    /// <summary>
    /// Requisition line - Qty: recalculates the price and the line net amount (Java <c>amt</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Amt(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var requisitionTab = gridTab.GetParentTab()!;
        //	Qty changed - recalc price
        if (gridField.GetColumnName() == I_M_RequisitionLine.COLUMNNAME_Qty
            && "Y".Equals(Env.GetContext(ctx, windowNo, "DiscountSchema"), StringComparison.Ordinal))
        {
            SetPrice(ctx, windowNo, requisitionTab, gridTab);
        }

        var stdPrecision = GetContextAsInt(ctx, windowNo, "StdPrecision");
        var qty = gridTab.GetValue(I_M_RequisitionLine.COLUMNNAME_Qty) as decimal?;
        var priceActual = gridTab.GetValue(I_M_RequisitionLine.COLUMNNAME_PriceActual) as decimal?;
        Log.Fine("amt - Qty=" + qty + ", Price=" + priceActual + ", Precision=" + stdPrecision);

        //	Multiply
        var lineNetAmt = (qty ?? 0m) * (priceActual ?? 0m);
        if (DecimalScale(lineNetAmt) > stdPrecision)
        {
            lineNetAmt = Math.Round(lineNetAmt, stdPrecision, MidpointRounding.AwayFromZero);
        }
        gridTab.SetValue(I_M_RequisitionLine.COLUMNNAME_LineNetAmt, lineNetAmt);
        Log.Info("amt - LineNetAmt=" + lineNetAmt);
        //
        return "";
    } //	Amt

    /// <summary>
    /// Sets the line price from the requisition's price list (Java private <c>setPrice</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="requisitionTab">The parent <c>M_Requisition</c> tab (Java <c>I_M_Requisition</c>).</param>
    /// <param name="lineTab">The <c>M_RequisitionLine</c> tab (Java <c>I_M_RequisitionLine</c>).</param>
    private void SetPrice(IDictionary<string, object?> ctx, int windowNo, GridTab requisitionTab, GridTab lineTab)
    {
        var partnerId = lineTab.GetValue(I_M_RequisitionLine.COLUMNNAME_C_BPartner_ID) as int? ?? 0;
        var qty = lineTab.GetValue(I_M_RequisitionLine.COLUMNNAME_Qty) as decimal?;
        const bool IsSOTrx = false;
        var productPricing = new MProductPricing(
            lineTab.GetValue(I_M_RequisitionLine.COLUMNNAME_M_Product_ID) as int? ?? 0, partnerId, qty, IsSOTrx, null);
        //
        var priceListId = requisitionTab.GetValue(I_M_Requisition.COLUMNNAME_M_PriceList_ID) as int? ?? 0;
        productPricing.SetM_PriceList_ID(priceListId);
        var priceListVersionId = GetContextAsInt(ctx, windowNo, "M_PriceList_Version_ID");
        productPricing.SetM_PriceList_Version_ID(priceListVersionId);
        var orderDate = requisitionTab.GetValue(I_M_Requisition.COLUMNNAME_DateRequired) as DateTime?;
        productPricing.SetPriceDate(orderDate);
        //
        lineTab.SetValue(I_M_RequisitionLine.COLUMNNAME_PriceActual, productPricing.GetPriceStd());
        SetContext(ctx, windowNo, "EnforcePriceLimit", productPricing.IsEnforcePriceLimit() ? "Y" : "N"); //	not used
        SetContext(ctx, windowNo, "DiscountSchema", productPricing.IsDiscountSchema() ? "Y" : "N");
    }

    /// <summary>
    /// Tax - sets the tax of the requisition line (Java <c>tax</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="gridTab">Grid tab.</param>
    /// <param name="gridField">Grid field.</param>
    /// <param name="value">The new value.</param>
    /// <returns><c>""</c> or error message.</returns>
    public string Tax(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        if (IsCalloutActive() || value is null)
        {
            return "";
        }

        var columnName = gridField.GetColumnName();
        //	Check Product
        var productId = 0;
        if (columnName == "M_Product_ID")
        {
            productId = value as int? ?? 0;
        }
        else
        {
            productId = GetContextAsInt(ctx, windowNo, "M_Product_ID");
        }
        var chargeId = 0;
        if (columnName == "C_Charge_ID")
        {
            chargeId = value as int? ?? 0;
        }
        else
        {
            chargeId = GetContextAsInt(ctx, windowNo, "C_Charge_ID");
        }
        Log.Fine("Product=" + productId + ", C_Charge_ID=" + chargeId);
        if (productId == 0 && chargeId == 0)
        {
            return Amt(ctx, windowNo, gridTab, gridField, value); //
        }

        //	Check Partner Location
        var shipPartnerLocationId = 0;
        if (columnName == "C_BPartner_Location_ID")
        {
            shipPartnerLocationId = value as int? ?? 0;
        }
        else
        {
            shipPartnerLocationId = GetContextAsInt(ctx, windowNo, "C_BPartner_Location_ID");
        }
        if (shipPartnerLocationId == 0)
        {
            return Amt(ctx, windowNo, gridTab, gridField, value); //
        }
        Log.Fine("Ship BP_Location=" + shipPartnerLocationId);

        //
        var billDate = GetContextAsDate(ctx, windowNo, "DateOrdered");
        Log.Fine("Bill Date=" + billDate);

        var shipDate = GetContextAsDate(ctx, windowNo, "DatePromised");
        Log.Fine("Ship Date=" + shipDate);

        var orgId = GetContextAsInt(ctx, windowNo, "AD_Org_ID");
        Log.Fine("Org=" + orgId);

        var warehouseId = GetContextAsInt(ctx, windowNo, "M_Warehouse_ID");
        Log.Fine("Warehouse=" + warehouseId);

        var billPartnerLocationId = GetContextAsInt(ctx, windowNo, "Bill_Location_ID");
        if (billPartnerLocationId == 0)
        {
            billPartnerLocationId = shipPartnerLocationId;
        }
        Log.Fine("Bill BP_Location=" + billPartnerLocationId);

        //
        var taxId = Compiere.Model.Documents.Tax.Get(ctx, productId, chargeId, billDate, shipDate,
            orgId, warehouseId, billPartnerLocationId, shipPartnerLocationId,
            "Y".Equals(Env.GetContext(ctx, windowNo, "IsSOTrx"), StringComparison.Ordinal), null);
        Log.Info("Tax ID=" + taxId);
        //
        if (taxId == 0)
        {
            gridTab.FireDataStatusEEvent(CLogger.RetrieveError());
        }
        else
        {
            gridTab.SetValue("C_Tax_ID", taxId);
        }

        return Amt(ctx, windowNo, gridTab, gridField, value);
    } //	Tax

    /// <summary>Java <c>BigDecimal.scale()</c> for the CLR <see cref="decimal"/>.</summary>
    /// <param name="value">Value.</param>
    /// <returns>The scale (number of decimal places, 0-28).</returns>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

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

    /// <summary>Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The value, or 0.</returns>
    private int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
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

    /// <summary>Returns a window context value converted to a date (Java
    /// <c>Env.getContextAsDate(Properties, int, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <returns>The date; today when the value is empty; <see langword="null"/> when it cannot be parsed.</returns>
    private DateTime? GetContextAsDate(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        //	JDBC Format YYYY-MM-DD	example 2000-09-11 00:00:00.0
        if (s.Length == 0)
        {
            Log.Severe("No value for: " + context);
            return DateTime.Now;
        }

        try
        {
            return DisplayType.GetTimestampFormat_Default().Parse(s);
        }
        catch (FormatException e)
        {
            Log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
            return null;
        }
    }
}
