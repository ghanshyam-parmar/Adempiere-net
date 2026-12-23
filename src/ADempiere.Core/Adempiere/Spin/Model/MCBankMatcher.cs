using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model;

namespace Adempiere.Spin.Model;

/// <summary>
/// Controller class for handling all methods of Bank Statement Matcher.
/// Port of <c>org.spin.model.MCBankMatcher</c> (56 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>X_C_BankMatcher</c> → <see cref="X_C_BankMatcher"/>;
/// <c>MBankStatementMatcher.getById(ctx, id)</c> → <see cref="MBankStatementMatcher.GetById"/>;
/// <c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified, as the naming rule
/// requires); <c>serialVersionUID</c> has no C# counterpart and is omitted.</para>
/// </remarks>
public class MCBankMatcher : X_C_BankMatcher
{
    /// <summary>Loads an existing bank matcher by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="cBankMatcherId">Bank matcher id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MCBankMatcher(IDictionary<string, object?> ctx, int cBankMatcherId, string? trxName)
        : base(ctx, cBankMatcherId, trxName)
    {
    }

    /// <summary>Creates a bank matcher from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MCBankMatcher(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (C_BankStatementMatcher_ID > 0
            && global::Compiere.Util.Util.IsEmpty(Description))
        {
            MBankStatementMatcher? matcher = MBankStatementMatcher.GetById(GetCtx(), C_BankStatementMatcher_ID);
            Description = matcher!.Name;
        }
        return base.BeforeSave(newRecord);
    }
}
