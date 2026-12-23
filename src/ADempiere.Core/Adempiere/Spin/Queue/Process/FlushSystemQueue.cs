using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Model;
using Adempiere.Spin.Queue.Util;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Process;

/// <summary>
/// Generated process (Flush System Queue): processes the pending system-queue records in batches, honouring each
/// queue type's waiting time.
/// Port of <c>org.spin.queue.process.FlushSystemQueue</c> (135 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b> (house rules): <c>AtomicInteger</c> → <see cref="int"/> counters (the port has
/// no need for the atomic wrappers because the loop is sequential here); <c>AtomicReference&lt;Timestamp&gt;</c> →
/// plain <see cref="DateTime"/>; <c>Trx.run(lambda)</c> → <see cref="Trx.Run(Action{string})"/>;
/// <c>IntStream.range</c> → <c>for</c>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>GregorianCalendar.add</c> → <see cref="DateTime"/> arithmetic; <c>getLocalizedMessage()</c> →
/// <see cref="Exception.Message"/>; <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>.</para>
/// <para>Java's <c>QueueLoader.getInstance().getQueueManager(...)</c> fluent chain is used unchanged; the ported
/// <see cref="QueueManager.WithContext"/> returns <see cref="QueueManager"/> so the chain type-checks.</para>
/// <para><c>MADQueueType.TIMEUNIT_*</c> constants are not emitted by the C# generator, so the Java reference-list
/// values are declared as private constants here (same substitution the port uses elsewhere).</para>
/// </remarks>
public class FlushSystemQueue : FlushSystemQueueAbstract
{
    /// <summary>Time unit: Year (Java <c>MADQueueType.TIMEUNIT_Year</c>).</summary>
    private const string TIMEUNIT_YEAR = "Y";

    /// <summary>Time unit: Month (Java <c>MADQueueType.TIMEUNIT_Month</c>).</summary>
    private const string TIMEUNIT_MONTH = "M";

    /// <summary>Time unit: Week (Java <c>MADQueueType.TIMEUNIT_Week</c>).</summary>
    private const string TIMEUNIT_WEEK = "W";

    /// <summary>Time unit: Day (Java <c>MADQueueType.TIMEUNIT_Day</c>).</summary>
    private const string TIMEUNIT_DAY = "D";

    /// <summary>Time unit: Hour (Java <c>MADQueueType.TIMEUNIT_Hour</c>).</summary>
    private const string TIMEUNIT_HOUR = "H";

    /// <summary>Time unit: Minute (Java <c>MADQueueType.TIMEUNIT_Minute</c>).</summary>
    private const string TIMEUNIT_MINUTE = "N";

    /// <summary>Counter (Java <c>counter</c>).</summary>
    private int counter;

    /// <summary>Errors (Java <c>errors</c>).</summary>
    private int errors;
    /// <summary>Logger (inherited from <see cref="SvrProcess"/>; declared here for the Java <c>log</c> field).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(FlushSystemQueue));

    /// <inheritdoc />
    protected override string? DoIt()
    {
        if (GetBatchsToProcess() > 0
            && GetRecordsByBatch() > 0)
        {
            var whereClause = new System.Text.StringBuilder(I_AD_Queue.COLUMNNAME_Processed).Append(" = 'N'");
            var parameters = new List<object?>();
            if (GetQueueTypeId() > 0)
            {
                whereClause.Append(" AND ").Append(I_AD_Queue.COLUMNNAME_AD_QueueType_ID).Append(" = ?");
                parameters.Add(GetQueueTypeId());
            }

            var now = DateTime.Now;
            now = TimeUtil.GetDayTime(now, now);
            whereClause.Append(" AND ").Append(I_AD_Queue.COLUMNNAME_Updated).Append(" < ?");
            parameters.Add(now);
            var referenceTime = now;
            //	For batch
            Trx.Run(transactionName =>
            {
                for (var page = 0; page < GetBatchsToProcess(); page++)
                {
                    var queueIds = new Query(GetCtx(), I_AD_Queue.Table_Name, whereClause.ToString(), transactionName)
                        .SetParameters(parameters.ToArray())
                        .SetClient_ID()
                        .SetLimit(GetRecordsByBatch())
                        .SetOrderBy(I_AD_Queue.COLUMNNAME_Created)
                        .GetIDsAsList();
                    foreach (var queueId in queueIds)
                    {
                        //	Re-read per transaction, as Java does with the returned ids
                        var queueToProcess = new MADQueue(GetCtx(), queueId, transactionName);
                        if (IsValidToProcess(queueToProcess, referenceTime))
                        {
                            var queueManager = QueueLoader.GetInstance()
                                .GetQueueManager(queueToProcess.AD_QueueType_ID)
                                .WithContext(GetCtx())
                                .WithTransactionName(transactionName);
                            try
                            {
                                queueManager.Process(queueToProcess, IsDeleteAfterProcess());
                                counter++;
                            }
                            catch (Exception e)
                            {
                                errors++;
                                AddLog("@AD_Queue_ID@: [" + queueToProcess.ToString() + "]: " + e.Message);
                                log.Severe(queueToProcess.ToString() + ": " + e.Message);
                            }
                        }
                    }
                }
            });
        }

        return "@Processed@: " + counter + " @Errors@: " + errors;
    }

    /// <summary>Is the queue record old enough to be processed (Java <c>isValidToProcess</c>).</summary>
    /// <param name="queueToProcess">queue record.</param>
    /// <param name="now">reference time.</param>
    /// <returns>true when the waiting time elapsed.</returns>
    private bool IsValidToProcess(MADQueue queueToProcess, DateTime now)
        => AddWaitingTime(queueToProcess) < now;

    /// <summary>Adds the queue type's waiting time to the record's update time (Java <c>addWaitingTime</c>).</summary>
    /// <param name="queueToProcess">queue record.</param>
    /// <returns>time when the record may be processed.</returns>
    private DateTime AddWaitingTime(MADQueue queueToProcess)
    {
        var queueType = MADQueueType.GetById(GetCtx(), queueToProcess.AD_QueueType_ID,
            queueToProcess.Get_TrxName());
        if (queueType is not null
            && queueType.WaitingTime > 0
            && !global::Compiere.Util.Util.IsEmpty(queueType.TimeUnit))
        {
            var updated = queueToProcess.Updated ?? DateTime.Now;
            var waitingTime = queueType.WaitingTime;
            return queueType.TimeUnit switch
            {
                TIMEUNIT_YEAR => updated.AddYears(waitingTime),
                TIMEUNIT_MONTH => updated.AddMonths(waitingTime),
                TIMEUNIT_WEEK => updated.AddDays(7 * waitingTime),
                TIMEUNIT_DAY => updated.AddDays(waitingTime),
                TIMEUNIT_HOUR => updated.AddHours(waitingTime),
                TIMEUNIT_MINUTE => updated.AddMinutes(waitingTime),
                _ => updated,
            };
        }

        return queueToProcess.Updated ?? DateTime.Now;
    }
}
