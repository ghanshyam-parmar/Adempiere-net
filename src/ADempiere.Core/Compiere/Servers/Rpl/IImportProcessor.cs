using Compiere.Servers;

namespace Adempiere.Server.Rpl;

/// <summary>
/// Interface for an import processor (the plugin the <see cref="ReplicationProcessor"/> loads by the
/// <c>IMP_Processor_Type.JavaClass</c> name).
/// </summary>
/// <remarks>
/// Port of <c>org.adempiere.server.rpl.IImportProcessor</c> (serverRoot, 57 Java lines). Java's <c>Properties ctx</c> is the ported context
/// dictionary; Java's <c>throws Exception</c> becomes the .NET exception the caller catches.
/// </remarks>
public interface IImportProcessor
{
    /// <summary>Processes one run of the import processor (Java <c>process(Properties, ReplicationProcessor, String)</c>).</summary>
    /// <param name="ctx">the context.</param>
    /// <param name="replicationProcessor">the running server.</param>
    /// <param name="trxName">the transaction name, or <see langword="null"/>.</param>
    void Process(IDictionary<string, object?> ctx, ReplicationProcessor replicationProcessor, string? trxName);

    /// <summary>Stops the import processor (Java <c>stop()</c>).</summary>
    void Stop();
}
