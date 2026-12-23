using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Chat type.
/// Port of <c>org.compiere.model.MChatType</c>.
/// </summary>
/// <remarks>
/// The moderation-type constant is declared here because the generator does not emit reference-list constants for
/// <c>CM_ChatType.ModerationType</c>; the value matches Java's <c>X_CM_ChatType</c>.
/// </remarks>
public class MChatType : X_CM_ChatType
{
    /// <summary>Moderation type: not moderated.</summary>
    public const string MODERATIONTYPE_NotModerated = "N";

    private static readonly CCache<int, MChatType> s_cache = new("CM_ChatType", 20);

    /// <summary>Loads a chat type by ID.</summary>
    public MChatType(IDictionary<string, object?> ctx, int cmChatTypeId, string? trxName = null)
        : base(ctx, cmChatTypeId, trxName)
    {
        if (cmChatTypeId == 0)
        {
            Set_ValueNoCheck("ModerationType", MODERATIONTYPE_NotModerated);
        }
    }

    /// <summary>Creates a chat type from the current reader row.</summary>
    public MChatType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached chat type, loading it when needed.</summary>
    public static MChatType Get(IDictionary<string, object?> ctx, int cmChatTypeId)
    {
        var cached = s_cache.Get(cmChatTypeId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MChatType(ctx, cmChatTypeId, null);
        if (retValue.GetID() != cmChatTypeId)
        {
            // Java's exact check: cache unless the record does not represent the requested id.
            s_cache.Put(cmChatTypeId, retValue);
        }

        return retValue;
    }
}
