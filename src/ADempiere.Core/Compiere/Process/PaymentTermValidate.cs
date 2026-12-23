using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Validate Payment Term and Schedule.
/// Port of <c>org.compiere.process.PaymentTermValidate</c> (69 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/> (the Java empty “ignore null value” branch
/// is kept); <c>log.log(Level.SEVERE, …)</c> → <see cref="CLogger.Log(LogLevel, string)"/> with
/// <see cref="LogLevel.Severe"/>.</item>
/// <item><c>new MPaymentTerm(ctx, id, trxName)</c> / <c>pt.validate()</c> / <c>pt.saveEx()</c> →
/// <see cref="MPaymentTerm"/> / <see cref="MPaymentTerm.Validate"/> / <see cref="PO.SaveEx()"/> (the Java
/// <c>validate()</c> consequence column is exposed by the same method, returning the validation message).</item>
/// <item><c>Msg.parseTranslation(getCtx(), "@OK@")</c> → <see cref="Msg.ParseTranslation"/>; Java's
/// <c>String.equals</c> textual identity → <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the project convention throws
/// <see cref="AdempiereException"/> with the same message (it extends Java's <c>AdempiereException</c>).</item>
/// </list>
/// <para>Omitted Java members: none (the class only declares <c>prepare()</c> and <c>doIt()</c>); <c>serialVersionUID</c>
/// has no C# counterpart.</para>
/// </remarks>
public class PaymentTermValidate : SvrProcess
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
                //	Nothing to do
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_PaymentTerm_ID=" + GetRecord_ID());
        var pt = new MPaymentTerm(GetCtx(), GetRecord_ID(), Get_TrxName());
        var msg = pt.Validate();
        pt.SaveEx();
        //
        var validMsg = Msg.ParseTranslation(GetCtx(), "@OK@");
        if (validMsg.Equals(msg, StringComparison.Ordinal))
        {
            return msg;
        }

        throw new AdempiereException(msg);
    } //	doIt
} //	PaymentTermValidate
