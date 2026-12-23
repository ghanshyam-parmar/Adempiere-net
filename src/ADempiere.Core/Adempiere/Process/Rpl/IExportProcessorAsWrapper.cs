using Adempiere.Util.Rpl;
using Compiere.Model;
using Compiere.Process;

namespace Adempiere.Process.Rpl;

/// <summary>
/// Export processor contract based on an <see cref="EntityWrapper"/> instead of a DOM document.
/// Port of <c>org.adempiere.process.rpl.IExportProcessorAsWrapper</c> (51 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.process.rpl</c> → C# namespace <c>Adempiere.Process.Rpl</c>, so its eventual home is
/// <c>Adempiere\Process\Rpl\IExportProcessorAsWrapper.cs</c>.</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?.</item>
/// <item><c>org.adempiere.util.rpl.EntityWrapper</c> → <see cref="EntityWrapper"/> (already ported in
/// <c>Adempiere.Util.Rpl</c>, the same Java-to-namespace mapping).</item>
/// <item><c>org.compiere.model.MEXPProcessor</c> → <see cref="MEXPProcessor"/> (ported).</item>
/// <item>Java <c>String trxName</c> → <see cref="string"/>?: the port types transaction names as nullable everywhere
/// (<c>Trx.TrxName</c> is <c>string?</c>, <c>TRXNAME_None</c> is <see langword="null"/>), and Java accepts
/// <see langword="null"/> here as well.</item>
/// <item><c>throws Exception</c> is not declared: C# has no checked exceptions.</item>
/// </list>
/// <para><b>Super-interface</b>: Java <c>extends IExportProcessorDefinition</c> (same Java package) →
/// <see cref="IExportProcessorDefinition"/> (ported, namespace <see cref="Compiere.Process"/>).</para>
/// <para><b>Rebase.</b> <c>Adempiere.Process.ExportHelper</c> documents this interface as absent and therefore does not
/// port the <c>isAssignableFrom(IExportProcessorAsWrapper.class)</c> branch (Java lines 211-232: it builds the wrapper
/// through <c>WrapperUtil.exportRecord(replicationEvent, replicationStrategy, exportFormat)</c> and calls
/// <c>process(ctx, exportProcessor, wrapper, trxName)</c>). The interface can now be named there — its
/// <see cref="EntityWrapper"/> parameter is already ported — but the branch stays incomplete until <c>WrapperUtil</c>
/// (Java <c>org.adempiere.process.rpl.exp.WrapperUtil</c>) is ported. No class in this Java source tree implements
/// <c>IExportProcessorAsWrapper</c> — <c>ExportHelper</c> and <c>WrapperUtil</c> only reference the type; the Java
/// implementations are supplied by deployments, exactly as for the document-based sibling <c>IExportProcessor</c>.</para>
/// </remarks>
public interface IExportProcessorAsWrapper : IExportProcessorDefinition
{
    /// <summary>
    /// Processes the export of the given entity wrapper.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="exportProcessor">Export processor configuration (<c>EXP_Processor</c>).</param>
    /// <param name="wrapper">The entity wrapper to export.</param>
    /// <param name="trxName">Transaction name, or <see langword="null"/> for no transaction.</param>
    void Process(IDictionary<string, object?> ctx, MEXPProcessor exportProcessor, EntityWrapper wrapper, string? trxName);
}
