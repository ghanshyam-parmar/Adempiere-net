using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Generate POS keys for each product.
/// Port of <c>org.compiere.process.PosKeyGenerate</c> (94 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the enhanced <c>for</c> loop over
/// <c>ProcessInfoParameter[]</c> becomes a <c>foreach</c>; <c>getParameterAsInt()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>FillMandatoryException</c> is ported (<c>Adempiere.Exceptions.FillMandatoryException</c>).</item>
/// <item><c>new Query(ctx, MProduct.Table_Name, where, trxName)</c> →
/// <c>Query(IDictionary&lt;string, object?&gt;, string, string?, string?)</c>; <c>setParameters</c> / list bind
/// parameters as <c>object?[]</c>; <c>setOnlyActiveRecords</c> / <c>setOrderBy</c> / <c>list()</c> →
/// <c>SetOnlyActiveRecords(bool)</c> / <c>SetOrderBy(string?)</c> / <c>List&lt;MProduct&gt;()</c>.</item>
/// <item><c>product.getName()</c> → the generated <c>X_M_Product.Name</c> property;
/// <c>getM_Product_ID()</c> → <c>X_M_Product.M_Product_ID</c>. <c>setC_POSKeyLayout_ID(...)</c>: the generated
/// property is read-only, so the equivalent generated setter is written as
/// <c>Set_ValueOfColumn(X_C_POSKey.COLUMNNAME_C_POSKeyLayout_ID, …)</c> on the same instance (the port's <c>Set_Value</c> is protected).</item>
/// <item><c>Env.ONE</c> → <c>1m</c> (the ported <c>Env</c> has no numeric constants); the value is unchanged.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class PosKeyGenerate : SvrProcess
{
    /// <summary>POS Key Layout.</summary>
    private int posKeyLayoutId = 0;

    /// <summary>Product Category.</summary>
    private int productCategoryId = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        foreach (var para in GetParameter())
        {
            if ("C_POSKeyLayout_ID".Equals(para.GetParameterName(), StringComparison.Ordinal))
            {
                posKeyLayoutId = para.GetParameterAsInt();
            }

            if ("M_Product_Category_ID".Equals(para.GetParameterName(), StringComparison.Ordinal))
            {
                productCategoryId = para.GetParameterAsInt();
            }
            else
            {
                log.Info("Parameter not found " + para.GetParameterName());
            }
        }

        if (posKeyLayoutId == 0)
        {
            posKeyLayoutId = GetRecord_ID();
        }
    }   //	prepare

    /// <summary>
    /// Generate keys for each product.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        if (posKeyLayoutId == 0)
        {
            throw new FillMandatoryException("C_POSKeyLayout_ID");
        }

        var count = 0;
        var where = "";
        object?[] parameters = [];
        if (productCategoryId > 0)
        {
            where = "M_Product_Category_ID = ? ";
            parameters = [productCategoryId];
        }

        var query = new Query(GetCtx(), MProduct.Table_Name, where, Get_TrxName())
            .SetParameters(parameters)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("Value");

        var products = query.List<MProduct>();

        foreach (var product in products)
        {
            var key = new MPOSKey(GetCtx(), 0, Get_TrxName());
            key.Name = product.Name;
            key.M_Product_ID = product.M_Product_ID;
            key.Set_ValueOfColumn("C_POSKeyLayout_ID", posKeyLayoutId);
            key.SeqNo = count * 10;
            key.Qty = 1m;   //	Env.ONE
            key.SaveEx();
            count++;
        }

        return "@Created@ " + count;
    }   //	doIt
}   //	PosKeyGenerate
