using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate Invoice Payment Schedule.
/// Port of <c>org.compiere.process.InvoicePayScheduleValidate</c> (95 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c> -&gt; <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.GetRecord_ID"/>.</item>
/// <item><c>getParameter()</c> -&gt; <see cref="SvrProcess.GetParameter()"/>; the Java
/// <c>for (i ...) { if (para[i].getParameter() == null) ; else ... }</c> loop keeps its shape, and the Java empty
/// statement for a null parameter becomes an empty block with an explanatory comment (CS0642 forbids
/// <c>if (...) ;</c>). <c>log.log(Level.SEVERE, msg)</c> -&gt; <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>; <c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>MInvoicePaySchedule.getInvoicePaySchedule(ctx, 0, recordId, null)</c> -&gt;
/// <see cref="MInvoicePaySchedule.GetInvoicePaySchedule"/>. <c>getC_Invoice_ID()</c>/<c>getDueAmt()</c> -&gt; the generated
/// <see cref="X_C_InvoicePaySchedule.C_Invoice_ID"/> / <see cref="X_C_InvoicePaySchedule.DueAmt"/> properties;
/// <c>new MInvoice(ctx, id, null)</c>, <c>get_ID()</c>, <c>getGrandTotal()</c>, <c>setIsPayScheduleValid(...)</c>,
/// <c>saveEx()</c> -&gt; the ported <see cref="MInvoice"/> constructor, <see cref="PO.GetID"/>,
/// <see cref="MInvoice.GrandTotal"/>, <see cref="MInvoice.setIsPayScheduleValid(bool)"/> and
/// <see cref="PO.SaveEx()"/>.</item>
/// <item>Y/N flags: Java's generated <c>isValid()</c>/<c>setIsValid(boolean)</c> over the <c>IsValid</c> Y/N column
/// -&gt; <c>IsValid == "Y"</c> and <c>IsValid = valid ? "Y" : "N"</c>, following the port convention for generated
/// boolean columns.</item>
/// <item><c>Env.ZERO</c> -&gt; <see cref="decimal.Zero"/> (the ported <see cref="Env"/> has no <c>ZERO</c> member);
/// <c>BigDecimal.add</c> -&gt; <c>+=</c>; <c>getGrandTotal()</c> is non-null in Java, the port's
/// <see cref="MInvoice.GrandTotal"/> is nullable, so <c>?? decimal.Zero</c> is applied. <c>due != null</c> becomes a
/// <c>is decimal</c> pattern match (no nullable <c>.Value</c>).</item>
/// <item><c>Msg.parseTranslation(ctx, msg)</c> -&gt; <see cref="Msg.ParseTranslation"/>. Java's
/// <c>IllegalArgumentException</c> -&gt; the .NET <see cref="ArgumentException"/> with the same messages (house
/// convention). The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization); the unused
/// <c>org.compiere.util.Msg</c>/<c>org.compiere.util.Env</c> imports are the <see cref="Msg"/> type and
/// <see cref="Env"/> namespace already imported.</para>
/// </remarks>
public class InvoicePayScheduleValidate : SvrProcess
{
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
                //	Java: empty statement (a null parameter value is ignored).
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("C_InvoicePaySchedule_ID=" + GetRecord_ID());
        var schedule = MInvoicePaySchedule.GetInvoicePaySchedule(GetCtx(), 0, GetRecord_ID(), null);
        if (schedule.Length == 0)
        {
            throw new ArgumentException("InvoicePayScheduleValidate - No Schedule");
        }

        //	Get Invoice
        var invoice = new MInvoice(GetCtx(), schedule[0].C_Invoice_ID, null);
        if (invoice.GetID() == 0)
        {
            throw new ArgumentException("InvoicePayScheduleValidate - No Invoice");
        }

        //
        var total = decimal.Zero;	//	Env.ZERO
        for (var i = 0; i < schedule.Length; i++)
        {
            var due = schedule[i].DueAmt;
            if (due is decimal dueAmt)
            {
                total += dueAmt;
            }
        }

        var grandTotal = invoice.GrandTotal ?? decimal.Zero;
        var valid = grandTotal.CompareTo(total) == 0;
        invoice.setIsPayScheduleValid(valid);
        invoice.SaveEx();
        //	Schedule
        for (var i = 0; i < schedule.Length; i++)
        {
            if ((schedule[i].IsValid == "Y") != valid)
            {
                schedule[i].IsValid = valid ? "Y" : "N";
                schedule[i].SaveEx();
            }
        }

        var msg = "@OK@";
        if (!valid)
        {
            msg = "@GrandTotal@ = " + grandTotal
                  + " <> @Total@ = " + total
                  + "  - @Difference@ = " + (grandTotal - total);
        }

        return Msg.ParseTranslation(GetCtx(), msg);
    }	//	doIt
}	//	InvoicePayScheduleValidate
