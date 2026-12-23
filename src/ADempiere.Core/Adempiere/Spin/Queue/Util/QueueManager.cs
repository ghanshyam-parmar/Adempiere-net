using System.Globalization;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Queue.Util;

/// <summary>
/// Queue manager: a fluent, transport-agnostic builder that creates the <c>AD_Queue</c> record for one entity and hands
/// its id to the concrete (per-transport) implementation, plus the processing helper that marks a queue record
/// processed/deleted.
/// Port of <c>org.spin.queue.util.QueueManager</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><b>Absent model</b>: <c>org.spin.queue.model.MADQueue</c> is not ported. Following the contract already inlined
/// in <see cref="Adempiere.Spin.Queue.Notification.DefaultNotifier"/>, the generated <see cref="X_AD_Queue"/> row is used
/// instead, with the same construct/assign/save sequence. Therefore <see cref="AddToQueue"/> returns
/// <see cref="X_AD_Queue"/> where Java returns <c>MADQueue</c>, and <see cref="Process"/> takes an
/// <see cref="X_AD_Queue"/>. <see cref="DefaultNotifier"/> repeats this same base contract inline; once this class is
/// staged and compiled, that repetition can be replaced by deriving from <see cref="QueueManager"/>.</item>
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/> (the context type of the ported models); <see cref="PO"/>/<see cref="MTable"/> stay
/// <c>Compiere.Model</c>; <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="AdempiereException"/>.</item>
/// <item><c>Util.isEmpty</c> → <see cref="Compiere.Util.Util.IsEmpty(string?)"/> (fully qualified, as the port's naming
/// rule requires); <c>java.util.logging.Logger</c> → <see cref="CLogger"/> (<c>getCLogger(Class)</c> →
/// <see cref="CLogger.GetCLogger(Type)"/>, <c>config</c>/<c>severe</c> → <see cref="CLogger.Config"/>/
/// <see cref="CLogger.Severe"/>); <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/> (the port's
/// convention for non-Adempiere exceptions).</item>
/// <item><b>Timestamp/BigDecimal</b>: Java's <c>new Timestamp(System.currentTimeMillis())</c> → the epoch-millisecond
/// value of <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>; <c>Timestamp.getNanos()</c> is reproduced as
/// <c>(mili % 1000) * 1_000_000</c> (the value the Java <c>Timestamp(long)</c> constructor stores).
/// <c>new BigDecimal(double)</c> → C#'s <see cref="decimal"/> conversion from <see cref="double"/>: the port keeps
/// Java's exact sequence (string concatenation → <c>Double.parseDouble</c> → BigDecimal), and the only difference is
/// that the C# conversion rounds to 15 significant digits where Java keeps the exact binary expansion. The target column
/// is <c>decimal?</c> (<see cref="X_AD_Queue.ProcessedOn"/>). Java's <c>setProcessed(boolean)</c> → the port's
/// <c>Processed</c> Y/N string column.</item>
/// <item>Java's checked exceptions have no C# counterpart; <c>delete(true)</c> → <see cref="PO.Delete(bool)"/>,
/// <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><b>Fluent/extensibility mapping</b>: Java's <c>final</c> methods are plain C# methods (C# members are
/// non-virtual by default); the Java methods that are not <c>final</c> (<c>withEntity</c> overloads, <c>clear</c>,
/// <c>addToQueue</c>, <c>process(MADQueue, boolean)</c>) are declared <see langword="virtual"/> so Java's override
/// points survive. The two abstract members stay <see langword="abstract"/>.</item>
/// <item><b>Null-context behaviour</b>: Java passes the (possibly null) context straight into the model, which then
/// fails; the port's models declare a non-nullable context, so the null-forgiving operator is used at the same call
/// boundaries and the runtime outcome is unchanged.</item>
/// </list>
/// </remarks>
public abstract class QueueManager
{
    /// <summary>Logger of the queue manager.</summary>
    protected static readonly CLogger logger = CLogger.GetCLogger(typeof(QueueManager));

    /// <summary>
    /// Default constructor.
    /// </summary>
    public QueueManager()
    {
        Clear();
    }

