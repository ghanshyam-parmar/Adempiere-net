using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model validator that applies promotions to orders and keeps the promotion counters up to date.
/// Line-for-line port of <c>org.adempiere.model.PromotionValidator</c> (176 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of the same batch; the namespace
/// (not the folder) follows the Java package.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>m_AD_Client_ID</c> (34), <c>docValidate</c> (36-58),
/// <c>increasePromotionCounter</c> (60-77), <c>decreasePromotionCounter</c> (79-96),
/// <c>findPromotionPreConditionId</c> (98-136), <c>getAD_Client_ID</c> (138-140), <c>initialize</c> (142-148),
/// <c>login</c> (150-152) and <c>modelChange</c> (154-175). No Java member is omitted and none is invented.</para>
/// <para><b><c>ModelValidator</c> interface (Java <c>org.compiere.model.ModelValidator</c>)</b> → the ported
/// <see cref="Compiere.Util.ModelValidator"/>:</para>
/// <list type="bullet">
/// <item><c>docValidate</c>/<c>modelChange</c>/<c>initialize</c>/<c>login</c>/<c>getAD_Client_ID</c> become the
/// interface methods <see cref="DocValidate"/>/<see cref="ModelChange"/>/<see cref="Initialize"/>/
/// <see cref="Login"/>/<see cref="GetAD_Client_ID"/> (the Java method names are the interface's, so they are kept).</item>
/// <item><b>Event-validator tables</b>: Java inherits the <c>public static String[] tableEventValidators</c>/
/// <c>documentEventValidators</c> fields from the interface; a C# interface cannot hold shared static data, so the ported
/// interface declares them as instance properties and every implementing class must supply them. The two standard tables
/// (same Java values, built from the ported <c>EVENTMODELVALIDATOR_*</c> constants) are therefore declared here — the
/// same restatement the ported <c>ExportModelValidator</c> makes. This is the faithful C# expression of the inherited
/// Java data, not an addition.</item>
/// <item><b><c>initialize</c></b>: the Java parameter is typed <c>ModelValidationEngine</c>; the ported interface declares
/// it as <see cref="object"/> (see the interface remarks), so the body casts it back to
/// <see cref="ModelValidationEngine"/> — exactly as <c>ExportModelValidator</c> does. Any other argument fails with an
/// <see cref="InvalidCastException"/> instead of a Java compile error.</item>
/// </list>
/// <para><b>Java → C# substitutions</b> (house rules): <c>org.compiere.model.PO</c> → <see cref="PO"/>;
/// <c>MOrder</c>/<c>MOrderLine</c>/<c>MBPartner</c> are the ported models of <c>Compiere.Model.Documents</c>;
/// <c>I_C_Order.Table_Name</c>/<c>I_C_OrderLine.Table_Name</c> are the generated interface constants;
/// <c>PromotionRule.applyPromotions(order)</c> is the ported <see cref="PromotionRule"/> of the same namespace;
/// <c>order.getLines(boolean, String)</c> → <c>MOrder.getLines(bool, string?)</c>; <c>calculateTaxTotal()</c> →
/// <c>MOrder.calculateTaxTotal()</c>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>; <c>ol.getC_Charge_ID()</c> →
/// <see cref="X_C_OrderLine.C_Charge_ID"/>; <c>get_Value("PromotionCode")</c>/<c>get_Value("M_Promotion_ID")</c> →
/// <see cref="PO.Get_Value(string?)"/> (the values are untyped, so the Java <c>(String)</c>/<c>(Integer)</c> casts become
/// <c>as string</c> and <see cref="Convert.ToInt32(object, IFormatProvider)"/>); <c>get_TrxName()</c> →
/// <see cref="PO.Get_TrxName"/>; <c>getC_BPartner_ID()</c>/<c>getM_PriceList_ID()</c>/<c>getM_Warehouse_ID()</c>/
/// <c>getDateOrdered()</c> are the generated <c>X_C_Order</c> properties; <c>DB.executeUpdate(sql, id, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/> with the id as a positional parameter;
/// <c>DB.getSQLValue(trxName, sql, …)</c> → <see cref="DB.GetSQLValue(string?,string,object?[])"/>.</para>
/// <para><b>Generated relation getter</b>: Java's <c>order.getC_BPartner().getC_BP_Group_ID()</c> uses the generated
/// <c>getC_BPartner()</c> loader, which the ported <c>X_C_Order</c> does not emit; the same record is loaded with
/// <see cref="MBPartner"/> from <c>C_BPartner_ID</c> (the substitution <see cref="PromotionRule"/> makes for the same
/// call). Java wraps the call in a try/catch that ignores any failure; that structure is kept.</para>
/// <para><b>Exception handling</b>: Java's <c>docValidate</c> rethrows a <c>RuntimeException</c> unchanged and wraps any
/// other (checked) exception in <c>AdempiereException</c>. C# exceptions are all unchecked, so the wrap branch is
/// unreachable: the caught exception is rethrown unchanged, which is exactly what Java does for a
/// <c>RuntimeException</c> and for <c>AdempiereException</c> itself. The try/catch keeps the Java control flow visible.
/// <c>throws Exception</c> declarations have no C# counterpart and are omitted.</para>
/// <para><b>Y/N flags</b>: the columns this class reads are ints/strings only; no flag column is compared here.</para>
/// </remarks>
public class PromotionValidator : Compiere.Util.ModelValidator
{
    /// <summary>Client to be monitored (Java <c>private int m_AD_Client_ID</c>).</summary>
    private int m_AD_Client_ID;

