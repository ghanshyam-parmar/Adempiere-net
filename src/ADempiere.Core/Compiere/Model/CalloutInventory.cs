using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Physical Inventory Callouts.
/// Line-for-line port of <c>org.compiere.model.CalloutInventory</c> (219 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file into the compiled <c>Compiere/Model</c> folder at integration.</para>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> dispatches the Java method names (<c>product</c>, <c>checkOnHand</c>) to
/// <see cref="Product"/> and <see cref="CheckOnHand"/>, and the inherited <see cref="CalloutEngine.IsCalloutActive"/> and
/// <c>Log</c> are the Java members of the same name.</para>
/// <para><b>Type substitutions</b>: <c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>(Integer) mTab.getValue(...)</c> → <c>... as int?</c>;
/// <c>BigDecimal</c> → <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no
/// <c>ZERO</c>); <c>mTab.setValue(...)</c> → <see cref="GridTab.SetValue(string?,object?)"/> (returns the same error string);
/// <c>log.info</c>/<c>log.log(Level.SEVERE, …)</c> → the inherited <c>Log</c>
/// (<see cref="CLogger.Info(string)"/>/<see cref="CLogger.Log(LogLevel,string,Exception?)"/>).</para>
/// <para><b>Env slice</b>: the tab-context reads use the ported
/// <c>Env.GetContextAsInt(ctx, WindowNo, TabNo, context)</c> with <see cref="Env.TAB_INFO"/>, exactly the Java calls
/// (the older callouts such as <c>CalloutInvoice</c>/<c>CalloutMovement</c> do the same).</para>
/// <para><b>JDBC substitution</b>: <c>DB.prepareStatement(sql, null)</c> + <c>setInt</c> + <c>executeQuery</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?},string,int)"/> with the positional parameter array and a
/// <see cref="System.Data.Common.DbDataReader"/>; try-with-resources → <c>using</c> (dispose replaces <c>DB.close</c>);
/// <c>rs.getBigDecimal(1)</c> → <c>IsDBNull(0) ? null : GetDecimal(0)</c> (JDBC returns <see langword="null"/> for a NULL
/// column). Java's checked <c>SQLException</c> has no C# counterpart, so the block catches <see cref="Exception"/> and
/// rethrows Java's <c>new Exception(e.getLocalizedMessage(), e)</c> as <c>new Exception(e.Message, e)</c>; the
/// <c>product</c> caller then keeps Java's "return the QtyBook result" behaviour and discards the exception.</para>
/// <para><b><c>checkOnHand</c> — generated-interface gap (substitution, not invention)</b>: Java writes
/// <c>GridTabWrapper.create(mTab, I_M_InventoryLine.class)</c>, which the port exposes as the generic
/// <see cref="GridTabWrapper.Create{T}(object?)"/> (the port's wrapper must wrap an interface and uses
/// <c>DispatchProxy</c>). Java's generated <c>I_M_InventoryLine</c> also carries the navigation getters
/// <c>getM_Product()</c>/<c>getM_Inventory()</c>; the C# generator emits data-only interfaces, so they are absent. The port
/// loads the same ported models by the generated ID columns: <c>line.getM_Product()</c> → <see cref="MProduct.Get"/> and
/// <c>line.getM_Inventory().getM_Warehouse_ID()</c> → <see cref="MInventory.Get"/> + the generated
/// <c>M_Warehouse_ID</c>. <c>line.getQtyInternalUse()</c> stays the generated <c>decimal?</c> column.</para>
/// <para><b>Nullability substitutions</b> (no nullable <c>.Value</c> access): Java's
/// <c>M_Product_ID != null &amp;&amp; M_Product_ID != _ILine.getM_Product_ID()</c> unboxes the <c>Integer</c> when the tab
/// value is non-null; the port keeps the same lifted <c>int?</c> comparison and also keeps the inner
/// <c>M_Product_ID == _ILine.getM_Product_ID()</c> (Java would throw a <c>NullPointerException</c> there when the tab
/// product is null and only the locator changed — a Java bug the lifted comparison cannot reproduce; it yields
/// <see langword="false"/>). For the same reason the <c>setQtyBook</c> arguments are written
/// <c>tabProductId ?? 0</c> / <c>tabLocatorId ?? 0</c> (Java unboxes the nullable <c>Integer</c> and NPEs instead).
/// <c>line.getQtyInternalUse().signum() &gt; 0</c> becomes
/// <c>(line.QtyInternalUse ?? 0m) &gt; 0m</c> and <c>qtyOnHand.compareTo(qtyInternalUse) &lt; 0</c> becomes
/// <c>qtyOnHandValue &lt; qtyInternalUse</c> (lifted); Java NPEs for the null value the lifted forms treat as "no".</para>
/// <para><b>Other substitutions</b>: <c>DB.getSQLValueBD(null, …)</c> → <see cref="DB.GetSQLValueBDEx"/> (the ported name);
/// <c>Env.ZERO</c> fallback → <c>0m</c>; <c>qtyOnHand.toString()</c> → <see cref="decimal.ToString(IFormatProvider)"/>
/// with the invariant culture (Java <c>BigDecimal.toString</c> is locale-independent);
/// <c>mTab.fireDataStatusEEvent(message, info, isError)</c> → <see cref="GridTab.FireDataStatusEEvent(string,string,bool)"/>
/// with identical arguments; <c>MInventoryLine</c>, <c>MProduct</c>, <c>MInventory</c> are the real ported models.</para>
/// <para><b>Java behaviour reproduced</b>: the <c>QtyBook</c> recalculation only runs when the product or locator differs
/// from the persisted line, the old ASI is cleared only when the product changed, <c>M_Product_ID == 0</c> or
/// <c>M_Locator_ID == 0</c> returns early, and <c>setQtyBook</c> returns <c>0</c> both for "no rows" and for a found row
/// with a NULL <c>QtyOnHand</c> (gwu: 1719401). Only <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// </remarks>
public class CalloutInventory : CalloutEngine
{
    /// <summary>
    /// Product/Locator/ASI modified. Set Attribute Set Instance.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Product(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField, object? value)
    {
        if (IsCalloutActive())
        {
            return "";
        }

        var inventoryLine = mTab.GetValue("M_InventoryLine_ID") as int?;
        decimal? bd = null;

        if (inventoryLine is int inventoryLineId && inventoryLineId != 0)
        {
            var iLine = new MInventoryLine(ctx, inventoryLineId, null);
            var tabProductId = mTab.GetValue("M_Product_ID") as int?;
            var tabLocatorId = mTab.GetValue("M_Locator_ID") as int?;
            var mAttributeSetInstanceId = 0;
            // if product or locator has changed recalculate Book Qty
            if ((tabProductId is int productId && productId != iLine.M_Product_ID)
                || (tabLocatorId is int locatorId && locatorId != iLine.M_Locator_ID))
            {
                // Check ASI - if product has been changed remove old ASI
                if (tabProductId == iLine.M_Product_ID)
                {
                    mAttributeSetInstanceId = mTab.GetValue("M_AttributeSetInstance_ID") as int? ?? 0;
                }
                else
                {
                    mTab.SetValue("M_AttributeSetInstance_ID", null);
                }

                try
                {
                    bd = SetQtyBook(mAttributeSetInstanceId, tabProductId ?? 0, tabLocatorId ?? 0);
                    mTab.SetValue("QtyBook", bd);
                }
                catch (Exception)
                {
                    return mTab.SetValue("QtyBook", bd);
                }
            }

            return "";
        }

        //	New Line - Get Book Value
        var newProductId = 0;
        var product = mTab.GetValue("M_Product_ID") as int?;
        if (product is int productValue)
        {
            newProductId = productValue;
        }

        if (newProductId == 0)
        {
            return "";
        }

        var newLocatorId = 0;
        var locator = mTab.GetValue("M_Locator_ID") as int?;
        if (locator is int locatorValue)
        {
            newLocatorId = locatorValue;
        }

        if (newLocatorId == 0)
        {
            return "";
        }

        //	Set Attribute
        var newAttributeSetInstanceId = 0;
        var asi = mTab.GetValue("M_AttributeSetInstance_ID") as int?;
        if (asi is int asiValue)
        {
            newAttributeSetInstanceId = asiValue;
        }

        //	Product Selection
        if (MInventoryLine.COLUMNNAME_M_Product_ID.Equals(mField.GetColumnName()))
        {
            if (Env.GetContextAsInt(ctx, WindowNo, Env.TAB_INFO, "M_Product_ID") == newProductId)
            {
                newAttributeSetInstanceId = Env.GetContextAsInt(ctx, WindowNo, Env.TAB_INFO, "M_AttributeSetInstance_ID");
            }
            else
            {
                newAttributeSetInstanceId = 0;
            }

            if (newAttributeSetInstanceId != 0)
            {
                mTab.SetValue(MInventoryLine.COLUMNNAME_M_AttributeSetInstance_ID, newAttributeSetInstanceId);
            }
            else
            {
                mTab.SetValue(MInventoryLine.COLUMNNAME_M_AttributeSetInstance_ID, null);
            }
        }

        // Set QtyBook from first storage location
        // kviiksaar: Call's now the extracted function
        try
        {
            bd = SetQtyBook(newAttributeSetInstanceId, newProductId, newLocatorId);
            mTab.SetValue("QtyBook", bd);
        }
        catch (Exception)
        {
            return mTab.SetValue("QtyBook", bd);
        }

        //
        Log.Info("M_Product_ID=" + newProductId
                 + ", M_Locator_ID=" + newLocatorId
                 + ", M_AttributeSetInstance_ID=" + newAttributeSetInstanceId
                 + " - QtyBook=" + bd);
        return "";
    }   //  product

