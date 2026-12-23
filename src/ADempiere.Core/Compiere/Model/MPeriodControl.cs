using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Period control (open/close status per document base type).
/// Port of <c>org.compiere.model.MPeriodControl</c>.
/// </summary>
/// <remarks>
/// Java's <c>MPeriodControl(MPeriod, String)</c> constructor is not ported because <c>MPeriod</c> is still queued;
/// the equivalent parameter list is available through the client/period constructor.
/// The period action/status constants are declared here because the generator does not emit reference-list constants for
/// <c>C_PeriodControl.PeriodAction</c>/<c>PeriodStatus</c>; the values match Java's <c>X_C_PeriodControl</c>.
/// </remarks>
public class MPeriodControl : X_C_PeriodControl
{
    /// <summary>Period action: no action.</summary>
    public const string PERIODACTION_NoAction = "-";

    /// <summary>Period status: never opened.</summary>
    public const string PERIODSTATUS_NeverOpened = "N";

    /// <summary>Period status: open.</summary>
    public const string PERIODSTATUS_Open = "O";

    /// <summary>Loads a period control by ID.</summary>
    public MPeriodControl(IDictionary<string, object?> ctx, int cPeriodControlId, string? trxName = null)
        : base(ctx, cPeriodControlId, trxName)
    {
        if (cPeriodControlId == 0)
        {
            Set_ValueNoCheck("PeriodAction", PERIODACTION_NoAction);
            Set_ValueNoCheck("PeriodStatus", PERIODSTATUS_NeverOpened);
        }
    }

    /// <summary>Creates a period control from the current reader row.</summary>
    public MPeriodControl(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a period control for a period and a document base type.</summary>
    public MPeriodControl(MPeriod period, string docBaseType)
        : this(period.GetCtx(), period.Get_ValueAsInt(period.GetColumnIndex("AD_Client_ID")),
            period.Get_ValueAsInt(period.GetColumnIndex("C_Period_ID")), docBaseType, period.Get_TrxName())
    {
    }
    // NOTE: previously documented as pending; MPeriod is now ported.
    // (it is gated on MDocType/MAcctSchema). Use MPeriodControl(ctx, clientId, periodId, docBaseType, trxName).

    /// <summary>Creates a period control for a client/period/base type.</summary>
    public MPeriodControl(IDictionary<string, object?> ctx, int adClientId, int cPeriodId, string? docBaseType,
        string? trxName)
        : this(ctx, 0, trxName)
    {
        SetClientOrg(adClientId, 0);
        Set_ValueNoCheck("C_Period_ID", cPeriodId);
        Set_ValueNoCheck("DocBaseType", docBaseType);
    }

    /// <summary>Whether the period is open.</summary>
    public bool IsOpen() => PeriodStatus == PERIODSTATUS_Open;

    /// <inheritdoc />
    public override string ToString()
        => "MPeriodControl[" + GetID() + "," + DocBaseType
           + ",Status=" + PeriodStatus
           + "]";
}
