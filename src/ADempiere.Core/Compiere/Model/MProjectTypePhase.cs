using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Project type phase.
/// Port of <c>org.compiere.model.MProjectTypePhase</c>.
/// </summary>
public class MProjectTypePhase : X_C_Phase
{
    /// <summary>Loads a project type phase by ID.</summary>
    public MProjectTypePhase(IDictionary<string, object?> ctx, int cPhaseId, string? trxName = null)
        : base(ctx, cPhaseId, trxName)
    {
        if (cPhaseId == 0)
        {
            SeqNo = 0;
            StandardQty = 0m;
        }
    }

    /// <summary>Creates a project type phase from the current reader row.</summary>
    public MProjectTypePhase(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>The tasks of this phase, ordered by sequence.</summary>
    public List<MProjectTypeTask> GetTasks()
        => new Query(GetCtx(), MProjectTypeTask.Table_Name,
                MProjectTypeTask.COLUMNNAME_C_Phase_ID + "=?", Get_TrxName())
            .SetClient_ID()
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Phase_ID")))
            .SetOrderBy(COLUMNNAME_SeqNo)
            .List<MProjectTypeTask>();
}
