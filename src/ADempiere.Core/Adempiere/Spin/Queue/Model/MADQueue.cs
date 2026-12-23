using System.Data.Common;
using Adempiere.Core.Domains.Models;

namespace Adempiere.Spin.Queue.Model;

/// <summary>
/// Queue model.
/// Port of <c>org.spin.queue.model.MADQueue</c> (47 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>java.util.Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; the generated base class <c>X_AD_Queue</c> → <see cref="X_AD_Queue"/>;
/// <c>serialVersionUID</c> has no C# counterpart and is omitted.</para>
/// <para><b>Y/N flag</b>: Java's <c>isProcessed()</c> (the generated boolean accessor over the Y/N
/// <c>Processed</c> column) is rendered as <c>"Y".Equals(Processed)</c>, the port's convention for boolean
/// accessors over Y/N string columns. The other getters map one-to-one to the generated properties.</para>
/// </remarks>
public class MADQueue : X_AD_Queue
{
    /// <summary>Loads an existing queue record by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="queueId">Queue id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADQueue(IDictionary<string, object?> ctx, int queueId, string? trxName)
        : base(ctx, queueId, trxName)
    {
    }

    /// <summary>Creates a queue record from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADQueue(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MQueue [getAD_Queue_ID()=" + AD_Queue_ID + ", getAD_QueueType_ID()=" + AD_QueueType_ID
            + ", getAD_Table_ID()=" + AD_Table_ID + ", getDescription()=" + Description
            + ", isProcessed()=" + "Y".Equals(Processed) + ", getProcessedOn()=" + ProcessedOn
            + ", getRecord_ID()=" + Record_ID + ", getUUID()=" + UUID + "]";
    }
}
