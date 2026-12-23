using System.Xml;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process.Rpl;

/// <summary>
/// Export processor: turns a replication document into its transport payload (JMS topic, file, ...).
/// Port of <c>org.adempiere.process.rpl.IExportProcessor</c> (45 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.adempiere.process.rpl</c> → C# namespace <c>Adempiere.Process.Rpl</c> (the parent of the
/// namespace the port already uses for the Java sub-package: <c>Adempiere.Process.Rpl.Exp</c>), so its eventual home is
/// <c>Adempiere\Process\Rpl\IExportProcessor.cs</c>.</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?.</item>
/// <item><c>org.compiere.model.MEXPProcessor</c> → <see cref="MEXPProcessor"/> (ported); <c>org.compiere.util.Trx</c> →
/// <see cref="Trx"/> (ported).</item>
/// <item><c>org.w3c.dom.Document</c> → <see cref="XmlDocument"/>, the platform DOM the rest of the port uses.</item>
/// <item><c>throws Exception</c> is not declared: C# has no checked exceptions. Implementations are free to throw, and
/// the Java implementations do (for example the topic exporter throws on a missing parameter or a transport
/// failure).</item>
/// </list>
/// <para><b>Super-interface</b>: Java <c>extends IExportProcessorDefinition</c> (same Java package) →
/// <see cref="IExportProcessorDefinition"/>, already ported. It is published in namespace
/// <see cref="Compiere.Process"/>; its own summary names the Java package as <c>org.compiere.process</c> while the Java
/// file is <c>org/adempiere/process/rpl/IExportProcessorDefinition.java</c> — noted here, not edited.</para>
/// <para><b>Rebase.</b> <c>Adempiere.Process.Rpl.Exp.TopicExportProcessor</c> documents this interface as the only
/// missing piece and already carries the identical member
/// <c>Process(IDictionary&lt;string,object?&gt;, MEXPProcessor, XmlDocument, Trx)</c> with the same parameter order, so it
/// can now declare <c>: IExportProcessor</c> without any other change. <c>Adempiere.Process.ExportHelper</c> documents
/// the same gap and can restore the <c>isAssignableFrom(IExportProcessor.class)</c> branch and its final
/// <c>process(ctx, expProcessor, document, trx)</c> call (the <c>IExportProcessorAsWrapper</c> branch additionally needs
/// the unported <c>WrapperUtil</c>). Java's <c>org.adempiere.process.rpl.exp.HDDExportProcessor</c>, the other Java
/// implementation, is not ported.</para>
/// </remarks>
public interface IExportProcessor : IExportProcessorDefinition
{
    /// <summary>
    /// Processes the export of the given document.
    /// </summary>
    /// <param name="ctx">Context (Java implementations read the processor configuration, not the context).</param>
    /// <param name="expProcessor">Export processor configuration (<c>EXP_Processor</c>).</param>
    /// <param name="document">The document to export.</param>
    /// <param name="trx">Transaction.</param>
    void Process(IDictionary<string, object?> ctx, MEXPProcessor expProcessor, XmlDocument document, Trx trx);
}
