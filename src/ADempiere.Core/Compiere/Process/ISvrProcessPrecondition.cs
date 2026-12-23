using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Marks a server process (<c>SvrProcess</c>) that is usable as a related process in the window toolbar and that wants to
/// control when it is applicable.
/// Port of <c>org.adempiere.ad.process.ISvrProcessPrecondition</c> (37 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (staging folders are excluded from compilation); the
/// interface belongs to namespace <c>Compiere.Process</c> — the placement the port already uses for the marker of the
/// sibling Java package (<c>Compiere.Process.IExportProcessorDefinition</c>, Java
/// <c>org.adempiere.process.rpl.IExportProcessorDefinition</c>) — so its eventual home is
/// <c>Compiere\Process\ISvrProcessPrecondition.cs</c>.</para>
/// <para><b>Rebase.</b> <c>Adempiere.Apps.Toolbar.AProcessActionModel</c> documents this interface as absent and therefore
/// does not port the class-loading half of its <c>IsPreconditionApplicable</c> (Java lines 176-208: read the process's
/// <c>Classname</c>, resolve it through the context class loader, test
/// <c>ISvrProcessPrecondition.class.isAssignableFrom</c>, instantiate it and call
/// <c>isPreconditionApplicable(gridTab)</c>). With this interface on disk that half can be ported: the ported
/// <see cref="GridTab"/> is exactly the parameter the class already receives, and the port's usual
/// <c>Class.forName</c> substitution is <see cref="Type.GetType(string)"/> plus the calling assembly, as
/// <c>MBankStatementMatcher.GetMatcher</c> already does. Until then <c>AProcessActionModel</c> returns
/// <see langword="true"/> for every process, which is the value Java returns for every process that is not a
/// precondition implementation.</para>
/// <para><b>Type substitutions</b>: <c>org.compiere.model.GridTab</c> → <see cref="GridTab"/> (ported in
/// <c>Compiere.Model</c>); Java <c>boolean</c> → <see cref="bool"/>; Java's lowerCamelCase
/// <c>isPreconditionApplicable</c> → <see cref="IsPreconditionApplicable"/> (the port's PascalCase member rule).</para>
/// <para><b>No Java member is omitted.</b> The interface declares one method and no fields; <c>serialVersionUID</c> does
/// not exist in the Java source.</para>
/// </remarks>
public interface ISvrProcessPrecondition
{
    /// <summary>
    /// Determines whether the process is applicable (should be displayed) for the given tab.
    /// </summary>
    /// <param name="gridTab">The current tab.</param>
    /// <returns><see langword="true"/> if the process should be displayed.</returns>
    bool IsPreconditionApplicable(GridTab gridTab);
}
