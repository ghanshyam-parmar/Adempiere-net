using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Lines (RfQ).
/// Port of <c>org.compiere.process.RfQCopyLines</c> (108 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>
/// (the ported parameter type reads the same numeric value); the second Java parameter <c>C_RfQ_ID</c> is the "from"
/// RfQ and <c>getRecord_ID()</c> is the "to" RfQ, exactly as in Java.</item>
/// <item><c>new MRfQ(ctx, id, trxName)</c> → the ported <see cref="MRfQ"/>; <c>get_ID()</c> → <see cref="PO.GetID"/>;
/// <c>from.getLines()</c> → <see cref="MRfQ.GetLines()"/>.</item>
/// <item><c>new MRfQLine(to)</c> → <see cref="MRfQLine(MRfQ)"/>; <c>setLine</c>/<c>setDescription</c>/<c>setHelp</c>/
/// <c>setM_Product_ID</c>/<c>setM_AttributeSetInstance_ID</c>/<c>setDeliveryDays</c> → the generated
/// <c>X_C_RfQLine</c> properties (<c>Line</c>, <c>Description</c>, <c>Help</c>, <c>M_Product_ID</c>,
/// <c>M_AttributeSetInstance_ID</c>, <c>DeliveryDays</c>); <c>lines[i].getQtys()</c> →
/// <see cref="MRfQLine.GetQtys()"/>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>new MRfQLineQty(newLine)</c> → <see cref="MRfQLineQty(MRfQLine)"/>; <c>setC_UOM_ID</c>/<c>setQty</c>/
/// <c>setMargin</c> → the generated <c>X_C_RfQLineQty</c> properties; <c>setIsOfferQty(isOfferQty())</c> and
/// <c>setIsPurchaseQty(isPurchaseQty())</c> are the Java boolean setters over <c>"Y"</c>/<c>"N"</c> flags, ported per the
/// house Y/N rule as <c>flag == "Y" ? "Y" : "N"</c>; <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> with the same message; <c>log.info</c> →
/// <see cref="CLogger.Info(string)"/>; the Java <c>throws Exception</c> declaration has no C# counterpart.</item>
/// </list>
/// <para>Omitted Java members: none (the class declares the two RfQ-id fields, <c>prepare()</c> and <c>doIt()</c>; the
/// commented-out <c>setDateWorkStart</c>/<c>setDateWorkComplete</c> calls stay comments).</para>
/// </remarks>
public class RfQCopyLines : SvrProcess
{
    /// <summary>From RfQ.</summary>
    private int p_From_RfQ_ID = 0;

    /// <summary>To RfQ.</summary>
    private int p_To_RfQ_ID = 0;

    /// <summary>
    /// Prepare.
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
            else if (string.Equals(name, "C_RfQ_ID", StringComparison.Ordinal))
                p_From_RfQ_ID = para[i].GetParameterAsInt();
            else
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
        }

        p_To_RfQ_ID = GetRecord_ID();
    } //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - From_RfQ_ID=" + p_From_RfQ_ID + ", To_RfQ_ID=" + p_To_RfQ_ID);
        //
        var to = new MRfQ(GetCtx(), p_To_RfQ_ID, Get_TrxName());
        if (to.GetID() == 0)
            throw new ArgumentException("No To RfQ found");
        var from = new MRfQ(GetCtx(), p_From_RfQ_ID, Get_TrxName());
        if (from.GetID() == 0)
            throw new ArgumentException("No From RfQ found");

        //	Copy Lines
        var counter = 0;
        var lines = from.GetLines();
        for (var i = 0; i < lines.Length; i++)
        {
            var newLine = new MRfQLine(to);
            newLine.Line = lines[i].Line;
            newLine.Description = lines[i].Description;
            newLine.Help = lines[i].Help;
            newLine.M_Product_ID = lines[i].M_Product_ID;
            newLine.M_AttributeSetInstance_ID = lines[i].M_AttributeSetInstance_ID;
        //	newLine.setDateWorkStart();
        //	newLine.setDateWorkComplete();
            newLine.DeliveryDays = lines[i].DeliveryDays;
            newLine.SaveEx();
            //	Copy Qtys
            var qtys = lines[i].GetQtys();
            for (var j = 0; j < qtys.Length; j++)
            {
                var newQty = new MRfQLineQty(newLine);
                newQty.C_UOM_ID = qtys[j].C_UOM_ID;
                newQty.Qty = qtys[j].Qty;
                newQty.IsOfferQty = qtys[j].IsOfferQty == "Y" ? "Y" : "N";
                newQty.IsPurchaseQty = qtys[j].IsPurchaseQty == "Y" ? "Y" : "N";
                newQty.Margin = qtys[j].Margin;
                newQty.SaveEx();
            }

            counter++;
        }	//	copy all lines

        //
        return "# " + counter;
    } //	doIt
}
