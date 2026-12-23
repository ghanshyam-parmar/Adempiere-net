using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create checks from the payment selection lines.
/// Port of <c>org.compiere.process.PaySelectionCreateCheck</c> (152 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Line-for-line port: the same two parameters (<c>PaymentRule</c> plus the <c>C_PaySelection_ID</c> record id), the
/// same Direct-Debit clearing of the parameter, the same "add to an existing check of the same business partner, else
/// create a new one" loop and the same <c>@C_PaySelectionCheck_ID@ - #count</c> return value.
/// </para>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>getParameterAsString</c>/<c>getRecord_ID</c> → <see cref="SvrProcess.GetParameterAsString(string?)"/>/
/// <see cref="SvrProcess.GetRecord_ID"/>; <c>ArrayList</c> → <see cref="List{T}"/>; Java's
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/> and <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/> (the CLR equivalents used elsewhere in the port).</item>
/// <item>The Java class is <c>@Deprecated</c>; the port keeps it with the <see cref="ObsoleteAttribute"/> the ported
/// <c>MAlertRule</c>/<c>MBPBankAccount</c> use for Java's deprecated members.</item>
/// <item><c>X_C_Order.PAYMENTRULE_DirectDebit</c> is not emitted by the C# generator; the value is the identical
/// constant already declared by the ported <see cref="MPaySelectionLine.PAYMENTRULE_DirectDebit"/> (the substitution
/// that class documents).</item>
/// <item><b>Return-type gap of <c>MPaySelection.getLines</c>:</b> Java returns <c>MPaySelectionLine[]</c>, while the
/// ported <see cref="MPaySelection.GetLines(bool)"/> returns the generated <see cref="Adempiere.Core.Domains.Models.X_C_PaySelectionLine"/>
/// rows (the gap its type remarks document; <c>MPaySelectionLine</c> itself is ported now). The loop therefore loads the
/// line model from the same row id (<see cref="MPaySelectionLine"/>'s <c>(ctx, id, trxName)</c> constructor) before the
/// identical Java body runs. The generated flags are <see cref="string"/> Y/N values:
/// <c>isActive()</c>/<c>isProcessed()</c> → <c>IsActive == "Y"</c>/<c>Processed == "Y"</c>;
/// <c>setProcessed(true)</c> → <c>Processed = "Y"</c>.</item>
/// <item><c>BP.getName()</c> → the generated <see cref="Compiere.Model.Documents.MBPartner"/> <c>Name</c> property; Java
/// dereferenced the (possibly null) <c>MBPartner.get</c> result, so the port keeps <c>!</c> at the same place.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
[Obsolete("Deprecated in Java.")]
public class PaySelectionCreateCheck : SvrProcess
{
    /// <summary>Target Payment Rule.</summary>
    private string? p_PaymentRule;

    /// <summary>Payment Selection.</summary>
    private int p_C_PaySelection_ID = 0;

    /// <summary>The checks.</summary>
    private readonly List<MPaySelectionCheck> paySelectionChecks = [];

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //  Nothing to do
            }
            else if ("PaymentRule".Equals(name))
            {
                p_PaymentRule = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_C_PaySelection_ID = GetRecord_ID();
        if (p_PaymentRule is not null && p_PaymentRule.Equals(MPaySelectionLine.PAYMENTRULE_DirectDebit))
        {
            p_PaymentRule = null;
        }
    }   //  prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("C_PaySelection_ID=" + p_C_PaySelection_ID
            + ", PaymentRule=" + p_PaymentRule);

        var paySelection = new MPaySelection(GetCtx(), p_C_PaySelection_ID, Get_TrxName());
        if (paySelection.GetID() == 0)
        {
            throw new ArgumentException("Not found C_PaySelection_ID=" + p_C_PaySelection_ID);
        }

        if (paySelection.Processed == "Y")
        {
            throw new ArgumentException("@Processed@");
        }

        foreach (var generatedLine in paySelection.GetLines(false))
        {
            //	Java's foreach runs over MPaySelectionLine[]; the port's getLines returns the generated rows (see the type
            //	remarks), so the line model is loaded from the identical row before the Java body runs.
            var paySelectionLine = new MPaySelectionLine(GetCtx(), generatedLine.C_PaySelectionLine_ID, Get_TrxName());
            if (paySelectionLine.IsActive != "Y" || paySelectionLine.Processed == "Y")
            {
                continue;
            }

            CreateCheck(paySelectionLine);
        }

        //
        paySelection.SetProcessed(true);
        paySelection.SaveEx();

        return "@C_PaySelectionCheck_ID@ - #" + paySelectionChecks.Count;
    }   //  doIt

    /// <summary>
    /// Create Check from line.
    /// </summary>
    /// <param name="line">Payment selection line.</param>
    private void CreateCheck(MPaySelectionLine line)
    {
        //	Try to find one
        for (var i = 0; i < paySelectionChecks.Count; i++)
        {
            var check = paySelectionChecks[i];
            //	Add to existing
            if (check.C_BPartner_ID == line.GetInvoice().C_BPartner_ID)
            {
                check.AddLine(line);
                if (!check.Save())
                {
                    throw new InvalidOperationException("Cannot save MPaySelectionCheck");
                }

                line.C_PaySelectionCheck_ID = check.C_PaySelectionCheck_ID;
                line.Processed = "Y";
                if (!line.Save())
                {
                    throw new InvalidOperationException("Cannot save MPaySelectionLine");
                }

                return;
            }
        }

        //	Create new
        var paymentRule = line.PaymentRule;
        if (p_PaymentRule is not null)
        {
            if (!MPaySelectionLine.PAYMENTRULE_DirectDebit.Equals(paymentRule))
            {
                paymentRule = p_PaymentRule;
            }
        }

        var newCheck = new MPaySelectionCheck(line, paymentRule);
        if (!newCheck.IsValid())
        {
            var cBPartnerId = newCheck.C_BPartner_ID;
            var bp = MBPartner.Get(GetCtx(), cBPartnerId);
            var msg = "@NotFound@ @C_BP_BankAccount@: " + bp!.Name;
            throw new AdempiereUserError(msg);
        }

        if (!newCheck.Save())
        {
            throw new InvalidOperationException("Cannot save MPaySelectionCheck");
        }

        line.C_PaySelectionCheck_ID = newCheck.C_PaySelectionCheck_ID;
        line.Processed = "Y";
        if (!line.Save())
        {
            throw new InvalidOperationException("Cannot save MPaySelectionLine");
        }

        paySelectionChecks.Add(newCheck);
    }   //  createCheck
}   //  PaySelectionCreateCheck
