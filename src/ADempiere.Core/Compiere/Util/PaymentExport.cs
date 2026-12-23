using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Util;

/// <summary>
/// Custom Payment Export Interface.
/// Port of <c>org.compiere.util.PaymentExport</c> (43 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java declares <c>@Deprecated public interface PaymentExport</c> with one <c>@Deprecated</c> method; the annotations
/// become <see cref="ObsoleteAttribute"/> (the same substitution <see cref="PaymentExportList"/> documents).
/// </para>
/// <para>Language mappings:</para>
/// <list type="bullet">
/// <item><c>MPaySelectionCheck[]</c> → <see cref="X_C_PaySelectionCheck"/>[]: this is the substitution
/// <see cref="PaymentExportList"/> already documents — the port's payment-selection-check model is the generated row,
/// and the existing obsolete array overload there is declared over exactly this type, so the contract can be attached
/// to that hierarchy during integration.</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>.</item>
/// <item><c>exportToFile</c> → <see cref="ExportToFile"/>; Java's non-null array is expressed as
/// <c>X_C_PaySelectionCheck[]?</c> to match <see cref="PaymentExportList.ExportToFile(X_C_PaySelectionCheck?[]?, FileInfo?, StringBuilder?)"/>.</item>
/// </list>
/// <para>
/// Note: <see cref="PaymentExportList"/> and <see cref="GenericPaymentExport"/> are already compiled and are not edited
/// here, and <see cref="PaymentExportList"/> documents that the Java interface lived in this file and was not part of
/// the port. The interface is declared now so the hierarchy can be completed during integration.
/// </para>
/// </remarks>
[Obsolete("Java: @Deprecated")]
public interface PaymentExport
{
    /**************************************************************************
     *  Export to File
     *  @param checks array of checks
     *  @param file file to export checks
     *  @return number of lines
     *************************************************************************/

    /// <summary>
    /// Export to File.
    /// </summary>
    /// <param name="checks">array of checks.</param>
    /// <param name="file">file to export checks.</param>
    /// <param name="error">error.</param>
    /// <returns>number of lines.</returns>
    [Obsolete("Java: @Deprecated")]
    int ExportToFile(X_C_PaySelectionCheck[]? checks, FileInfo? file, StringBuilder? error);
}	//	PaymentExport
