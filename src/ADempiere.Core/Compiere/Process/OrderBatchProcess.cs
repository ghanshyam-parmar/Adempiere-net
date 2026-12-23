using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Order Batch Processing.
/// Port of <c>org.compiere.process.OrderBatchProcess</c> (87 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends the generated <c>OrderBatchProcessAbstract</c>, which is owned by the abstract-shells batch; the
/// port keeps the real inheritance (<see cref="OrderBatchProcessAbstract"/>) and therefore the generated
/// <c>getDocAction()</c> accessor, called here as <see cref="GetDocAction"/>.
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>getSelectionKeys().stream().forEach(orderId -&gt; process(orderId))</c> → a <c>foreach</c> over
/// <see cref="SvrProcess.GetSelectionKeys()"/> (nullable <see cref="List{T}"/> of <see cref="int"/>); the private Java
/// method <c>process(int)</c> is ported as <see cref="Process"/>.</item>
/// <item><c>Trx.run(trxName -&gt; ...)</c> → <see cref="Trx.Run(Action{string})"/> (the ported lambda overload, which
/// rolls back and rethrows on failure exactly like Java's <c>Trx.run</c>).</item>
/// <item><c>new MOrder(ctx, id, trxName)</c>, <c>order.setDocAction</c>, <c>order.processIt</c>, <c>order.saveEx</c>,
/// <c>order.getDocumentNo</c>, <c>order.getProcessMsg</c> and <c>order.toString</c> → the ported
/// <see cref="MOrder"/> with <see cref="MOrder.setDocAction(string?)"/>, <see cref="MOrder.ProcessIt"/>, the inherited
/// <see cref="PO.SaveEx()"/>, <see cref="MOrder.GetDocumentNo"/>, <see cref="MOrder.GetProcessMsg"/> and the
/// <see cref="PO"/>-based <see cref="object.ToString"/>.</item>
/// <item><c>log.info</c>/<c>log.warning</c> → <see cref="CLogger.Info(string)"/> / <see cref="CLogger.Warning(string)"/>.</item>
/// <item><c>addLog(0, null, null, msg)</c> → <see cref="SvrProcess.AddLog(int, DateTime?, decimal?, string?)"/>; the two
/// Java <c>null</c> arguments are the date and number columns.</item>
/// <item><c>AdempiereException</c> → the ported <see cref="AdempiereException"/> with the same message; the Java
/// <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares only the two counters, <c>doIt()</c> and <c>process(int)</c>).</para>
/// </remarks>
public class OrderBatchProcess : OrderBatchProcessAbstract
{
    /// <summary>Counter for processed orders.</summary>
    private int counter = 0;

    /// <summary>Counter for failed orders.</summary>
    private int errCounter = 0;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        foreach (var orderId in GetSelectionKeys()!)
        {
            Process(orderId);
        }

        //
        return "@Updated@=" + counter + ", @Errors@=" + errCounter;
    } //	doIt

    /// <summary>
    /// Process Order.
    /// </summary>
    /// <param name="orderId">order ID.</param>
    /// <returns><see langword="true"/> if ok.</returns>
    private bool Process(int orderId)
    {
        try
        {
            Trx.Run(trxName =>
            {
                var order = new MOrder(GetCtx(), orderId, trxName);
                log.Info(order.ToString());
                //
                order.setDocAction(GetDocAction());
                if (order.ProcessIt(GetDocAction()!))
                {
                    order.SaveEx();
                    AddLog(0, null, null, order.GetDocumentNo() + ": @OK@");
                }
                else
                {
                    AddLog(0, null, null, order.GetDocumentNo() + ": @Error@ " + order.GetProcessMsg());
                    throw new AdempiereException(order.GetDocumentNo() + ": @Error@ " + order.GetProcessMsg());
                }
            });
            //	Count it
            counter++;
        }
        catch (Exception e)
        {
            errCounter++;
            AddLog(e.Message);
            log.Warning(e.Message);
            return false;
        }

        return true;
    } //	process
} //	OrderBatchProcess
