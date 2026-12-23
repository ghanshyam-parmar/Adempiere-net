using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model.Documents;

/// <summary>
/// Discount schema line (price list) model.
/// Port of <c>org.compiere.model.MDiscountSchemaLine</c> (61 lines).
/// </summary>
/// <remarks>
/// <para>Staged document closure: the Java class lives in <c>org.compiere.model</c>; it is written into
/// <c>Compiere.Model.Documents</c> and <c>ADempiere.Core.csproj</c> currently excludes
/// <c>Compiere/Model/Documents/**</c> from compilation, so this file is staged rather than built.</para>
/// <para>Substitutions: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>.</para>
/// <para>Gap: Java's <c>serialVersionUID</c> has no .NET counterpart and is omitted (an unused constant would break the
/// repository's warnings-as-errors rule). The class only carries the two constructors, exactly as in Java.</para>
/// </remarks>
public class MDiscountSchemaLine : X_M_DiscountSchemaLine
{
    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mDiscountSchemaLineId">Discount schema line.</param>
    /// <param name="trxName">Transaction.</param>
    public MDiscountSchemaLine(IDictionary<string, object?> ctx, int mDiscountSchemaLineId, string? trxName = null)
        : base(ctx, mDiscountSchemaLineId, trxName)
    {
    } // MDiscountSchemaLine

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MDiscountSchemaLine(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    } // MDiscountSchemaLine
} // MDiscountSchemaLine
