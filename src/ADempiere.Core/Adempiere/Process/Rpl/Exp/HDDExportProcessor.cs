using System.Globalization;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Process.Rpl.Exp;

/// <summary>
/// Export processor that writes the replication document to a file on disk ("HDD" export processor).
/// Port of <c>org.adempiere.process.rpl.exp.HDDExportProcessor</c> (119 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package
/// <c>org.adempiere.process.rpl.exp</c> → C# namespace <see cref="Adempiere.Process.Rpl.Exp"/> (the namespace of the
/// ported <c>TopicExportProcessor</c>), so it belongs in
/// <c>Adempiere\Process\Rpl\Exp\HDDExportProcessor.cs</c> after the lead relocates it. Java's
/// <c>IExportProcessor</c> is the ported <c>Adempiere.Process.Rpl.IExportProcessor</c> (parent namespace, visible from
/// here without a <c>using</c>); this class is the second Java implementation of that interface, after
/// <c>TopicExportProcessor</c>.</para>
/// <para><b>Line-for-line port; no member omitted.</b> Documented substitutions:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/
/// <see cref="object"/>?. Java does not read <c>ctx</c> in this method either; it is kept for the interface
/// contract.</item>
/// <item><c>org.adempiere.core.domains.models.X_EXP_ProcessorParameter</c> →
/// <see cref="X_EXP_ProcessorParameter"/>; <c>MEXPProcessor.getEXP_ProcessorParameters(trx.getTrxName())</c> →
/// <see cref="MEXPProcessor.GetEXP_ProcessorParameters(string?)"/> with <see cref="Trx.TrxName"/>.</item>
/// <item><b>JAXP/DOM gap</b>: Java uses <c>javax.xml.transform.TransformerFactory</c>/<c>Transformer</c>/
/// <c>DOMSource</c>/<c>StreamResult</c>/<c>OutputKeys</c> (JAXP), which have no .NET counterpart in this port and are
/// not ported (the ported <c>TopicExportProcessor</c> documents the same gap). Java builds an identity transformer with
/// <c>OutputKeys.INDENT="yes"</c> and the <c>indent-number=1</c> hint and serialises the <c>org.w3c.dom.Document</c>
/// twice (once to a <c>StringWriter</c> for stderr, once to the <c>File</c>). The port serialises the same
/// <see cref="XmlDocument"/> twice with <see cref="XmlDocument.Save(XmlWriter)"/> over an
/// <see cref="XmlWriter"/> configured with <see cref="XmlWriterSettings.Indent"/> - the platform's equivalent
/// pretty-print - once into a <see cref="StringWriter"/> and once into the file. The JVM-version hack
/// (<c>tranFactory.setAttribute("indent-number", 1)</c>) is omitted: there is no JVM and no transformer factory. The
/// XML declaration differs only in its <c>encoding</c>: the <see cref="StringWriter"/> run declares UTF-16, the
/// file run declares UTF-8 (Java's transformer declares UTF-8 in both cases, the <c>StringWriter</c> one being a
/// declaration the in-memory writer never honours). Element content and indentation are identical.</item>
/// <item><c>processorParameters[i].getValue().equals("...")</c> →
/// <see cref="string.Equals(string?,string?,StringComparison)"/> with <see cref="StringComparison.Ordinal"/>: Java throws
/// a <c>NullPointerException</c> for a null <c>Value</c>, the port treats it as "no match" (identical to the ported
/// <c>TopicExportProcessor</c>). <c>getValue()</c>/<c>getParameterValue()</c> are the generated
/// <see cref="X_EXP_ProcessorParameter.Value"/>/<see cref="X_EXP_ProcessorParameter.ParameterValue"/> properties.</item>
/// <item><c>fileName == null || fileName.length() == 0</c> → <c>global::Compiere.Util.Util.IsEmpty(fileName)</c> (the
/// house rule keeps the qualified form), which tests exactly the same null/empty condition; the Java exception text is
/// preserved verbatim.</item>
/// <item><c>java.io.StringWriter</c> → <see cref="StringWriter"/> (invariant culture);
/// <c>new File(folder + fileName)</c> + <c>StreamResult</c> → a <see cref="FileStream"/> in
/// <see cref="FileMode.Create"/> plus an <see cref="XmlWriter"/>; <c>writer.close()</c> → the <c>using</c> scopes.</item>
/// <item><c>TransformerException</c> → one <see cref="Exception"/> catch: .NET splits the same failure over
/// <see cref="XmlException"/> (serialisation) and <see cref="IOException"/> (the output file), so the single Java branch
/// that prints the stack trace and rethrows is kept as a single catch that prints and rethrows. Java's
/// <c>throw ex</c> resets the stack trace; C# <c>throw;</c> preserves it, which is the idiomatic equivalent.
/// <c>ex.printStackTrace()</c> → <see cref="Console.Error"/> (<c>System.err</c>).</item>
/// <item><c>System.err.println(writer.toString())</c> → <see cref="Console.Error"/>.</item>
/// <item><c>throws Exception</c> is not declared (C# has no checked exceptions); <c>log</c> is
/// <c>CLogger.getCLogger(getClass())</c> → <see cref="CLogger.GetCLogger(Type)"/> for this type.</item>
/// </list>
/// <para>The commented-out Java connection lines (<c>host</c>, <c>port</c>, <c>account</c>, <c>password</c>) are kept as
/// comments; the Java comments about the remote-folder special parameter and the UTF-8 <c>OutputStreamWriter</c>
/// alternative are kept as comments too.</para>
/// </remarks>
public class HDDExportProcessor : IExportProcessor
{
    /// <summary>Logger (Java <c>protected CLogger log</c>).</summary>
    protected CLogger log = CLogger.GetCLogger(typeof(HDDExportProcessor));

