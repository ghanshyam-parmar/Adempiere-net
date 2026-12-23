using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;

namespace Compiere.Process;

/// <summary>
/// Payment Selection Create From Invoice, used for Smart Browse (Create From Payroll Movement).
/// Port of <c>org.compiere.process.PSCreateFromHRMovement</c> (80 Java lines) together with the (empty) parameter
/// handling of its generated parent <c>org.compiere.process.PSCreateFromHRMovementAbstract</c> (52 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>PSCreateFromHRMovementAbstract</c>. That parent has no separate port on
/// disk (it is owned by another worker in this round), so its empty <c>prepare()</c> body — it declares no parameters —
/// is folded away and the concrete class's <c>prepare()</c> override keeps only the record-id validation, exactly as
/// Java ends up doing. The parent's unused process identity constants/accessors are not reproduced (no unused
/// members).
/// </para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>AtomicInteger sequence</c> → <see cref="int"/>; <c>sequence.set(...)</c> → assignment;
/// <c>sequence.getAndAdd(10)</c> hands the old value to the line constructor and then adds 10, which is written as the
/// constructor call followed by <c>sequence += 10</c>.</item>
/// <item><c>HashMap&lt;Integer, X_HR_Process&gt; payrollProcessMap</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/> to <see cref="X_HR_Process"/>; Java's <c>Optional.ofNullable(...).orElseGet(...)</c> cache lookup
/// → <see cref="Dictionary{TKey,TValue}.TryGetValue"/> with the same “load and cache on miss” body.</item>
/// <item><c>getSelectionKeys().forEach(key -&gt; …)</c> → <c>foreach</c> over <see cref="SvrProcess.GetSelectionKeys()"/>
/// (nullable list, null-forgiven because Java dereferences it); <c>getSelectionAsString</c>/
/// <c>getSelectionAsBigDecimal</c> → the same-named ported methods.</item>
/// <item><c>new MPaySelection(ctx, id, trxName)</c> → <see cref="MPaySelection"/>;
/// <c>getLastLineNo()</c> → <see cref="MPaySelection.GetLastLineNo"/>;
/// <c>new MPaySelectionLine(paySelection, seqNo, paymentRule)</c> →
/// <see cref="MPaySelectionLine(MPaySelection, int, string?)"/>;
/// <c>line.setHRMovement(...)</c> → <see cref="MPaySelectionLine.SetHRMovement(X_HR_Movement, int, decimal?, decimal?)"/>;
/// <c>line.saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; <c>AdempiereException</c> keeps the same message; Java's
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: the folded parent's process identity accessors; <c>serialVersionUID</c> (no Java
/// serialization).</para>
/// </remarks>
public class PSCreateFromHRMovement : SvrProcess
{
    /// <summary>Sequence.</summary>
    private int sequence = 10;

    /// <summary>Process Cache.</summary>
    private readonly Dictionary<int, X_HR_Process> payrollProcessMap = [];

    /// <inheritdoc />
    protected override void Prepare()
    {
        //	Java calls super.prepare(); the generated parent's body is empty and the parent has no separate port.
        //	Valid Record Identifier
        if (GetRecord_ID() <= 0)
        {
            throw new AdempiereException("@C_PaySelection_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Instance current Payment Selection
        var paySelection = new MPaySelection(GetCtx(), GetRecord_ID(), Get_TrxName());
        sequence = paySelection.GetLastLineNo();
        //	Loop for keys
        foreach (var key in GetSelectionKeys()!)
        {
            //	get values from result set
            int movementId = key;
            var paymentRule = GetSelectionAsString(key, "HRM_PaymentRule");
            var sourceAmount = GetSelectionAsBigDecimal(key, "HRM_Amount");
            var convertedAmount = GetSelectionAsBigDecimal(key, "HRM_ConvertedAmount");
            var line = new MPaySelectionLine(paySelection, sequence, paymentRule);
            sequence += 10; //	Java: sequence.getAndAdd(10) passes the old value and then adds 10
            //	Add Order
            var payrollMovement = new X_HR_Movement(GetCtx(), movementId, Get_TrxName());
            if (!payrollProcessMap.TryGetValue(payrollMovement.HR_Process_ID, out var payrollProcess))
            {
                var processFromMovement = new X_HR_Process(GetCtx(), payrollMovement.HR_Process_ID, Get_TrxName());
                payrollProcessMap.Add(payrollMovement.HR_Process_ID, processFromMovement);
                payrollProcess = processFromMovement;
            }

            //	Set from Payroll Movement and conversion type
            line.SetHRMovement(payrollMovement, payrollProcess.C_ConversionType_ID, sourceAmount, convertedAmount);
            //	Save
            line.SaveEx();
        }

        //	Default Ok
        return "@OK@";
    }
}