    /// <summary>Queue Type.</summary>
    private int queueTypeId;

    /// <summary>Description.</summary>
    private string? description;

    /// <summary>Table Id.</summary>
    private int tableId;

    /// <summary>Record Id.</summary>
    private int recordId;

    /// <summary>Organization.</summary>
    private int organizationId;

    /// <summary>Context.</summary>
    private IDictionary<string, object?>? context;

    /// <summary>Transaction Name.</summary>
    private string? transactionName;

    /// <summary>Persistence Object.</summary>
    private PO? entity;

    /// <summary>The description.</summary>
    /// <returns>The description.</returns>
    public string? GetDescription() => description;

    /// <summary>The context.</summary>
    /// <returns>The context.</returns>
    public IDictionary<string, object?>? GetContext() => context;

    /// <summary>The transaction name.</summary>
    /// <returns>The transaction name.</returns>
    public string? GetTransactionName() => transactionName;

    /// <summary>Sets the description.</summary>
    /// <param name="description">The description to set.</param>
    /// <returns>This instance.</returns>
    public QueueManager WithDescription(string? description)
    {
        this.description = description;
        return this;
    }

    /// <summary>The table id.</summary>
    /// <returns>The table id.</returns>
    public int GetTableId() => tableId;

    /// <summary>Sets the table id.</summary>
    /// <param name="tableId">The table id to set.</param>
    /// <returns>This instance.</returns>
    private QueueManager WithTableId(int tableId)
    {
        this.tableId = tableId;
        return this;
    }

    /// <summary>The record id.</summary>
    /// <returns>The record id.</returns>
    public int GetRecordId() => recordId;

    /// <summary>Sets the record id.</summary>
    /// <param name="recordId">The record id to set.</param>
    /// <returns>This instance.</returns>
    private QueueManager WithRecordId(int recordId)
    {
        this.recordId = recordId;
        return this;
    }

    /// <summary>Sets the transaction name.</summary>
    /// <param name="transactionName">The transaction name to set.</param>
    /// <returns>This instance.</returns>
    public QueueManager WithTransactionName(string? transactionName)
    {
        this.transactionName = transactionName;
        return this;
    }

    /// <summary>Sets the context.</summary>
    /// <param name="context">The context to set.</param>
    /// <returns>This instance.</returns>
    public QueueManager WithContext(IDictionary<string, object?>? context)
    {
        this.context = context;
        return this;
    }

    /// <summary>Sets the organization (only while no record id is set).</summary>
    /// <param name="organizationId">The organization id to set.</param>
    /// <returns>This instance.</returns>
    public QueueManager WithOrganizationId(int organizationId)
    {
        if (GetRecordId() <= 0)
        {
            this.organizationId = organizationId;
        }
        return this;
    }

    /// <summary>The entity.</summary>
    /// <returns>The entity.</returns>
    public PO? GetEntity() => entity;

    /// <summary>The queue type id.</summary>
    /// <returns>The queue type id.</returns>
    public int GetQueueTypeId() => queueTypeId;

    /// <summary>Sets the queue type id.</summary>
    /// <param name="queueTypeId">The queue type id to set.</param>
    /// <returns>This instance.</returns>
    public QueueManager WithQueueTypeId(int queueTypeId)
    {
        this.queueTypeId = queueTypeId;
        return this;
    }

    /// <summary>Sets the entity the queue record refers to.</summary>
    /// <param name="entity">The entity to set, or <see langword="null"/>.</param>
    /// <returns>This instance.</returns>
    public virtual QueueManager WithEntity(PO? entity)
    {
        this.entity = entity;
        if (entity is not null)
        {
            WithContext(entity.GetCtx())
                .WithTransactionName(entity.Get_TrxName())
                .WithOrganizationId(entity.GetAD_Org_ID())
                .WithTableId(entity.Get_Table_ID())
                .WithRecordId(entity.GetID());
        }
        else
        {
            logger.Config("Entity is null");
        }
        return this;
    }

