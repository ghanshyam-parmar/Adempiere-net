using System.IO;

namespace Compiere.Util;

/// <summary>
/// File-picker filter contract.
/// Substitute for <c>javax.swing.filechooser.FileFilter</c> (the abstract Java base of
/// <see cref="ExtensionFileFilter"/>).
/// </summary>
/// <remarks>
/// <para><b>Documented substitution</b>: the port has no Swing layer, so the two-member Java contract
/// (<c>accept(File)</c> and <c>getDescription()</c>) is declared here as an abstract class over
/// <see cref="FileInfo"/>. The members keep their Java semantics: <see cref="Accept"/> decides whether a file is shown
/// by a picker, and <see cref="GetDescription"/> is the label shown for the filter.</para>
/// <para>Java's <c>FileFilter</c> also implements <c>Serializable</c>; .NET file filters are plain objects and there is
/// no serialization requirement in the port.</para>
/// </remarks>
public abstract class FileFilter
{
    /// <summary>Whether the given file is accepted by this filter (Java <c>accept</c>).</summary>
    /// <param name="file">file to test.</param>
    /// <returns>true when accepted.</returns>
    public abstract bool Accept(FileInfo file);

    /// <summary>The filter description shown to the user (Java <c>getDescription</c>).</summary>
    /// <returns>description.</returns>
    public abstract string? GetDescription();
}
