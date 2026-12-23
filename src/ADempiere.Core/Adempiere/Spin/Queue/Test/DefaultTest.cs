using Adempiere.Spin.Queue.Util;

namespace Adempiere.Spin.Queue.Test;

/// <summary>
/// Just a test for the queue service.
/// Port of <c>org.spin.queue.test.DefaultTest</c> (36 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: Java <c>extends QueueManager</c> →
/// <see cref="QueueManager"/>; <c>logger.warning(String)</c> uses the logger inherited from
/// <see cref="QueueManager"/> and becomes <c>logger.Warning(...)</c>; the overridden
/// <c>add</c>/<c>process</c> methods become <see cref="Add"/>/<see cref="Process"/>.</para>
/// </remarks>
public class DefaultTest : QueueManager
{
    /// <inheritdoc />
    public override void Add(int queueId)
    {
        logger.Warning("Queue Added: " + queueId);
    }

    /// <inheritdoc />
    public override void Process(int queueId)
    {
        logger.Warning("Queue Processed: " + queueId);
    }
}
