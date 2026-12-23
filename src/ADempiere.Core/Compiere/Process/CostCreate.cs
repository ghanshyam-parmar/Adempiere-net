using Adempiere.Exceptions;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create/Update Costing for Product.
/// Port of <c>org.compiere.process.CostCreate</c> (73 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.Get_TrxName"/>;
/// <c>log.info</c> → <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/> (the Java empty “ignore null value” branch
/// is kept); <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>MProduct.get(ctx, id)</c> → <see cref="MProduct.Get(IDictionary{string,object?}, int)"/>. Java's
/// <c>MProduct.get</c> never returns <see langword="null"/> (it returns a record with ID 0 when not found), while the
/// ported <c>Get</c> is nullable, so the Java <c>get_ID() != p_M_Product_ID</c> check becomes
/// <c>product is null || product.GetID() != p_M_Product_ID</c>; the failure message is unchanged.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the project convention throws
/// <see cref="AdempiereException"/> with the same message.</item>
/// <item>The Java comment that disables <c>MCostDetail.processProduct(...)</c> (and the following
/// <c>//return "@Error@"</c>) is kept as a comment; only <c>@OK@</c> is reachable, exactly as in the Java source.</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares the product field, <c>prepare()</c> and <c>doIt()</c>);
/// <c>serialVersionUID</c> has no C# counterpart.</para>
/// </remarks>
public class CostCreate : SvrProcess
{
    /// <summary>Product.</summary>
    private int p_M_Product_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	log.fine("prepare - " + para[i]);
            if (para[i].GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("M_Product_ID".Equals(name, StringComparison.Ordinal))
            {
                p_M_Product_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("M_Product_ID=" + p_M_Product_ID);
        if (p_M_Product_ID == 0)
        {
            throw new AdempiereException("@NotFound@: @M_Product_ID@ = " + p_M_Product_ID);
        }

        var product = MProduct.Get(GetCtx(), p_M_Product_ID);
        if (product is null || product.GetID() != p_M_Product_ID)
        {
            throw new AdempiereException("@NotFound@: @M_Product_ID@ = " + p_M_Product_ID);
        }

        //
        //if (MCostDetail.processProduct(product, get_TrxName()))
        return "@OK@";
        //return "@Error@";
    } //	doIt
} //	CostCreate
