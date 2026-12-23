using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;

namespace Compiere.Model;

/// <summary>
/// Standard request template.
/// Port of <c>org.compiere.model.MStandardRequest</c>.
/// </summary>
public class MStandardRequest : X_R_StandardRequest
{
    /// <summary>Loads a standard request by ID.</summary>
    public MStandardRequest(IDictionary<string, object?> ctx, int rStandardRequestId, string? trxName = null)
        : base(ctx, rStandardRequestId, trxName)
    {
    }

    /// <summary>Creates a standard request from the current reader row.</summary>
    public MStandardRequest(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        var related = Get_ValueAsInt(GetColumnIndex("R_RequestRelated_ID"));
        if (related > 0 && related == Get_ValueAsInt(GetColumnIndex("R_StandardRequest_ID")))
        {
            throw new AdempiereException("@R_RequestRelated_ID@ @NotValid@");
        }

        return true;
    }
}
