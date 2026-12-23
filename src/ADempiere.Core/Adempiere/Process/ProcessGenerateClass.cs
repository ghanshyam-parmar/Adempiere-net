using Adempiere.Exceptions;
using Adempiere.Util;
using Compiere.Model.Process;
using Compiere.Process;

namespace Adempiere.Process;

/// <summary>
/// Generate Process Classes extending SvrProcess.
/// Port of <c>org.adempiere.process.ProcessGenerateClass</c> (58 Java lines); the Java package
/// <c>org.adempiere.process</c> maps to the C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Line-for-line port</b>: the same parameter-name constant, the same three fields in the same order, the
/// same <c>prepare()</c> validation chain (<c>File_Directory</c>, then <c>AD_Process_ID</c>, then <c>Classname</c>,
/// in that order) and the same <c>doIt()</c> body (parent generator first, standard process generator second, the
/// parent's message returned).</para>
/// <para><b>Substitutions</b> (house rules): <c>private static final String</c> → <c>private const string</c>;
/// <c>org.adempiere.exceptions.AdempiereException</c> → <see cref="Adempiere.Exceptions.AdempiereException"/>;
/// <c>SvrProcess.getParameterAsString/getRecord_ID/getCtx</c> → the matching <see cref="SvrProcess"/> members;
/// <c>MProcess.get(ctx, id)</c> → <see cref="MProcess.Get(IDictionary{TKey,TValue}, int)"/>;
/// <c>process.getClassname()</c> → the generated <c>Classname</c> property inherited by
/// <see cref="MProcess"/> (Java's <c>getClassname</c> is the generated <c>X_AD_Process</c> accessor);
/// <c>ProcessAbstractClassGenerator</c>/<c>ProcessClassGenerator</c> are ported unchanged and take the same
/// <c>(process, directory)</c> pair and expose <c>CreateFile()</c>; <c>doIt()</c> → <see cref="SvrProcess.DoIt"/>
/// (no checked <c>throws</c> in C#).</para>
/// <para><b>Deviation of the ported model</b>: the C# <see cref="MProcess.Get(IDictionary{TKey,TValue}, int)"/>
/// never returns <see langword="null"/> (it returns a new, unsaved instance when the ID does not exist), so Java's
/// <c>process == null</c> branch is written as <c>process.GetID() == 0</c>, which is the same "not found" test.</para>
/// </remarks>
public class ProcessGenerateClass : SvrProcess
{
    /// <summary>Parameter Name File Directory.</summary>
    private const string PARAMETERNAME_FILE_DIRECTORY = "File_Directory";

    /// <summary>Parameter Value File Directory.</summary>
    private string? fileDirectory;

    /// <summary>Parameter Value Process.</summary>
    private int processId;

    /// <summary>Model process.</summary>
    private MProcess process = null!;

    /// <inheritdoc />
    protected override void Prepare()
    {
        fileDirectory = GetParameterAsString(PARAMETERNAME_FILE_DIRECTORY);
        processId = GetRecord_ID();
        process = MProcess.Get(GetCtx(), processId);
        //	Validate parameters
        if (fileDirectory is null
            || fileDirectory.Length == 0)
        {
            throw new AdempiereException("@File_Directory@ @NotFound@");
        }
        else if (processId == 0
                 || process.GetID() == 0)
        {
            throw new AdempiereException("@AD_Process_ID@ @NotFound@");
        }
        else if (process.Classname is null
                 || process.Classname.Length == 0)
        {
            throw new AdempiereException("@Classname@ @IsMandatory@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Call generator for parent
        var directory = fileDirectory!;
        ProcessAbstractClassGenerator parentGenerator = new ProcessAbstractClassGenerator(process, directory);
        string msg = parentGenerator.CreateFile();
        //	Call generator for standard process
        ProcessClassGenerator generator = new ProcessClassGenerator(process, directory);
        generator.CreateFile();
        //	Return
        return msg;
    }
}
