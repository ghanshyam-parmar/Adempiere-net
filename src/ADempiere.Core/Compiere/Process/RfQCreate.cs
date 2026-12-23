using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Create RfQ Response from RfQ Topic.
/// Port of <c>org.compiere.process.RfQCreate</c> (120 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>ProcessInfoParameter[]</c> → the ported process-parameter
/// accessors (<see cref="SvrProcess.GetParameterAsBoolean(string)"/>); <c>"Y".equals(getParameter())</c> →
/// <see cref="SvrProcess.GetParameterAsBoolean(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Severe(string)"/>; <c>throw new Exception(error)</c> →
/// <see cref="Adempiere.Exceptions.AdempiereException"/>; <c>commitEx()</c> →
/// <see cref="PO.CommitEx(string?)"/>.</para>
/// <para>The parent constructors <c>MRfQResponse(MRfQ, MRfQTopicSubscriber)</c> and <c>sendRfQ()</c> are now ported on
/// <see cref="MRfQResponse"/>, so this process is complete (no substituted behaviour).</para>
/// </remarks>
public class RfQCreate : SvrProcess
{
    /// <summary>Send RfQ (Java <c>p_IsSendRfQ</c>).</summary>
    private bool isSendRfQ;

    /// <summary>RfQ id (Java <c>p_C_RfQ_ID</c>).</summary>
    private int cRfQId;

    /// <summary>Logger (Java inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(RfQCreate));

    /// <inheritdoc />
    protected override void Prepare()
    {
        isSendRfQ = GetParameterAsBoolean("IsSendRfQ");
        cRfQId = GetRecord_ID();
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var rfq = new MRfQ(GetCtx(), cRfQId, Get_TrxName());
        Log.Info("doIt - " + rfq + ", Send=" + isSendRfQ);
        var error = rfq.CheckQuoteTotalAmtOnly();
        if (!string.IsNullOrEmpty(error))
        {
            throw new global::Adempiere.Exceptions.AdempiereException(error);
        }

        var counter = 0;
        var sent = 0;
        var notSent = 0;

        //	Get all existing responses
        var responses = rfq.GetResponses(false, false);

        //	Topic
        var topic = new MRfQTopic(GetCtx(), rfq.C_RfQ_Topic_ID, Get_TrxName());
        var subscribers = topic.GetSubscribers();
        foreach (var subscriber in subscribers)
        {
            var skip = false;
            //	existing response
            foreach (var responseRow in responses)
            {
                if (subscriber.C_BPartner_ID == responseRow.C_BPartner_ID
                    && subscriber.C_BPartner_Location_ID == responseRow.C_BPartner_Location_ID)
                {
                    skip = true;
                    break;
                }
            }

            if (skip)
            {
                continue;
            }

            //	Create Response
            var response = new MRfQResponse(rfq, subscriber);
            if (response.GetID() == 0)	//	no lines
            {
                continue;
            }

            counter++;
            if (isSendRfQ)
            {
                CommitEx();
                if (response.SendRfQ())
                {
                    sent++;
                }
                else
                {
                    notSent++;
                }
            }
        }

        var retValue = "@Created@ " + counter;
        if (isSendRfQ)
        {
            retValue += " - @IsSendRfQ@=" + sent + " - @Error@=" + notSent;
        }

        return retValue;
    }
}
