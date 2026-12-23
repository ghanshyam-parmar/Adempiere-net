using System.Text;
using System.Text.RegularExpressions;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Util;

/// <summary>
/// Generates Process classes extending <c>SvrProcess</c>.
/// Port of <c>org.adempiere.util.ProcessAbstractClassGenerator</c> (651 Java lines).
/// </summary>
/// <remarks>
/// The class only emits Java source text; the emitted text is the same text the Java generator writes (the generated
/// <c>&lt;Classname&gt;Abstract.java</c> file is written to the requested directory).
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.Collection</c>/<c>TreeSet</c> →
/// <see cref="SortedSet{T}"/> ordered with <see cref="StringComparer.Ordinal"/> (Java's <c>TreeSet</c> iterates in
/// <c>String.compareTo</c> order, so the generated import order is unchanged); <c>ArrayList</c> →
/// <see cref="List{T}"/>.</item>
/// <item><c>java.io.File</c>/<c>FileOutputStream</c>/<c>OutputStreamWriter</c> → <see cref="FileInfo"/> and
/// <see cref="StreamWriter"/> over a <see cref="FileStream"/>, UTF-8 without BOM; <c>RuntimeException</c> →
/// <see cref="SystemException"/>; <c>File.separator</c> → <see cref="Path.DirectorySeparatorChar"/>.
/// <c>AdempiereException</c> is the ported <see cref="AdempiereException"/>.</item>
/// <item><c>addImportClass(Class&lt;?&gt;)</c> → <see cref="AddImportClass(string?)"/> called with the Java canonical
/// names. A CLR <see cref="Type"/> has no Java canonical name in this port (the <c>SvrProcess</c> port lives in
/// <c>Compiere.Process</c>, not <c>org.compiere.process</c>), so the three names the Java generator can emit
/// (<c>org.compiere.process.SvrProcess</c>, <c>java.math.BigDecimal</c>, <c>java.sql.Timestamp</c>) are passed as
/// literals. Java's duplicate scan is unnecessary because <see cref="SortedSet{T}.Add"/> ignores duplicates.</item>
/// <item><c>String.replaceFirst("I", "i")</c> → <see cref="ReplaceFirst"/> using ordinal <see cref="string.IndexOf(string,
/// StringComparison)"/> (the pattern is a single literal character, not a real expression);
/// <c>String.replaceAll("\\s", …)</c>/<c>replaceAll("[+^:&amp;…]", …)</c> → <see cref="Regex.Replace(string,string,string)"/>;
/// the remaining literal patterns (<c>_ID</c>, <c>_</c>, blank, <c>/</c>) → <see cref="string.Replace(string,string)"/>.</item>
/// <item><c>String.toUpperCase()</c>/<c>toString().toLowerCase()</c> → <see cref="string.ToUpperInvariant"/>/
/// <see cref="string.ToLowerInvariant"/> (Java uses the default locale; the invariant forms keep the generated text
/// stable).</item>
/// <item><c>org.compiere.Adempiere.MAIN_VERSION</c> is not part of the C# <c>Compiere.Adempiere</c> port; the Java value is
/// kept in <see cref="MainVersion"/> so the generated header text is unchanged.</item>
/// <item><c>MProcessPara.isInfoOnly()</c>/<c>isRange()</c> return <see cref="bool"/> in Java but the ported generated
/// properties are <c>"Y"</c>/<c>"N"</c> strings, so the flags are read with <c>Get_ValueAsBoolean</c> over the generated
/// column constants.</item>
/// <item>The Java writer's three branches (<c>';'</c>/<c>'}'</c>, <c>'{'</c>, other) all write the character unchanged,
/// so the look-ahead structure collapses into a single loop (kept as a remark instead of dead branches); the emitted
/// file is identical to the Java output.</item>
/// </list>
/// </remarks>
public class ProcessAbstractClassGenerator
{
    /// <summary>Product version written into the generated header (Java <c>Adempiere.MAIN_VERSION</c>).</summary>
    private const string MainVersion = "Release 3.9.4";

    /// <summary>Process ID.</summary>
    private int processId = 0;

