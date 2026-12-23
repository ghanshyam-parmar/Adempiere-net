using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Universal Product Substitution: replaces one product by another in all product BOM lines.
/// Port of <c>org.compiere.process.UniversalSubstitution</c> (48 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; <c>getParameterName()</c> →
/// <see cref="ProcessInfoParameter.GetParameterName"/>; <c>getParameterAsInt()</c> →
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/>.</item>
/// <item><c>log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>DB.prepareStatement(sql, get_TrxName())</c> plus <c>setInt(1, …)</c>/<c>setInt(2, …)</c> and
/// <c>executeUpdate()</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> with the two
/// positional parameters, then <see cref="SqlStatement.ExecuteUpdate"/>; the statement owns its connection and is
/// disposed with <c>using</c>.</item>
/// <item><c>AdempiereException</c> keeps the same message; Java's <c>throws Exception</c> declaration has no C#
/// counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the two parameter fields, <c>prepare()</c> and
/// <c>doIt()</c>).</para>
/// </remarks>
public class UniversalSubstitution : SvrProcess
{
    /// <summary>Product to replace.</summary>
    private int productId = 0;

    /// <summary>Replacement product.</summary>
    private int replacementId = 0;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (string.Equals(name, "M_Product_ID", StringComparison.Ordinal))
            {
                productId = para[i].GetParameterAsInt();
            }
            else if (string.Equals(name, "Substitute_ID", StringComparison.Ordinal))
            {
                replacementId = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (productId == 0 || replacementId == 0)
            throw new AdempiereException("Product and replacement product required");

        var update = "UPDATE PP_Product_BOMLine bb " +
            "SET M_PRODUCT_ID = ? " +
            "WHERE bb.M_PRODUCT_ID = ?";

        using var pstmt = DB.PrepareStatement(update, new object?[] { replacementId, productId }, Get_TrxName());
        var count = pstmt.ExecuteUpdate();

        return count + " BOM products updated";
    }
}