    /// <summary>
    /// Processes the export: read the processor parameters and write the document to the configured folder/file.
    /// </summary>
    /// <param name="ctx">Context (unused in Java as well).</param>
    /// <param name="expProcessor">Export processor configuration (<c>EXP_Processor</c>).</param>
    /// <param name="document">The document to export.</param>
    /// <param name="trx">Transaction.</param>
    public void Process(IDictionary<string, object?> ctx, MEXPProcessor expProcessor, XmlDocument document, Trx trx)
    {
        //String host 	= expProcessor.getHost();
        //int port 		= expProcessor.getPort();
        //String account 	= expProcessor.getAccount();
        //String password = expProcessor.getPasswordInfo();
        string? fileName = "";
        string? folder = "";

        //	Read all processor parameters and set them!
        X_EXP_ProcessorParameter[] processorParameters = expProcessor.GetEXP_ProcessorParameters(trx.TrxName);
        if (processorParameters is not null && processorParameters.Length > 0)
        {
            for (var i = 0; i < processorParameters.Length; i++)
            {
                //	One special parameter which will be used for remote folder name.
                //	Or could add flag to ProcessorParameters table which will distinguish between
                //	connection parameters and FTP Upload parameters.
                log.Info("ProcesParameter          Value = " + processorParameters[i].Value);
                log.Info("ProcesParameter ParameterValue = " + processorParameters[i].ParameterValue);
                if (string.Equals(processorParameters[i].Value, "fileName", StringComparison.Ordinal))
                {
                    fileName = processorParameters[i].ParameterValue;
                }
                else if (string.Equals(processorParameters[i].Value, "folder", StringComparison.Ordinal))
                {
                    folder = processorParameters[i].ParameterValue;
                }
            }
        }

        if (global::Compiere.Util.Util.IsEmpty(fileName))
        {
            throw new Exception("Missing EXP_ProcessorParameter with key 'fileName'!");
        }

        //	Save the document to the disk file
        //	Java: TransformerFactory.newInstance() + indent-number + newTransformer() with OutputKeys.INDENT="yes".
        //	JAXP is not ported; XmlWriter with indentation is the platform equivalent (see the type remarks).
        var settings = new XmlWriterSettings
        {
            Indent = true,
        };

        // =================================== Write to String
        string markup;
        using (var writer = new StringWriter(CultureInfo.InvariantCulture))
        {
            using (var xmlWriter = XmlWriter.Create(writer, settings))
            {
                document.Save(xmlWriter);
            }

            markup = writer.ToString();
        }

        Console.Error.WriteLine(markup);

        //writer = new OutputStreamWriter(new FileOutputStream(out), "utf-8");
        // =================================== Write to Disk
        try
        {
            using var stream = new FileStream(folder + fileName, FileMode.Create, FileAccess.Write);
            using var fileWriter = XmlWriter.Create(stream, settings);
            document.Save(fileWriter);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }
}
