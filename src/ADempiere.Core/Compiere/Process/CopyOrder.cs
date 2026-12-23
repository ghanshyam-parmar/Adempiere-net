using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Order and optionally close.
/// Port of <c>org.compiere.process.CopyOrder</c> (109 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>;
/// <c>(Timestamp)para[i].getParameter()</c> → <see cref="ProcessInfoParameter.GetParameterAsTimestamp()"/>;
/// <c>"Y".equals(para[i].getParameter())</c> → <see cref="ProcessInfoParameter.GetParameterAsBoolean()"/> (the ported
/// parameter reader implements exactly that <c>"Y"</c> test).</item>
/// <item><c>MDocType.get(ctx, id)</c> → <see cref="MDocType.Get(IDictionary{string,object?}, int)"/> (the cached
/// non-null overload); <c>dt.getC_DocType_ID()</c> → the generated <c>C_DocType_ID</c> property; <c>dt.isSOTrx()</c> →
/// the generated <c>IsSOTrx</c> <c>"Y"</c>/<c>"N"</c> flag compared with <c>"Y"</c>; <c>dt.getName()</c> → the generated
/// <c>Name</c> property.</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.</item>
/// <item><c>MOrder.copyFrom(...)</c> → <see cref="MOrder.copyFrom(MOrder, DateTime?, int, bool, bool, bool, string?)"/>
/// with the same arguments; <c>newOrder.setC_DocTypeTarget_ID(id)</c> → the generated <c>C_DocTypeTarget_ID</c>
/// property (the ported <see cref="MOrder"/> has no integer <c>setC_DocTypeTarget_ID</c> overload);
/// <c>newOrder.save()</c> → <see cref="PO.Save()"/>; <c>newOrder.getDocumentNo()</c> →
/// <see cref="MOrder.GetDocumentNo"/>.</item>
/// <item><c>MOrder.DOCACTION_Complete</c>/<c>MOrder.DOCACTION_Close</c>: the ported <see cref="MOrder"/> keeps those
/// constants private, so the identical values are taken from <see cref="DocAction.ACTION_Complete"/> /
/// <see cref="DocAction.ACTION_Close"/>; <c>original.setDocAction</c>/<c>processIt</c>/<c>saveEx</c> →
/// <see cref="MOrder.setDocAction(string?)"/>, <see cref="MOrder.ProcessIt"/> and <see cref="PO.SaveEx()"/>.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>; <c>IllegalStateException</c> →
/// <see cref="InvalidOperationException"/> (the same message is kept); <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>; the Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the four parameter fields, <c>prepare()</c> and <c>doIt()</c>;
/// the two commented-out <c>Env.setSOTrx</c>/<c>return</c> lines stay comments).</para>
/// </remarks>
public class CopyOrder : SvrProcess
{
    /// <summary>Order to Copy.</summary>
    private int p_C_Order_ID = 0;

    /// <summary>Document Type of new Order.</summary>
    private int p_C_DocType_ID = 0;

    /// <summary>New Doc Date.</summary>
    private DateTime? p_DateDoc = null;

    /// <summary>Close/Process Old Order.</summary>
    private bool p_IsCloseDocument = false;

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
            else if (string.Equals(name, "C_Order_ID", StringComparison.Ordinal))
                p_C_Order_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "C_DocType_ID", StringComparison.Ordinal))
                p_C_DocType_ID = para[i].GetParameterAsInt();
            else if (string.Equals(name, "DateDoc", StringComparison.Ordinal))
                p_DateDoc = para[i].GetParameterAsTimestamp();
            else if (string.Equals(name, "IsCloseDocument", StringComparison.Ordinal))
                p_IsCloseDocument = para[i].GetParameterAsBoolean();
            else
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
        }
    } //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("C_Order_ID=" + p_C_Order_ID
            + ", C_DocType_ID=" + p_C_DocType_ID
            + ", CloseDocument=" + p_IsCloseDocument);
        if (p_C_Order_ID == 0)
            throw new ArgumentException("No Order");
        var dt = MDocType.Get(GetCtx(), p_C_DocType_ID);
        if (dt.GetID() == 0)
            throw new ArgumentException("No DocType");
        if (p_DateDoc is null)
            p_DateDoc = DateTime.Now;
        //
        var from = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
        var newOrder = MOrder.copyFrom(from, p_DateDoc,
            dt.C_DocType_ID, dt.IsSOTrx == "Y", false, true, Get_TrxName());		//	copy ASI
        newOrder.C_DocTypeTarget_ID = p_C_DocType_ID;
        var OK = newOrder.Save();
        if (!OK)
            throw new InvalidOperationException("Could not create new Order");
        //
        if (p_IsCloseDocument)
        {
            var original = new MOrder(GetCtx(), p_C_Order_ID, Get_TrxName());
            original.setDocAction(DocAction.ACTION_Complete);
            original.ProcessIt(DocAction.ACTION_Complete);
            original.SaveEx();
            original.setDocAction(DocAction.ACTION_Close);
            original.ProcessIt(DocAction.ACTION_Close);
            original.SaveEx();
        }
        //
    //	Env.setSOTrx(getCtx(), newOrder.isSOTrx());
    //	return "@C_Order_ID@ " + newOrder.getDocumentNo();
        return dt.Name + ": " + newOrder.GetDocumentNo();
    } //	doIt
} //	CopyOrder
