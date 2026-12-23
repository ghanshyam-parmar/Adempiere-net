using Compiere.Util;

namespace Adempiere.Impl;

/// <summary>
/// Business-logic message facade delegating to <see cref="Msg"/>.
/// Port of <c>org.adempiere.impl.MsgBL</c>.
/// </summary>
public class MsgBL
{
    /// <summary>Parses a translation string.</summary>
    public string ParseTranslation(IDictionary<string, object?> ctx, string? message)
        => Msg.ParseTranslation(ctx, message);
}
