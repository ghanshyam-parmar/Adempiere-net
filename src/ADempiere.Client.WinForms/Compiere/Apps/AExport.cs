using Adempiere.Print.Export;
using Compiere.Grid;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Export button consequence: asks for a file and writes the current tab's rows with <see cref="GridTabExcelExporter"/>.
/// Port of <c>org.compiere.apps.AExport</c> (FR [ 1943731 ] Window data export functionality).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFileChooser</c> + <c>showSaveDialog</c> → <see cref="SaveFileDialog"/>; Java's single choosable filter
/// (<c>new ExtensionFileFilter("xls", …)</c>) becomes the dialog's <c>Filter</c> string. The chosen name is then passed
/// through <see cref="ExtensionFileFilter.GetFile(FileInfo, FileFilter?)"/> exactly as Java does
/// (<c>ExtensionFileFilter.getFile(chooser.getSelectedFile(), chooser.getFileFilter())</c>), so a missing <c>.xls</c>
/// is appended by the ported filter and not by the dialog (<see cref="FileDialog.AddExtension"/> is turned off for that
/// reason).</item>
/// <item><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>? (the ported <see cref="Env.GetCtx"/> type).</item>
/// <item><c>File.createNewFile()</c> → creating the file only when it does not exist
/// (<see cref="FileInfo.Exists"/> / <see cref="FileInfo.Create"/>), which is Java's documented behaviour of not
/// truncating an existing file. <c>IOException</c> → <see cref="IOException"/> plus
/// <see cref="UnauthorizedAccessException"/> in the same <c>when</c> filter (both are Java <c>IOException</c> causes).</item>
/// <item><c>parent.setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c>/<c>getDefaultCursor</c> →
/// <see cref="Control.Cursor"/> with <see cref="Cursors.WaitCursor"/>/<see cref="Cursors.Default"/>.</item>
/// <item><c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>; <c>e.printStackTrace()</c> →
/// <see cref="Console.Error"/>.</item>
/// <item>Java's 4-argument <c>ADialog.error(WindowNo, parent, AD_Message, msg)</c> is not declared by the ported
/// <see cref="ADialog"/> (only the 3-argument overload is). The private <see cref="Error"/> helper folds the additional
/// message into the translated text and calls <see cref="ADialog.Error(int, IWin32Window?, string?)"/>, which is the same
/// dialog content Java produced.</item>
/// <item><c>APanel.getCurrentTab()</c> is not declared by the ported, partial <see cref="APanel"/>; the private
/// <see cref="GetCurrentTab"/> resolves the panel's <see cref="VTabbedPane"/> (the panel adds it as a child) and asks it
/// for the selected tab, which is what Java's accessor returns.</item>
/// <item><c>GridTabExcelExporter.export(File, null)</c> → <c>AbstractExcelExporter.Export(FileInfo, Language)</c>
/// with a <see langword="null"/> language, as in Java. The ported exporter writes delimited text where Java wrote a binary
/// workbook (documented in <c>GridTabExcelExporter</c>); the call shape is unchanged.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java; its one constructor and the private <c>createXLS</c> are
/// both ported.</para>
/// </remarks>
public class AExport
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private readonly CLogger log = CLogger.GetCLogger(typeof(AExport));

    /// <summary>The context (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>The window number used for the dialogs (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>
    /// Exports the current tab to a file: choose the file, create it, validate the extension and run the exporter
    /// (Java <c>AExport(APanel)</c>).
    /// </summary>
    /// <param name="parent">the window panel that invoked the export.</param>
    public AExport(APanel parent)
    {
        ArgumentNullException.ThrowIfNull(parent);

        m_ctx = Env.GetCtx();
        m_WindowNo = parent.GetWindowNo();

        //
        using var chooser = new SaveFileDialog();
        var filter = new ExtensionFileFilter("xls", Msg.GetMsg(m_ctx, "FileXLS"));
        //	Java: chooser.addChoosableFileFilter(new ExtensionFileFilter("xls", Msg.getMsg(m_ctx, "FileXLS"))).
        chooser.Filter = filter.GetDescription() + "|*.xls";
        chooser.AddExtension = false;	//	ExtensionFileFilter.getFile appends the extension below, as in Java.
        if (chooser.ShowDialog(parent) != DialogResult.OK)
        {
            return;
        }

        //	Create File.
        var outFile = ExtensionFileFilter.GetFile(new FileInfo(chooser.FileName), filter);
        try
        {
            //	Java: outFile.createNewFile() — create only when it does not exist.
            if (!outFile.Exists)
            {
                outFile.Create().Dispose();
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Log(LogLevel.Severe, "", e);
            Error(m_WindowNo, parent, "FileCannotCreate", e.Message);
            return;
        }

        var ext = outFile.FullName;
        //	no extension.
        var lastDot = ext.LastIndexOf('.');
        if (lastDot == -1)
        {
            Error(m_WindowNo, parent, "FileInvalidExtension", null);
            return;
        }

        ext = ext[(lastDot + 1)..].ToLowerInvariant();
        log.Config("File=" + outFile.FullName + "; Type=" + ext);

        parent.Cursor = Cursors.WaitCursor;
        try
        {
            if (ext.Equals("xls", StringComparison.Ordinal))
            {
                CreateXls(outFile, GetCurrentTab(parent)!);
            }
            else
            {
                Error(m_WindowNo, parent, "FileInvalidExtension", null);
            }
        }
        catch (Exception e)
        {
            Error(m_WindowNo, parent, "Error", e.Message);
            if (CLogMgt.IsLevelFinest())
            {
                //	Java: e.printStackTrace().
                Console.Error.WriteLine(e);
            }
        }
        finally
        {
            parent.Cursor = Cursors.Default;
        }
    }

    /// <summary>
    /// Writes the tab rows to the file (Java <c>createXLS</c>).
    /// </summary>
    /// <param name="outFile">the destination file.</param>
    /// <param name="tab">the tab to export.</param>
    /// <exception cref="Exception">declared by Java (<c>throws Exception</c>); C# has no checked exceptions, so the
    /// exporter failures propagate to the constructor's catch block as in Java.</exception>
    private void CreateXls(FileInfo outFile, GridTab tab)
    {
        var exporter = new GridTabExcelExporter(m_ctx, tab);
        exporter.Export(outFile, (Language?)null);
    }

    /// <summary>
    /// Shows an error dialog with an additional detail (substitute for the unported 4-argument
    /// <c>ADialog.error</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    /// <param name="parent">the owner control.</param>
    /// <param name="adMessage">the message or <c>@AD_Message@</c> token.</param>
    /// <param name="msg">the additional message, or <see langword="null"/>.</param>
    private static void Error(int windowNo, Control? parent, string adMessage, string? msg)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(msg))
        {
            text += Environment.NewLine + msg;
        }

        ADialog.Error(windowNo, parent, text);
    }

    /// <summary>
    /// Returns the selected tab of the panel (substitute for the unported <c>APanel.getCurrentTab</c>).
    /// </summary>
    /// <param name="parent">the panel.</param>
    /// <returns>the selected tab, or <see langword="null"/>.</returns>
    private static GridTab? GetCurrentTab(APanel parent)
        => parent.Controls.OfType<VTabbedPane>().FirstOrDefault()?.GetSelectedTab();
}
