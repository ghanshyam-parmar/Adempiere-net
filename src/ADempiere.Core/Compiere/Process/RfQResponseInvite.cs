using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// RfQ Response - Invite: sends invites/reminders to the vendor to respond to the RfQ.
/// Port of <c>org.compiere.process.RfQResponseInvite</c> (72 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): the Java parameter loop that only logs unknown parameters becomes
/// the record id prepared through <see cref="SvrProcess.GetRecord_ID"/>; <c>throw new Exception(error)</c> →
/// <see cref="Adempiere.Exceptions.AdempiereException"/>; <c>log.info</c> → <see cref="CLogger.Info(string)"/>.</para>
/// <para><see cref="MRfQResponse.SendRfQ"/> is ported, so the invite path is complete; its documented PDF-attachment gap
/// (the layout/PDF engine is not ported) applies here too.</para>
/// </remarks>
public class RfQResponseInvite : SvrProcess
{
    /// <summary>RfQ Response id (Java <c>p_C_RfQResponse_ID</c>).</summary>
    private int cRfQResponseId;

    /// <summary>Logger (Java inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(RfQResponseInvite));

    /// <inheritdoc />
    protected override void Prepare()
    {
        cRfQResponseId = GetRecord_ID();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var response = new MRfQResponse(GetCtx(), cRfQResponseId, Get_TrxName());
        Log.Info("doIt - " + response);
        var error = response.CheckQuoteTotalAmtOnly();
        if (!string.IsNullOrEmpty(error))
        {
            throw new global::Adempiere.Exceptions.AdempiereException(error);
        }

        //	Send it
        if (response.SendRfQ())
        {
            return "OK";
        }

        //
        return "@Error@";
    }
}