    /// <summary>
    /// Correlation between the <see cref="Compiere.Util.ModelValidator"/> change-type constants and the
    /// <c>AD_Table_ScriptValidator.EventModelValidator</c> codes (Java <c>ModelValidator.tableEventValidators</c>).
    /// </summary>
    /// <remarks>Interface adaptation: Java inherits this static table from the interface; the ported interface requires
    /// it as an instance property, so the implementing class supplies the same values. See the type remarks.</remarks>
    public string[] TableEventValidators { get; } =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew, // TYPE_BEFORE_NEW = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange, // TYPE_BEFORE_CHANGE = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete, // TYPE_BEFORE_DELETE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew, // TYPE_AFTER_NEW = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange, // TYPE_AFTER_CHANGE = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete, // TYPE_AFTER_DELETE = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication, // TYPE_AFTER_NEW_REPLICATION = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication, // TYPE_AFTER_CHANGE_REPLICATION = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDeleteReplication, // TYPE_BEFORE_DELETE_REPLICATION = 9
    ];

    /// <summary>
    /// Correlation between the <see cref="Compiere.Util.ModelValidator"/> document-timing constants and the
    /// <c>AD_Table_ScriptValidator.EventModelValidator</c> codes (Java <c>ModelValidator.documentEventValidators</c>).
    /// </summary>
    /// <remarks>Interface adaptation as for <see cref="TableEventValidators"/>. Java's entry for
    /// <c>TIMING_PREPAREPOST = 17</c> is commented out there too, so the table ends at index 16.</remarks>
    public string[] DocumentEventValidators { get; } =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare, // TIMING_BEFORE_PREPARE = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeVoid, // TIMING_BEFORE_VOID = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeClose, // TIMING_BEFORE_CLOSE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReactivate, // TIMING_BEFORE_REACTIVATE = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect, // TIMING_BEFORE_REVERSECORRECT = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual, // TIMING_BEFORE_REVERSEACCRUAL = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeComplete, // TIMING_BEFORE_COMPLETE = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPrepare, // TIMING_AFTER_PREPARE = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterComplete, // TIMING_AFTER_COMPLETE = 9
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterVoid, // TIMING_AFTER_VOID = 10
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterClose, // TIMING_AFTER_CLOSE = 11
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReactivate, // TIMING_AFTER_REACTIVATE = 12
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseCorrect, // TIMING_AFTER_REVERSECORRECT = 13
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseAccrual, // TIMING_AFTER_REVERSEACCRUAL = 14
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePost, // TIMING_BEFORE_POST = 15
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost, // TIMING_AFTER_POST = 16
    ];

    /// <summary>
    /// Validate Document (Java <c>docValidate</c>).
    /// </summary>
    /// <param name="po">persistent object.</param>
    /// <param name="timing">see <c>TIMING_*</c> constants.</param>
    /// <returns>always <see langword="null"/> (errors are thrown).</returns>
    public string? DocValidate(PO po, int timing)
    {
        if (po is MOrder)
        {
            if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_PREPARE)
            {
                var order = (MOrder)po;
                try
                {
                    PromotionRule.applyPromotions(order);
                    order.getLines(true, null);
                    order.calculateTaxTotal();
                    order.SaveEx();
                    IncreasePromotionCounter(order);
                }
                catch (Exception)
                {
                    // Java rethrows RuntimeException unchanged and wraps a checked exception in AdempiereException.
                    // Every C# exception is unchecked, so the wrap branch is unreachable: rethrow unchanged.
                    throw;
                }
            }
            else if (timing == Compiere.Util.ModelValidator.TIMING_AFTER_VOID)
            {
                var order = (MOrder)po;
                DecreasePromotionCounter(order);
            }
        }
        return null;
    }

    /// <summary>Increments the promotion counter of the matching pre-conditions (Java <c>increasePromotionCounter</c>).</summary>
    /// <param name="order">order.</param>
    private void IncreasePromotionCounter(MOrder order)
    {
        MOrderLine[] lines = order.getLines(false, null);
        var promotionCode = order.Get_Value("PromotionCode") as string;
        foreach (var ol in lines)
        {
            if (ol.C_Charge_ID > 0)
            {
                var promotionIDValue = ol.Get_Value("M_Promotion_ID");
                if (promotionIDValue is not null
                    && Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture) > 0)
                {
                    var promotionID = Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture);
                    var M_PromotionPreCondition_ID = FindPromotionPreConditionId(
                        order, promotionCode, promotionID);
                    if (M_PromotionPreCondition_ID > 0)
                    {
                        var update = "UPDATE M_PromotionPreCondition SET PromotionCounter = PromotionCounter + 1 WHERE M_PromotionPreCondition_ID = ?";
                        DB.ExecuteUpdate(update, [M_PromotionPreCondition_ID], order.Get_TrxName());
                    }
                }
            }
        }
    }

    /// <summary>Decrements the promotion counter of the matching pre-conditions (Java <c>decreasePromotionCounter</c>).</summary>
    /// <param name="order">order.</param>
    private void DecreasePromotionCounter(MOrder order)
    {
        MOrderLine[] lines = order.getLines(false, null);
        var promotionCode = order.Get_Value("PromotionCode") as string;
        foreach (var ol in lines)
        {
            if (ol.C_Charge_ID > 0)
            {
                var promotionIDValue = ol.Get_Value("M_Promotion_ID");
                if (promotionIDValue is not null
                    && Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture) > 0)
                {
                    var promotionID = Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture);
                    var M_PromotionPreCondition_ID = FindPromotionPreConditionId(
                        order, promotionCode, promotionID);
                    if (M_PromotionPreCondition_ID > 0)
                    {
                        var update = "UPDATE M_PromotionPreCondition SET PromotionCounter = PromotionCounter - 1 WHERE M_PromotionPreCondition_ID = ?";
                        DB.ExecuteUpdate(update, [M_PromotionPreCondition_ID], order.Get_TrxName());
                    }
                }
            }
        }
    }

    /// <summary>
    /// Finds the id of the matching <c>M_PromotionPreCondition</c> row (Java <c>findPromotionPreConditionId</c>).
    /// </summary>
    /// <param name="order">order.</param>
    /// <param name="promotionCode">promotion code of the order, or <see langword="null"/>.</param>
    /// <param name="promotionID">promotion.</param>
    /// <returns>the pre-condition id, or 0 when nothing matches.</returns>
    private int FindPromotionPreConditionId(MOrder order, string? promotionCode,
        int promotionID)
    {
        var bpFilter = "M_PromotionPreCondition.C_BPartner_ID = ? OR M_PromotionPreCondition.C_BP_Group_ID = ? OR (M_PromotionPreCondition.C_BPartner_ID IS NULL AND M_PromotionPreCondition.C_BP_Group_ID IS NULL)";
        var priceListFilter = "M_PromotionPreCondition.M_PriceList_ID IS NULL OR M_PromotionPreCondition.M_PriceList_ID = ?";
        var warehouseFilter = "M_PromotionPreCondition.M_Warehouse_ID IS NULL OR M_PromotionPreCondition.M_Warehouse_ID = ?";
        var dateFilter = "M_PromotionPreCondition.StartDate <= ? AND (M_PromotionPreCondition.EndDate >= ? OR M_PromotionPreCondition.EndDate IS NULL)";

        var select = new StringBuilder();
        select.Append(" SELECT M_PromotionPreCondition.M_PromotionPreCondition_ID FROM M_PromotionPreCondition ")
            .Append(" WHERE")
            .Append(" (" + bpFilter + ")")
            .Append(" AND (").Append(priceListFilter).Append(")")
            .Append(" AND (").Append(warehouseFilter).Append(")")
            .Append(" AND (").Append(dateFilter).Append(")")
            .Append(" AND (M_PromotionPreCondition.M_Promotion_ID = ?)")
            .Append(" AND (M_PromotionPreCondition.IsActive = 'Y')");
        if (promotionCode is not null && promotionCode.Trim().Length > 0)
        {
            select.Append(" AND (M_PromotionPreCondition.PromotionCode = ?)");
        }
        else
        {
            select.Append(" AND (M_PromotionPreCondition.PromotionCode IS NULL)");
        }
        select.Append(" ORDER BY M_PromotionPreCondition.C_BPartner_ID Desc, M_PromotionPreCondition.C_BP_Group_ID Desc, M_PromotionPreCondition.M_PriceList_ID Desc, M_PromotionPreCondition.M_Warehouse_ID Desc, M_PromotionPreCondition.StartDate Desc");
        var M_PromotionPreCondition_ID = 0;
        var C_BP_Group_ID = 0;
        try
        {
            C_BP_Group_ID = new MBPartner(order.GetCtx(), order.C_BPartner_ID, order.Get_TrxName()).C_BP_Group_ID;
        }
        catch (Exception)
        {
            //	Java ignores the failure of the generated getC_BPartner() loader.
        }
        if (promotionCode is not null && promotionCode.Trim().Length > 0)
        {
            M_PromotionPreCondition_ID = DB.GetSQLValue(order.Get_TrxName(), select.ToString(), order.C_BPartner_ID,
                C_BP_Group_ID, order.M_PriceList_ID, order.M_Warehouse_ID, order.DateOrdered,
                order.DateOrdered, promotionID, promotionCode);
        }
        else
        {
            M_PromotionPreCondition_ID = DB.GetSQLValue(order.Get_TrxName(), select.ToString(), order.C_BPartner_ID,
                C_BP_Group_ID, order.M_PriceList_ID, order.M_Warehouse_ID, order.DateOrdered,
                order.DateOrdered, promotionID);
        }
        return M_PromotionPreCondition_ID;
    }

    /// <summary>
    /// Get Client to be monitored (Java <c>getAD_Client_ID</c>).
    /// </summary>
    /// <returns>AD_Client_ID.</returns>
    public int GetAD_Client_ID()
    {
        return m_AD_Client_ID;
    }

    /// <summary>
    /// Initialize Validation (Java <c>initialize</c>).
    /// </summary>
    /// <param name="engine">validation engine (interface-typed as <see cref="object"/>; see the type remarks).</param>
    /// <param name="client">client.</param>
    public void Initialize(object engine, MClient? client)
    {
        if (client is not null)
        {
            m_AD_Client_ID = client.GetAD_Client_ID();
        }
        var validationEngine = (ModelValidationEngine)engine;
        validationEngine.AddDocValidate(I_C_Order.Table_Name, this);
        validationEngine.AddModelChange(I_C_OrderLine.Table_Name, this);

    }

    /// <summary>
    /// User Login (Java <c>login</c>).
    /// </summary>
    /// <param name="AD_Org_ID">organization.</param>
    /// <param name="AD_Role_ID">role.</param>
    /// <param name="AD_User_ID">user.</param>
    /// <returns>always <see langword="null"/>.</returns>
    public string? Login(int AD_Org_ID, int AD_Role_ID, int AD_User_ID)
    {
        return null;
    }

    /// <summary>
    /// Model Change of a monitored table (Java <c>modelChange</c>).
    /// </summary>
    /// <param name="po">persistent object.</param>
    /// <param name="type"><c>TYPE_*</c> constant.</param>
    /// <returns>always <see langword="null"/>.</returns>
    /// <remarks>Java declares <c>throws Exception</c>; C# has no checked exceptions, so it is omitted.</remarks>
    public string? ModelChange(PO po, int type)
    {
        if (po is MOrderLine)
        {
            if (type == Compiere.Util.ModelValidator.TYPE_AFTER_DELETE)
            {
                var ol = (MOrderLine)po;
                var order = ol.getParent();
                var promotionCode = order.Get_Value("PromotionCode") as string;
                if (ol.C_Charge_ID > 0)
                {
                    var promotionIDValue = ol.Get_Value("M_Promotion_ID");
                    if (promotionIDValue is not null
                        && Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture) > 0)
                    {
                        var promotionID = Convert.ToInt32(promotionIDValue, CultureInfo.InvariantCulture);
                        var M_PromotionPreCondition_ID = FindPromotionPreConditionId(
                            order, promotionCode, promotionID);
                        if (M_PromotionPreCondition_ID > 0)
                        {
                            var update = "UPDATE M_PromotionPreCondition SET PromotionCounter = PromotionCounter - 1 WHERE M_PromotionPreCondition_ID = ?";
                            DB.ExecuteUpdate(update, [M_PromotionPreCondition_ID], order.Get_TrxName());
                        }
                    }
                }
            }
        }
        return null;
    }
}