    /// <summary>Process Value.</summary>
    private string? processValue = null;

    /// <summary>Process Name.</summary>
    private string? processName = null;

    /// <summary>Class Name.</summary>
    private string? className = null;

    /// <summary>Directory Name.</summary>
    private string? directoryName = null;

    /// <summary>List of prefix.</summary>
    private readonly List<string> parameterWithPrefix = [];

    /// <summary>Import classes (Java <c>TreeSet&lt;String&gt;</c>).</summary>
    private readonly SortedSet<string> importClasses = new(StringComparer.Ordinal);

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ProcessAbstractClassGenerator));

    /// <summary>Parameters Name (Java <c>parametersName</c>).</summary>
    private readonly StringBuilder parametersName = new();

    /// <summary>Parameters Value (Java <c>parametersValue</c>).</summary>
    private readonly StringBuilder parametersValue = new();

    /// <summary>Parameters Fill (Java <c>parametersFill</c>).</summary>
    private readonly StringBuilder parametersFill = new();

    /// <summary>Parameters Getters (Java <c>parametersGetter</c>).</summary>
    private readonly StringBuilder parametersGetter = new();

    /// <summary>Parameters (Java <c>parameters</c>), loaded on first use.</summary>
    private MProcessPara[]? parameters;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <param name="directory">Directory the generated file is written to.</param>
    public ProcessAbstractClassGenerator(MProcess process, string directory)
    {
        //	Get Values
        processId = process.AD_Process_ID;
        className = process.Classname;
        processValue = process.Value;
        processName = process.Name;
        directoryName = directory;
    }

    /// <summary>
    /// Create file.
    /// </summary>
    /// <returns>Path of the generated file.</returns>
    public string CreateFile()
    {
        //	Java dereferences the class name without a null check.
        var classValue = className!;
        var index = classValue.LastIndexOf('.');
        if (index == -1)
        {
            throw new AdempiereException("@Classname@ @NotFound@");
        }

        //
        var packageName = classValue[..index];
        var fileName = classValue[(index + 1)..] + "Abstract";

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
    /// Create Parameters for header.
    /// </summary>
    private void CreateParameters()
    {
        //	Create Name and Values
        foreach (var parameter in GetParameters())
        {
            //	The information only don't are parameters
            if (parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsInfoOnly))
            {
                continue;
            }

            CreateParameterName(parameter);
            CreateParameterValue(parameter, false);
            CreateParameterFill(parameter, false);

            //	For Range
            if (parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsRange))
            {
                CreateParameterValue(parameter, true);
                CreateParameterFill(parameter, true);
            }
        }
    }

    /// <summary>
    /// Create Parameters for header.
    /// </summary>
    private void CreateParameterGetter()
    {
        //	Create Name and Values
        foreach (var parameter in GetParameters())
        {
            //	The information only don't are parameters
            if (parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsInfoOnly))
            {
                continue;
            }

            CreateGetterParameter(parameter, false);
            CreateSetterParameter(parameter, false);
            //	For Range
            if (parameter.Get_ValueAsBoolean(MProcessPara.COLUMNNAME_IsRange))
            {
                CreateGetterParameter(parameter, true);
                CreateSetterParameter(parameter, true);
            }
        }

        //	Add Process get
        CreateGetterParameter();
    }

    /// <summary>
    /// Get Parameters.
    /// </summary>
    /// <returns>The parameters of the process.</returns>
    private MProcessPara[] GetParameters()
    {
        //	Java: if (parameters == null || parameters.length == 0) { … } return parameters;
        var result = parameters;
        if (result is null || result.Length == 0)
        {
            var process = new MProcess(Env.GetCtx(), processId, null);
            result = process.GetParameters();
            parameters = result;
            ValidatePrefix(result);
        }

        //
        return result;
    }

    /// <summary>
    /// Validate if is necessary prefix.
    /// </summary>
    /// <param name="processParameters">Parameters of the process.</param>
    private void ValidatePrefix(MProcessPara[] processParameters)
    {
        List<string> parameterList = ["processId", "processValue", "processName"];
        //	Validate
        foreach (var parameter in processParameters)
        {
            var parameterName = GetVariableName(parameter);
            if (parameterList.Contains(parameterName))
            {
                parameterWithPrefix.Add(parameter.ColumnName!);
            }
            else
            {	//	Add to array
                parameterList.Add(parameterName);
            }
        }
    }

    /// <summary>
    /// Create Header class.
    /// </summary>
    /// <param name="packageName">Package name of the generated class.</param>
    /// <param name="className">Class name of the generated class.</param>
    /// <returns>The generated source text.</returns>
    private StringBuilder CreateHeader(string packageName, string className)
    {
        var header = new StringBuilder();
        CreateParameters();
        //	Add SvrProcess
        if (packageName != "org.compiere.process")
        {
            AddImportClass("org.compiere.process.SvrProcess");
        }

        //	Add license
        header.Append(ModelInterfaceGenerator.COPY);
        //	New line
        header.Append(ModelInterfaceGenerator.NL);
        //	Package
        header.Append("package ").Append(packageName).Append(";\n");
        //	New line
        header.Append(ModelInterfaceGenerator.NL);
        //	Import Class
        header.Append(GetImportClass());
        //	Add comments
        header.Append("\n\n/** Generated Process for (").Append(processName).Append(")\n")
            .Append(" *  @author ADempiere (generated) \n")
            .Append(" *  @version ").Append(MainVersion).Append("\n")
            .Append(" */\n");
        //	Add Class Name
        header
            .Append("public abstract class ").Append(className).Append(" extends ").Append("SvrProcess").Append(" {");

        header.Append("\n\t/** Process Value \t*/");
        header.Append("\n\tprivate static final String VALUE_FOR_PROCESS = ").Append("\"")
            .Append(processValue!.Trim()).Append("\";");
        header.Append("\n\t/** Process Name \t*/");
        header.Append("\n\tprivate static final String NAME_FOR_PROCESS = ").Append("\"")
            .Append(processName!.Trim()).Append("\";");
        header.Append("\n\t/** Process Id \t*/");
        header.Append("\n\tprivate static final int ID_FOR_PROCESS = ").Append(processId).Append(";");

        //	Add Parameters Name
        header.Append(parametersName);
        //	Add Parameters Value
        header.Append(parametersValue);

        //	Add Prepare method
        header.Append("\n\n\t@Override")
            .Append("\n\tprotected void prepare() {");
        //	Add fill
        header.Append(parametersFill);
        //	End Prepare
        header.Append("\n\t}");
        //	Add do it
        CreateParameterGetter();
        header.Append(parametersGetter);

        //	End class
        header.Append("\n}");
        //	Return
        return header;
    }

    /// <summary>
    /// Create Parameter Name.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    private void CreateParameterName(MProcessPara parameter)
    {
        //	Add new Line
        parametersName.Append(ModelInterfaceGenerator.NL);
        var staticName = ReplaceSpecialCharacter(parameter.ColumnName!);
        //	Add Comment
        parametersName
            .Append("\t/**\tParameter Name for ").Append(parameter.Name).Append("\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tpublic static final String ").Append(staticName.ToUpperInvariant())
            .Append(" = ").Append("\"").Append(staticName)
            .Append("\";");
    }

    /// <summary>
    /// Create Comment and parameter Value.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <param name="isTo">Whether the "to" side of a range parameter is generated.</param>
    private void CreateParameterValue(MProcessPara parameter, bool isTo)
    {
        //	Add new Line
        parametersValue.Append(ModelInterfaceGenerator.NL);
        var variableName = GetVariableName(parameter);
        //	Add Comment
        parametersValue
            .Append("\t/**\tParameter Value for ").Append(parameter.Name).Append(isTo ? "(To)" : "").Append("\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tprivate ").Append(GetType(parameter)).Append(" ")
            .Append(variableName.Trim())
            .Append(isTo ? "To" : "")
            .Append(";");
    }

    /// <summary>
    /// Create standard get values of process.
    /// </summary>
    private void CreateGetterParameter()
    {
        //	Add new Line
        parametersGetter.Append(ModelInterfaceGenerator.NL);
        //	Add Method for ID
        parametersGetter
            .Append("\n\t/**\t Getter Parameter Value for Process ID\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tpublic static final int getProcessId() {")
            .Append("\n\t\treturn ID_FOR_PROCESS;\n")
            .Append("\t}\n");
        //	Add Method for Value
        parametersGetter
            .Append("\n\t/**\t Getter Parameter Value for Process Value\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tpublic static final String getProcessValue() {")
            .Append("\n\t\treturn VALUE_FOR_PROCESS;\n")
            .Append("\t}\n");
        //	Add Method for Name
        parametersGetter
            .Append("\n\t/**\t Getter Parameter Value for Process Name\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tpublic static final String getProcessName() {")
            .Append("\n\t\treturn NAME_FOR_PROCESS;\n")
            .Append("\t}");
    }

    /// <summary>
    /// Create getter parameter.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <param name="isTo">Whether the "to" side of a range parameter is generated.</param>
    private void CreateGetterParameter(MProcessPara parameter, bool isTo)
    {
        //	Add new Line
        parametersGetter.Append(ModelInterfaceGenerator.NL);
        var variableName = GetVariableName(parameter);
        //	Add Comment
        parametersGetter
            .Append("\n\t/**\t Getter Parameter Value for ").Append(parameter.Name).Append(isTo ? "(To)" : "")
            .Append("\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tprotected ").Append(GetType(parameter)).Append(" ").Append(GetMethodNameForGet(parameter))
            .Append(isTo ? "To" : "")
            .Append("() {")
            .Append("\n\t\treturn ").Append(variableName.Trim())
            .Append(isTo ? "To" : "")
            .Append(";\n")
            .Append("\t}");
    }

    /// <summary>
    /// Create Setter Parameter.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <param name="isTo">Whether the "to" side of a range parameter is generated.</param>
    private void CreateSetterParameter(MProcessPara parameter, bool isTo)
    {
        //	Add new Line
        parametersGetter.Append(ModelInterfaceGenerator.NL);
        var variableName = GetVariableName(parameter) + (isTo ? "To" : "");
        //	Add Comment
        parametersGetter
            .Append("\n\t/**\t Setter Parameter Value for ").Append(parameter.Name).Append(isTo ? "(To)" : "")
            .Append("\t*/")
            .Append(ModelInterfaceGenerator.NL)
            .Append("\tprotected void ").Append(GetMethodNameForSet(parameter))
            .Append(isTo ? "To" : "")
            .Append("(").Append(GetType(parameter)).Append(" ").Append(variableName)
            .Append(") {")
            .Append("\n\t\tthis.").Append(variableName.Trim())
            .Append(" = ").Append(variableName)
            .Append(";\n")
            .Append("\t}");
    }

    /// <summary>
    /// Create Fill Source.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <param name="isTo">Whether the "to" side of a range parameter is generated.</param>
    private void CreateParameterFill(MProcessPara parameter, bool isTo)
    {
        //	Add new Line
        parametersFill.Append(ModelInterfaceGenerator.NL);
        var variableName = GetVariableName(parameter);
        var staticName = parameter.ColumnName!.Replace(" ", "").ToUpperInvariant();
        //	Add Comment
        parametersFill
            .Append("\t\t").Append(variableName)
            .Append(isTo ? "To" : "")
            .Append(" = ").Append(GetProcessMethod(parameter, isTo))
            .Append("(").Append(staticName).Append(")")
            .Append(";");
    }

    /// <summary>
    /// Get Variable Name for helper method.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <returns>Variable name.</returns>
    private string GetVariableName(MProcessPara parameter)
    {
        var parameterName = GetParameterName(parameter);
        var variableName = new StringBuilder();
        if (DisplayType.YesNo == parameter.AD_Reference_ID)
        {
            if (parameterName.StartsWith("Is", StringComparison.Ordinal))
            {
                variableName.Append(ReplaceFirst(parameterName, "I", "i"));
            }
            else
            {
                variableName.Append("is").Append(parameterName);
            }
        }
        else
        {
            variableName
                .Append(parameterName[..1].ToLowerInvariant())
                .Append(parameterName[1..]);
        }

        //
        if (DisplayType.Location == parameter.AD_Reference_ID
            || DisplayType.Locator == parameter.AD_Reference_ID
            || (DisplayType.IsLookup(parameter.AD_Reference_ID)
                && DisplayType.List != parameter.AD_Reference_ID
                && !IsReturnString(parameter)))
        {
            variableName.Append("Id");
        }

        //
        return variableName.ToString();
    }

    /// <summary>
    /// Replace Special Character by "_".
    /// </summary>
    /// <param name="value">Value.</param>
    /// <returns>The value without the special characters.</returns>
    private static string ReplaceSpecialCharacter(string value)
        => Regex.Replace(value, "[+^:&áàäéèëíìïóòöúùñÁÀÄÉÈËÍÌÏÓÒÖÚÙÜÑçÇ$#()* ]", "");

    /// <summary>
    /// Get Method Name for helper method.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <returns>Method name.</returns>
    private string GetMethodNameForGet(MProcessPara parameter)
    {
        var parameterName = GetParameterName(parameter);
        var variableName = new StringBuilder();
        if (DisplayType.YesNo == parameter.AD_Reference_ID)
        {
            if (parameterName.StartsWith("Is", StringComparison.Ordinal))
            {
                variableName.Append(ReplaceFirst(parameterName, "I", "i"));
            }
            else
            {
                variableName.Append("is").Append(parameterName);
            }
        }
        else
        {
            variableName.Append("get").Append(parameterName);
        }

        if (DisplayType.Location == parameter.AD_Reference_ID
            || DisplayType.Locator == parameter.AD_Reference_ID
            || (DisplayType.IsLookup(parameter.AD_Reference_ID)
                && DisplayType.List != parameter.AD_Reference_ID
                && !IsReturnString(parameter)))
        {
            variableName.Append("Id");
        }

        return variableName.ToString();
    }

    /// <summary>
    /// Get Method Name for helper method used for set.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <returns>Method name.</returns>
    private string GetMethodNameForSet(MProcessPara parameter)
    {
        var parameterName = GetParameterName(parameter);
        var variableName = new StringBuilder();
        //	Add Parameter Name
        variableName.Append("set");
        //
        variableName.Append(parameterName);
        //
        if (DisplayType.Location == parameter.AD_Reference_ID
            || DisplayType.Locator == parameter.AD_Reference_ID
            || (DisplayType.IsLookup(parameter.AD_Reference_ID)
                && DisplayType.List != parameter.AD_Reference_ID
                && !IsReturnString(parameter)))
        {
            variableName.Append("Id");
        }

        return variableName.ToString();
    }

    /// <summary>
    /// Get Type for declaration.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <returns>The Java type name written to the generated source.</returns>
    private string GetType(MProcessPara parameter)
    {
        var clazz = DisplayType.GetClass(parameter.AD_Reference_ID, true);
        //	Verify Type
        if ((clazz == typeof(string) && DisplayType.IsText(parameter.AD_Reference_ID))
            || (DisplayType.IsLookup(parameter.AD_Reference_ID) && IsReturnString(parameter)))
        {
            return "String";
        }

        if (clazz == typeof(int))
        {
            return "int";
        }

        if (clazz == typeof(decimal))
        {
            AddImportClass("java.math.BigDecimal");
            return "BigDecimal";
        }

        if (clazz == typeof(DateTime))
        {
            AddImportClass("java.sql.Timestamp");
            return "Timestamp";
        }

        if (clazz == typeof(bool) || DisplayType.YesNo == parameter.AD_Reference_ID)
        {
            return "boolean";
        }

        if (DisplayType.List == parameter.AD_Reference_ID)
        {
            return "String";
        }

        //
        return "Object";
    }

    /// <summary>
    /// Get the parameter method written into the generated prepare body.
    /// </summary>
    /// <param name="parameter">Parameter.</param>
    /// <param name="isTo">Whether the "to" side of a range parameter is generated.</param>
    /// <returns>The Java method name.</returns>
    private string GetProcessMethod(MProcessPara parameter, bool isTo)
    {
        var type = GetType(parameter);
        //
        var typeForMethod = type[..1];
        //	Change first
        typeForMethod = typeForMethod.ToUpperInvariant();
        //
        typeForMethod = typeForMethod + type[1..];
        //	Return
        if (typeForMethod == "Object")
        {
            return "getParameter";
        }

        //	Default return
        return "getParameter" + (isTo ? "To" : "") + "As" + typeForMethod;
    }

    /// <summary>
    /// Add class name to class import list.
    /// </summary>
    /// <param name="className">Class name.</param>
    private void AddImportClass(string? className)
    {
        if (className is null
            || (className.StartsWith("java.lang.", StringComparison.Ordinal)
                && !className.StartsWith("java.lang.reflect.", StringComparison.Ordinal)))
        {
            return;
        }

        //	TreeSet.add ignores duplicates, so the Java duplicate scan is not needed.
        importClasses.Add(className);
    }

    /// <summary>
    /// Get import class for header.
    /// </summary>
    /// <returns>The import statements of the generated source.</returns>
    private StringBuilder GetImportClass()
    {
        var importClass = new StringBuilder();
        foreach (var imp in importClasses)
        {
            //	For new line
            if (importClass.Length > 0)
            {
                importClass.Append(ModelInterfaceGenerator.NL);
            }

            //
            importClass.Append("import ").Append(imp).Append(";");
        }

        //	Default return
        return importClass;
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
            log.Info(outFile.FullName + " - " + size + " kB");
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, fileName, ex);
            throw new SystemException(fileName, ex);
        }
    }

    /// <summary>
    /// Get Parameter Name.
    /// </summary>
    /// <param name="processParameter">Process parameter.</param>
    /// <returns>Parameter name.</returns>
    private string GetParameterName(MProcessPara processParameter)
    {
        var parameterName = processParameter.ColumnName!;
        if (parameterName.IndexOf('_') != -1
            && parameterName.IndexOf('_') < parameterName.Length
            && !parameterWithPrefix.Contains(parameterName))
        {
            parameterName = parameterName[parameterName.IndexOf('_')..];
        }

        //	Validate
        if (parameterName == "_ID")
        {
            parameterName = processParameter.ColumnName!;
        }

        //	Replace unnecessary characters
        parameterName = Regex.Replace(parameterName, "\\s", "")
            .Replace("_ID", "")
            .Replace("_", "")
            .Replace(" ", "")
            .Replace("/", "");
        return ReplaceSpecialCharacter(parameterName);
    }

    /// <summary>
    /// Verify if key column is string.
    /// Can be useful for EntytyType.
    /// </summary>
    /// <param name="processParameter">Process parameter.</param>
    /// <returns><see langword="true"/> when the referenced key column is a text column.</returns>
    public bool IsReturnString(MProcessPara processParameter)
    {
        if (DisplayType.Table == processParameter.AD_Reference_ID)
        {
            var referenceTable = MRefTable.GetById(Env.GetCtx(), processParameter.AD_Reference_Value_ID);
            if (referenceTable is not null)
            {
                var keyColumn = MColumn.Get(Env.GetCtx(), referenceTable.AD_Key);
                if (DisplayType.IsText(keyColumn.GetAD_Reference_ID()))
                {
                    return true;
                }
            }
        }

        //
        return false;
    }

    /// <summary>
    /// Java's <c>String.replaceFirst</c> for the one literal pattern this generator uses.
    /// </summary>
    /// <param name="value">Input value.</param>
    /// <param name="pattern">Literal text to replace.</param>
    /// <param name="replacement">Replacement text.</param>
    /// <returns>The value with the first occurrence replaced.</returns>
    private static string ReplaceFirst(string value, string pattern, string replacement)
    {
        var index = value.IndexOf(pattern, StringComparison.Ordinal);
        if (index < 0)
        {
            return value;
        }

        return value[..index] + replacement + value[(index + pattern.Length)..];
    }
}
