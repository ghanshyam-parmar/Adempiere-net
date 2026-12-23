using System.Globalization;
using System.Text;
using Adempiere.Exceptions;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Generate Process Classes extending SvrProcess.
/// Port of <c>org.adempiere.util.ProcessClassGenerator</c> (160 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The class only emits Java source text; the emitted text is the same text the Java generator writes (the generated
/// <c>&lt;Classname&gt;.java</c> file is written to the requested directory).
/// </para>
/// <para>
/// Substitutions: <c>StringBuffer</c> -&gt; <see cref="StringBuilder"/>; <c>java.io.File</c>/<c>FileOutputStream</c>/
/// <c>OutputStreamWriter</c> -&gt; <see cref="FileInfo"/> and <see cref="StreamWriter"/> over a <see cref="FileStream"/>,
/// UTF-8 without BOM; <c>File.separator</c> -&gt; <see cref="Path.DirectorySeparatorChar"/>; <c>RuntimeException</c>
/// -&gt; <see cref="SystemException"/> (the sibling <see cref="ProcessAbstractClassGenerator"/> mapping);
/// <c>AdempiereException</c> is the ported <see cref="AdempiereException"/>; <c>MProcess.getName()</c>/<c>getClassname()</c>
/// are the generated <c>Name</c>/<c>Classname</c> properties (both <c>string?</c>, as Java's strings are).
/// </para>
/// <para>
/// <c>org.compiere.Adempiere.MAIN_VERSION</c> is not part of the C# <c>Compiere.Adempiere</c> port; the Java value is kept
/// in <see cref="MainVersion"/> so the generated header text is unchanged. The Java writer's three branches
/// (<c>';'</c>/<c>'}'</c>, <c>'{'</c>, other) all write the character unchanged, so the loop writes the character
/// directly (same output; the sibling generator documents the same collapse).
/// </para>
/// </remarks>
public class ProcessClassGenerator
{
    /// <summary>Product version written into the generated header (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MainVersion = "Release 3.9.4";

    /// <summary>Process Name.</summary>
    private string? processName = null;

    /// <summary>Class Name.</summary>
    private string? className = null;

    /// <summary>Parent Class Name.</summary>
    private string? parentClassName = null;

    /// <summary>Directory Name.</summary>
    private string? directoryName = null;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ProcessClassGenerator));

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <param name="directory">Target directory.</param>
    public ProcessClassGenerator(MProcess process, string directory)
    {
        //	Get Values
        className = process.Classname;
        processName = process.Name;
        directoryName = directory;
    }

    /// <summary>
    /// Create file.
    /// </summary>
    /// <returns>The written file name.</returns>
    public string CreateFile()
    {
        var classValue = className!;
        var index = classValue.LastIndexOf('.');
        if (index == -1)
        {
            throw new AdempiereException("@Classname@ @NotFound@");
        }

        //
        var packageName = classValue[..index];
        var fileName = classValue[(index + 1)..];
        parentClassName = fileName + "Abstract";

        var header = CreateHeader(packageName, fileName);
        // Save
        if (!directoryName!.EndsWith(Path.DirectorySeparatorChar))
        {
            directoryName += Path.DirectorySeparatorChar;
        }

        //	Write to file
        WriteToFile(header, directoryName + fileName + ".java");
        //	Return
        return directoryName + fileName + ".java";
    }

    /// <summary>
    /// Create Header class.
    /// </summary>
    /// <param name="packageName">Package name.</param>
    /// <param name="className">Class name.</param>
    /// <returns>The generated header.</returns>
    private StringBuilder CreateHeader(string packageName, string className)
    {
        var header = new StringBuilder();
        //	Add license
        header.Append(ModelInterfaceGenerator.COPY);
        //	New line
        header.Append(ModelInterfaceGenerator.NL);
        //	Package
        header.Append("package ").Append(packageName).Append(";\n");
        //	New line
        header.Append(ModelInterfaceGenerator.NL);
        //	Add comments
        header.Append("/** Generated Process for (").Append(processName).Append(")\n")
            .Append(" *  @author ADempiere (generated) \n")
            .Append(" *  @version ").Append(MainVersion).Append("\n")
            .Append(" */\n");
        //	Add Class Name
        header
            .Append("public class ").Append(className).Append(" extends ").Append(parentClassName)
            .Append("\n{");

        //	Add Prepare method
        header
            .Append("\n\t@Override")
            .Append("\n\tprotected void prepare()")
            .Append("\n\t{")
            .Append("\n\t\tsuper.prepare();")
            .Append("\n\t}");
        //	Add do it
        header
            .Append("\n\n\t@Override")
            .Append("\n\tprotected String doIt() throws Exception")
            .Append("\n\t{")
            .Append("\n\t\treturn \"\";")
            .Append("\n\t}");
        //	End class
        header.Append("\n}");
        //	Return
        return header;
    }

    /// <summary>
    /// Write to file.
    /// </summary>
    /// <param name="sb">String buffer.</param>
    /// <param name="fileName">File name.</param>
    private void WriteToFile(StringBuilder sb, string fileName)
    {
        try
        {
            var outFile = new FileInfo(fileName);
            //	not created if it exists
            if (outFile.Exists)
            {
                return;
            }

            using (var fw = new StreamWriter(
                       new FileStream(outFile.FullName, FileMode.Create, FileAccess.Write),
                       new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
            {
                //	Java's ';'/'}', '{' and default branches all write the character unchanged.
                for (var i = 0; i < sb.Length; i++)
                {
                    fw.Write(sb[i]);
                }

                fw.Flush();
            }

            outFile.Refresh();
            var size = outFile.Length / 1024f;
            log.Info(outFile.FullName + " - " + size.ToString(CultureInfo.InvariantCulture) + " kB");
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, fileName, ex);
            throw new SystemException(fileName, ex);
        }
    }
}
