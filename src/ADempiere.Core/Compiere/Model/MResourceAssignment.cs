using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Resource assignment (time booking on a resource).
/// Port of <c>org.compiere.model.MResourceAssignment</c>.
/// </summary>
public class MResourceAssignment : X_S_ResourceAssignment
{
    /// <summary>Loads an assignment by ID.</summary>
    public MResourceAssignment(IDictionary<string, object?> ctx, int sResourceAssignmentId, string? trxName = null)
        : base(ctx, sResourceAssignmentId, trxName)
    {
        p_info?.SetUpdateable(true); // The default table is not updateable

        // Default values.
        if (sResourceAssignmentId == 0)
        {
            Set_ValueNoCheck("AssignDateFrom", DateTime.Now);
            Set_ValueNoCheck("Qty", 1.0m);
            Name = ".";
            Set_ValueNoCheck("IsConfirmed", "N");
        }
    }

    /// <summary>Creates an assignment from the current reader row.</summary>
    public MResourceAssignment(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        // NOTE: Java's afterSave contains only a commented-out database trigger definition; it returns success.
        return success;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MResourceAssignment[ID=" + GetID()
           + ",S_Resource_ID=" + Get_ValueAsInt(GetColumnIndex("S_Resource_ID"))
           + ",From=" + AssignDateFrom
           + ",To=" + AssignDateTo
           + ",Qty=" + Qty
           + "]";

    /// <inheritdoc />
    protected override bool BeforeDelete()
    {
        // Allow deletion only when not confirmed.
        return IsConfirmed != "Y";
    }
}