    /// <summary>Sets the entity from a table id and a record id.</summary>
    /// <param name="tableId">The table id.</param>
    /// <param name="recordId">The record id.</param>
    /// <returns>This instance.</returns>
    public virtual QueueManager WithEntity(int tableId, int recordId)
    {
        if (GetContext() is null || GetTransactionName() is null)
        {
            throw new AdempiereException("@NotFound@");
        }
        MTable? tableEntity = MTable.Get(GetContext()!, tableId);

        return WithEntity(tableEntity?.GetPO(recordId, GetTransactionName()));
    }

    /// <summary>Clear Object.</summary>
    /// <returns>This instance.</returns>
    public virtual QueueManager Clear()
    {
        queueTypeId = 0;
        description = null;
        tableId = 0;
        recordId = 0;
        organizationId = 0;
        context = null;
        transactionName = null;
        entity = null;
        return this;
    }

    /// <summary>Add value to queue.</summary>
    /// <returns>The created queue record (Java's <c>MADQueue</c>; see the type remarks).</returns>
    public virtual X_AD_Queue AddToQueue()
    {
        if (context is null)
        {
            throw new AdempiereException("Context is mandatory");
        }
        if (queueTypeId <= 0)
        {
            throw new AdempiereException("Queue Type is mandatory");
        }
        X_AD_Queue queue = new X_AD_Queue(context, 0, transactionName);
        queue.AD_Org_ID = organizationId;
        queue.AD_QueueType_ID = queueTypeId;
        if (!global::Compiere.Util.Util.IsEmpty(GetDescription()))
        {
            queue.Description = GetDescription();
        }
        if (GetTableId() > 0)
        {
            queue.AD_Table_ID = GetTableId();
        }
        if (GetRecordId() > 0)
        {
            queue.Record_ID = GetRecordId();
        }
        //	Save
        queue.SaveEx();
        //	Call implementation for add to queue
        Add(queue.AD_Queue_ID);
        return queue;
    }

    /// <summary>Process a queue record.</summary>
    /// <param name="queueToProcess">The queue record to process.</param>
    /// <param name="deleteAfterProcess">Whether the record is deleted after processing.</param>
    public virtual void Process(X_AD_Queue? queueToProcess, bool deleteAfterProcess)
    {
        if (queueToProcess is null)
        {
            throw new AdempiereException("Queue is mandatory");
        }
        if (context is null)
        {
            throw new AdempiereException("Context is mandatory");
        }
        if (transactionName is null)
        {
            throw new AdempiereException("Transaction is mandatory");
        }
        //	Call abstract implementation
        bool processed = true;
        string? error = null;
        try
        {
            Process(queueToProcess.AD_Queue_ID);
        }
        catch (Exception e)
        {
            logger.Severe(e.Message);
            processed = false;
            error = e.Message;
        }
        //
        if (deleteAfterProcess)
        {
            queueToProcess.Delete(true);
        }
        else
        {
            //	Java: Timestamp ts = new Timestamp(System.currentTimeMillis());
            //	      mili = ts.getTime(); nano = ts.getNanos();
            long mili = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            int nano = (int)((mili % 1000) * 1_000_000);
            //	Java: Double.parseDouble(Long.toString(mili) + "." + Integer.toString(nano))
            double doublets = double.Parse(
                mili.ToString(CultureInfo.InvariantCulture) + "." + nano.ToString(CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture);
            //	Java: new BigDecimal(doublets)
            decimal bdtimestamp = (decimal)doublets;
            queueToProcess.ProcessedOn = bdtimestamp;
            queueToProcess.Processed = processed ? "Y" : "N";
            queueToProcess.SaveEx();
        }
        if (!processed)
        {
            throw new AdempiereException(error);
        }
    }

    /// <summary>
    /// This method is called after creating a generic queue record.
    /// </summary>
    /// <param name="queueId">Queue id.</param>
    public abstract void Add(int queueId);

    /// <summary>
    /// Method used to flush a record of queue; implement it in the child class.
    /// </summary>
    /// <param name="queueId">Queue id.</param>
    public abstract void Process(int queueId);
}
