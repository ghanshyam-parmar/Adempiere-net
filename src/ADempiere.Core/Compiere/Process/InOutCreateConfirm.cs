using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create Confirmation From Shipment.
/// Port of <c>org.compiere.process.InOutCreateConfirm</c> (76 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>(String)para[i].getParameter()</c> -&gt; <see cref="ProcessInfoParameter.GetParameterAsString()"/>.</item>
/// <item><c>new MInOut(...)</c> -&gt; the ported <see cref="MInOut"/>; <c>MInOutConfirm.create(...)</c> -&gt;
/// <see cref="MInOutConfirm.Create(MInOut, string?, bool)"/>; <c>get_ID()</c>/<c>getDocumentNo()</c> -&gt;
/// <see cref="PO.GetID"/> / <see cref="MInOut.GetDocumentNo"/> / <see cref="MInOutConfirm.GetDocumentNo"/>.</item>
/// <item><c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/>; <c>Exception</c> stays
/// <see cref="Exception"/>. Java's <c>throws Exception</c> declaration has no C# counterpart (no checked
/// exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class InOutCreateConfirm : SvrProcess
{
    /// <summary>Shipment.</summary>
    private int p_M_InOut_ID;

    /// <summary>Confirmation Type.</summary>
    private string? p_ConfirmType;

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
                continue;
            }

            if (name == "ConfirmType")
            {
                p_ConfirmType = para[i].GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }

        p_M_InOut_ID = GetRecord_ID();
    }	//	prepare

    /// <summary>
    /// Create Confirmation.
    /// </summary>
    /// <returns>Document number.</returns>
    protected override string? DoIt()
    {
        log.Info("M_InOut_ID=" + p_M_InOut_ID + ", Type=" + p_ConfirmType);
        var shipment = new MInOut(GetCtx(), p_M_InOut_ID, Get_TrxName());
        if (shipment.GetID() == 0)
        {
            throw new ArgumentException("Not found M_InOut_ID=" + p_M_InOut_ID);
        }
        //
        var confirm = MInOutConfirm.Create(shipment, p_ConfirmType, true);
        if (confirm is null)
        {
            throw new Exception("Cannot create Confirmation for " + shipment.GetDocumentNo());
        }
        //
        return confirm.GetDocumentNo();
    }	//	doIt
}	//	InOutCreateConfirm
