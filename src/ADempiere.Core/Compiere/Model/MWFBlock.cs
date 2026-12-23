using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Workflow block.
/// Port of <c>org.compiere.model.MWFBlock</c>.
/// </summary>
public class MWFBlock : X_AD_WF_Block
{
    private static readonly CCache<int, MWFBlock> s_cache = new("AD_WF_Block", 20);

    /// <summary>Loads a workflow block by ID.</summary>
    public MWFBlock(IDictionary<string, object?> ctx, int adWfBlockId, string? trxName = null)
        : base(ctx, adWfBlockId, trxName)
    {
    }

    /// <summary>Creates a workflow block from the current reader row.</summary>
    public MWFBlock(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Returns the cached workflow block, loading it when needed.</summary>
    public static MWFBlock Get(IDictionary<string, object?> ctx, int adWfBlockId)
    {
        var cached = s_cache.Get(adWfBlockId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MWFBlock(ctx, adWfBlockId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(adWfBlockId, retValue);
        }

        return retValue;
    }
}