    /// <summary>
    /// kviiksaar: Returns the current Book Qty for given parameters or 0.
    /// </summary>
    /// <param name="mAttributeSetInstanceId">attribute set instance.</param>
    /// <param name="mProductId">product.</param>
    /// <param name="mLocatorId">locator.</param>
    /// <returns>The book quantity, never <see langword="null"/>.</returns>
    /// <exception cref="Exception">Java's checked <c>SQLException</c> wrapped as <c>Exception(message, cause)</c>.</exception>
    private decimal? SetQtyBook(int mAttributeSetInstanceId, int mProductId, int mLocatorId)
    {
        // Set QtyBook from first storage location
        decimal? bookQuantity = null;
        var sql = "SELECT QtyOnHand FROM M_Storage "
                  + "WHERE M_Product_ID=?"	//	1
                  + " AND M_Locator_ID=?"	//	2
                  + " AND M_AttributeSetInstance_ID=?";
        if (mAttributeSetInstanceId == 0)
        {
            sql = "SELECT SUM(QtyOnHand) FROM M_Storage "
                  + "WHERE M_Product_ID=?"	//	1
                  + " AND M_Locator_ID=?";	//	2
        }

        try
        {
            object?[] parameters;
            if (mAttributeSetInstanceId != 0)
            {
                parameters = [mProductId, mLocatorId, mAttributeSetInstanceId];
            }
            else
            {
                parameters = [mProductId, mLocatorId];
            }

            using var preparedStatement = DB.PrepareStatement(sql, parameters, null);
            using var resultSet = preparedStatement.ExecuteReader();
            if (resultSet.Read())
            {
                bookQuantity = resultSet.IsDBNull(0) ? null : resultSet.GetDecimal(0);
                if (bookQuantity is not null)
                {
                    return bookQuantity;
                }
            }
            else
            {
                // gwu: 1719401: clear Booked Quantity to zero first in case the query returns no rows,
                // for example when the locator has never stored a particular product.
                return 0m;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            throw new Exception(e.Message, e);
        }

        //	Row found but QtyOnHand is null: keep the booked quantity at zero (gwu: 1719401).
        return 0m;
    }

    /// <summary>
    /// Check if of qty Onhand.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string CheckOnHand(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField, object? value)
    {
        var line = GridTabWrapper.Create<I_M_InventoryLine>(mTab)!;

        if (line.M_Product_ID == 0)
        {
            return "";
        }

        var product = MProduct.Get(ctx, line.M_Product_ID);
        var qtyInternalUse = line.QtyInternalUse;
        if (product is not null && product.IsStocked == "Y" && (qtyInternalUse ?? 0m) > 0m)
        {
            var inventory = MInventory.Get(ctx, line.M_Inventory_ID);
            var qtyOnHand = DB.GetSQLValueBDEx(null,
                "SELECT bomQtyOnHand(M_Product_ID,?,?) FROM M_Product WHERE M_Product_ID=?",
                inventory.M_Warehouse_ID, 0, line.M_Product_ID);
            if (qtyOnHand is null)
            {
                qtyOnHand = 0m;
            }

            var qtyOnHandValue = qtyOnHand ?? 0m;
            if (qtyOnHandValue == 0m)
            {
                mTab.FireDataStatusEEvent("NoQtyAvailable", "0", false);
            }
            else if (qtyOnHandValue < qtyInternalUse)
            {
                mTab.FireDataStatusEEvent("InsufficientQtyAvailable",
                    qtyOnHandValue.ToString(CultureInfo.InvariantCulture), false);
            }
        }

        return "";
    }

}	//	CalloutInventory
