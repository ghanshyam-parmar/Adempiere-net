using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Inventory Movement Confirmation Line.
/// Line-for-line port of <c>org.compiere.model.MMovementLineConfirm</c> (163 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Env.ZERO</c> → <c>0m</c> and <c>Env.ONE</c> → <c>1m</c> (the ported <c>Env</c> declares no arithmetic
/// constants); <c>setProcessed(false)</c> → the <c>"N"</c> flag.</para>
/// <para><b>Getter-only columns:</b> the generated <c>X_M_MovementLineConfirm.M_MovementConfirm_ID</c> is getter-only,
/// so Java's generated <c>setM_MovementConfirm_ID</c> in the parent constructor is written through
/// <see cref="PO.Set_ValueOfColumn(string, object?)"/> (the same <c>set_ValueNoCheck</c> semantics). The other columns
/// used here (<c>M_MovementLine_ID</c>, <c>TargetQty</c>, <c>ConfirmedQty</c>, <c>ScrappedQty</c>,
/// <c>DifferenceQty</c>, <c>Processed</c>) are settable generated properties.</para>
/// <para><b>Nullable arithmetic:</b> Java's <c>getTargetQty().compareTo(getConfirmedQty())</c> and the difference
/// calculation raise a <c>NullPointerException</c> on a null quantity; the port reads the columns with <c>?? 0m</c>,
/// which maps every non-null quantity to the same result and cannot crash (the convention of the ported
/// <c>MMovementConfirm</c>).</para>
/// <para><b>Compiled dependencies</b>: <see cref="MMovementConfirm"/> (parent constructor) and
/// <see cref="MMovementLine"/> (<c>setMovementLine</c>/<c>getLine</c>/<c>processLine</c>) are both ported.</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c> (no Java serialization); the commented-out
/// <c>setM_MovementConfirm_ID</c>/<c>setM_MovementLine_ID</c> lines of the standard constructor are kept as comments.
/// No other member is omitted.</para>
/// <para><b>Rebase note:</b> this real class replaces the absent-model surrogates documented in
/// <see cref="MMovementConfirm"/> (<c>CreateConfirmLine</c>, <c>GetConfirmLine</c>, <c>IsFullyConfirmed</c>,
/// <c>ProcessLine</c>, <c>RecalculateDifference</c>) and the omitted block of
/// <c>Compiere.Model.Documents.MMovement</c>; those files were not edited by this port and can be rebased onto it
/// without changing the persisted columns.</para>
/// </remarks>
public class MMovementLineConfirm : X_M_MovementLineConfirm
{
    /// <summary>Movement Line.</summary>
    private MMovementLine? m_line;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">ctx.</param>
    /// <param name="M_MovementLineConfirm_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MMovementLineConfirm(IDictionary<string, object?> ctx, int M_MovementLineConfirm_ID, string? trxName)
        : base(ctx, M_MovementLineConfirm_ID, trxName)
    {
        if (M_MovementLineConfirm_ID == 0)
        {
            //	setM_MovementConfirm_ID (0);	Parent
            //	setM_MovementLine_ID (0);
            ConfirmedQty = 0m;
            DifferenceQty = 0m;
            ScrappedQty = 0m;
            TargetQty = 0m;
            Processed = "N";
        }
    }

    /// <summary>M_MovementLineConfirm.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MMovementLineConfirm(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Parent Constructor.</summary>
    /// <param name="parent">parent.</param>
    public MMovementLineConfirm(MMovementConfirm parent)
        : this(parent.GetCtx(), 0, parent.Get_TrxName())
    {
        SetClientOrg(parent);
        Set_ValueOfColumn(COLUMNNAME_M_MovementConfirm_ID, parent.M_MovementConfirm_ID);
    }

    /// <summary>Set Movement Line.</summary>
    /// <param name="line">line.</param>
    public void SetMovementLine(MMovementLine line)
    {
        M_MovementLine_ID = line.M_MovementLine_ID;
        TargetQty = line.MovementQty;
        ConfirmedQty = TargetQty; //	suggestion
        m_line = line;
    }

    /// <summary>Get Movement Line.</summary>
    /// <returns>line.</returns>
    public MMovementLine GetLine()
    {
        if (m_line is null)
        {
            m_line = new MMovementLine(GetCtx(), M_MovementLine_ID, Get_TrxName());
        }
        return m_line;
    }

    /// <summary>Process Confirmation Line. - Update Movement Line.</summary>
    /// <returns>success.</returns>
    public bool ProcessLine()
    {
        var line = GetLine();

        //	line.setTargetQty(getTargetQty());                Adempiere-186 Changes
        //	line.setMovementQty(getConfirmedQty());
        line.TargetQty = ConfirmedQty;
        line.ConfirmedQty = ConfirmedQty;
        line.ScrappedQty = ScrappedQty;

        return line.Save(Get_TrxName());
    }

    /// <summary>Is Fully Confirmed.</summary>
    /// <returns>true if Target = Confirmed qty.</returns>
    public bool IsFullyConfirmed()
    {
        return (TargetQty ?? 0m) == (ConfirmedQty ?? 0m);
    }

    /// <summary>Before Delete - do not delete.</summary>
    /// <returns>false.</returns>
    protected override bool BeforeDelete()
    {
        return false;
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Difference = Target - Confirmed - Scrapped
        var difference = TargetQty ?? 0m;
        difference -= ConfirmedQty ?? 0m;
        difference -= ScrappedQty ?? 0m;
        DifferenceQty = difference;
        //
        return true;
    }
}
