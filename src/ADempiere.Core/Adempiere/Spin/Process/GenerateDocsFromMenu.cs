using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generate Documentation from Menu, exported through a reStructuredText/Markdown converter.
/// Port of <c>org.spin.process.GenerateDocsFromMenu</c> (427 lines) and of its generated parent
/// <c>org.spin.process.GenerateDocsFromMenuAbstract</c> (82 lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>Class.forName</c> → <see cref="Type.GetType(string, bool)"/> with an
/// assembly lookup of this class as fallback; <c>clazz.newInstance()</c> → <see cref="Activator.CreateInstance(Type)"/>;
/// <c>java.io.File</c>/<c>FileWriter</c> → <see cref="System.IO.Directory"/> /
/// <see cref="System.IO.File.WriteAllText(string, string)"/>; <c>File.separator</c> →
/// <see cref="System.IO.Path.DirectorySeparatorChar"/>; <c>String.toLowerCase()</c> →
/// <see cref="string.ToLowerInvariant"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.List</c> →
/// <see cref="List{T}"/>. The writer's charset is Java's platform default; .NET writes UTF-8 (the port's file-writing
/// convention).</para>
/// <para><c>GenerateDocsFromMenuAbstract</c> is not ported: its generated parameter names and the two values read by
/// <see cref="Prepare"/> are reduced to the private fields/getters used here, and the unused process-id/value/name
/// accessors are not carried (the same reduction the port uses for other generated parents).</para>
/// <para><b>Documented gap (missing dependency, not invented):</b> the documentation generators
/// <c>org.spin.util.docs.AbstractDocumentationSource</c> and its five <c>FunctionalDocsFor*</c> implementations
/// (<c>FunctionalDocsForMenu</c>, <c>FunctionalDocsForProcess</c>, <c>FunctionalDocsForWindow</c>,
/// <c>FunctionalDocsForForm</c>, <c>FunctionalDocsForSmartBrowse</c>) are not ported. The base converter layer they
/// build on (<c>AbstractTextConverter</c>, <c>IIndex</c>, <c>ReStructuredTextConverter</c>, <c>MarkdownConverter</c>) is
/// on disk and is used unchanged. Consequently each <c>documentFor*</c> entry point keeps its Java signature and its
/// place in the control flow but only logs the gap: the document body, its index entry and its file cannot be produced
/// here, and nothing is fabricated in their place. The folder/index handling around those entry points is ported
/// (the <c>FunctionalDocsFor*</c> folder names are mirrored as constants below), so the process still builds the index
/// skeleton in the target directory. When the generators land, only the five <c>DocumentFor*</c> bodies change.</para>
/// <para>Because the document bodies are the gap, <c>created</c> stays at Java's initial value; Java increments it (and
/// writes an <c>@AD_*_ID@</c> log line) for every generated document.</para>
/// </remarks>
public class GenerateDocsFromMenu : SvrProcess
{
    /// <summary>Parameter Name for Export Format.</summary>
    private const string DOCSEXPORTFORMAT = "DocsExportFormat";

    /// <summary>Parameter Name for File_Directory.</summary>
    private const string FILE_DIRECTORY = "File_Directory";

    /// <summary>Parameter Value for Export Format.</summary>
    private string? docsExportFormat;

    /// <summary>Parameter Value for File_Directory.</summary>
    private string? directory;

    /// <summary>Converter.</summary>
    /// <remarks>Java initializes the field with <see langword="null"/> and assigns it in <see cref="DoIt"/>.</remarks>
    private AbstractTextConverter textConverter = null!;

    /// <summary>Index Converter.</summary>
    /// <remarks>Java initializes the field with <see langword="null"/> and assigns it in <see cref="DoIt"/>.</remarks>
    private AbstractTextConverter indexConverter = null!;

    /// <summary>Created.</summary>
    private int created = 0;

    /// <summary>Folder Name.</summary>
    public const string FOLDER_NAME = "functional-guide";

    /// <summary>Mirror of <c>FunctionalDocsForMenu.SUB_FOLDER_NAME</c>.</summary>
    private const string SUB_FOLDER_MENU = "menu";

    /// <summary>Mirror of <c>FunctionalDocsForProcess.SUB_FOLDER_NAME</c>.</summary>
    private const string SUB_FOLDER_PROCESS = "process";

    /// <summary>Mirror of <c>FunctionalDocsForWindow.SUB_FOLDER_NAME</c>.</summary>
    private const string SUB_FOLDER_WINDOW = "window";

    /// <summary>Mirror of <c>FunctionalDocsForForm.SUB_FOLDER_NAME</c>.</summary>
    private const string SUB_FOLDER_FORM = "form";

    /// <summary>Mirror of <c>FunctionalDocsForSmartBrowse.SUB_FOLDER_NAME</c>.</summary>
    private const string SUB_FOLDER_SMART_BROWSE = "smart-browse";

    /// <summary>Mirror of <c>FunctionalDocsForMenu.FOLDER_NAME</c>.</summary>
    private static readonly string MenuFolderName = FOLDER_NAME + Path.DirectorySeparatorChar + SUB_FOLDER_MENU;

    /// <summary>Mirror of <c>FunctionalDocsForProcess.FOLDER_NAME</c>.</summary>
    private static readonly string ProcessFolderName = FOLDER_NAME + Path.DirectorySeparatorChar + SUB_FOLDER_PROCESS;

    /// <summary>Mirror of <c>FunctionalDocsForWindow.FOLDER_NAME</c>.</summary>
    private static readonly string WindowFolderName = FOLDER_NAME + Path.DirectorySeparatorChar + SUB_FOLDER_WINDOW;

    /// <summary>Mirror of <c>FunctionalDocsForForm.FOLDER_NAME</c>.</summary>
    private static readonly string FormFolderName = FOLDER_NAME + Path.DirectorySeparatorChar + SUB_FOLDER_FORM;

    /// <summary>Mirror of <c>FunctionalDocsForSmartBrowse.FOLDER_NAME</c>.</summary>
    private static readonly string SmartBrowseFolderName = FOLDER_NAME + Path.DirectorySeparatorChar + SUB_FOLDER_SMART_BROWSE;

    /// <inheritdoc />
    protected override void Prepare()
    {
        docsExportFormat = GetParameterAsString(DOCSEXPORTFORMAT);
        directory = GetParameterAsString(FILE_DIRECTORY);
    }

    /// <summary>Getter Parameter Value for Export Format.</summary>
    private string? GetDocsExportFormat() => docsExportFormat;

    /// <summary>Getter Parameter Value for File_Directory.</summary>
    private string? GetDirectory() => directory;

    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	The spin docs package is ported into Compiere.Util (e.g. org.spin.util.docs.ReStructuredTextConverter
        //	-> Compiere.Util.ReStructuredTextConverter); the parameter holds the Java class name.
        var converterTypeName = GetDocsExportFormat();
        if (converterTypeName is not null
            && converterTypeName.StartsWith("org.spin.util.docs.", StringComparison.Ordinal))
        {
            converterTypeName = "Compiere.Util." + converterTypeName["org.spin.util.docs.".Length..];
        }
        var clazz = converterTypeName is null
            ? null
            : (Type.GetType(converterTypeName, false)
               ?? typeof(GenerateDocsFromMenu).Assembly.GetType(converterTypeName, false));
        if (clazz is null
            || !typeof(AbstractTextConverter).IsAssignableFrom(clazz))
        {
            throw new AdempiereException("@DocsExportFormat@ @NotMatched@");
        }
        //	Instance
        textConverter = (AbstractTextConverter)(Activator.CreateInstance(clazz)
                                                 ?? throw new AdempiereException("@DocsExportFormat@ @NotMatched@"));
        indexConverter = (AbstractTextConverter)(Activator.CreateInstance(clazz)
                                                  ?? throw new AdempiereException("@DocsExportFormat@ @NotMatched@"));
        ((IIndex)indexConverter).AddGroup("Functional Guide", FOLDER_NAME, 1);
        LoadMenu();
        LoadProcess();
        LoadWindow();
        LoadForm();
        LoadSmartBrowse();
        //	Save Main index
        if (indexConverter.GetMainIndex() is not null
            && !global::Compiere.Util.Util.IsEmpty(indexConverter.GetMainIndexFileName()))
        {
            //	Java dereferences getDirectory() (NullPointerException when unset); the null-forgiving operator keeps that.
            var folderName = GetDirectory()!;
            var fileName = FOLDER_NAME + Path.DirectorySeparatorChar + textConverter.GetMainIndexFileName();
            if (!global::Compiere.Util.Util.IsEmpty(fileName))
            {
                WriteFile(folderName, fileName, indexConverter.GetMainIndex().ToString());
            }
        }
        return "@Created@ " + created;
    }

    /// <summary>
    /// Load Menu for documents.
    /// </summary>
    private void LoadMenu()
    {
        var whereClause = new StringBuilder("AD_Client_ID = " + GetAD_Client_ID() + " AND IsSummary = 'N'");
        if (GetRecord_ID() > 0)
        {
            whereClause.Append(" AND ").Append("AD_Menu_ID = ").Append(GetRecord_ID());
        }
        //	Get Result
        var menuList = MMenu.Get(GetCtx(), whereClause.ToString(), Get_TrxName());
        if (menuList is null
            || menuList.Length == 0)
        {
            return;
        }
        var folderName = GetDirectory() + Path.DirectorySeparatorChar + MenuFolderName;
        var fileName = textConverter.GetIndexFileName();
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            indexConverter.AddHeaderIndexName(MenuFolderName);
            indexConverter.NewLine();
            indexConverter.AddSection("Menu");
            indexConverter.NewLine();
            ((IIndex)indexConverter).AddTreeDefinition(1, true);
            ((IIndex)indexConverter).AddGroup("Menu", MenuFolderName, 2);
        }
        //
        foreach (var menu in menuList)
        {
            //	For Menu
            DocumentForMenu(menu, folderName);
            textConverter.Clear();
        }
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            WriteFile(folderName, fileName!, indexConverter.ToString());
        }
        //	Clear
        indexConverter.Clear();
    }

    /// <summary>
    /// Load Process for documents.
    /// </summary>
    private void LoadProcess()
    {
        var processList = new Query(GetCtx(), I_AD_Process.Table_Name, null, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .List<MProcess>();
        //	Get Result
        if (processList is null
            || processList.Count == 0)
        {
            return;
        }
        var folderName = GetDirectory() + Path.DirectorySeparatorChar + ProcessFolderName;
        var fileName = textConverter.GetIndexFileName();
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            indexConverter.AddHeaderIndexName(ProcessFolderName);
            indexConverter.NewLine();
            indexConverter.AddSection("Process");
            indexConverter.NewLine();
            ((IIndex)indexConverter).AddTreeDefinition(1, true);
            ((IIndex)indexConverter).AddGroup("Process", ProcessFolderName, 2);
        }
        //
        foreach (var process in processList)
        {
            //	For Process
            DocumentForProcess(process, folderName);
            textConverter.Clear();
        }
        //
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            WriteFile(folderName, fileName!, indexConverter.ToString());
        }
        //	Clear
        indexConverter.Clear();
    }

    /// <summary>
    /// Load window for documents.
    /// </summary>
    private void LoadWindow()
    {
        var windowList = new Query(GetCtx(), I_AD_Window.Table_Name, null, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .List<MWindow>();
        //	Get Result
        if (windowList is null
            || windowList.Count == 0)
        {
            return;
        }
        var folderName = GetDirectory() + Path.DirectorySeparatorChar + WindowFolderName;
        var fileName = textConverter.GetIndexFileName();
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            indexConverter.AddHeaderIndexName(WindowFolderName);
            indexConverter.NewLine();
            indexConverter.AddSection("Windows");
            indexConverter.NewLine();
            ((IIndex)indexConverter).AddTreeDefinition(1, true);
            ((IIndex)indexConverter).AddGroup("Window", ProcessFolderName, 2);
        }
        //
        foreach (var window in windowList)
        {
            //	For Window
            DocumentForWindow(window, folderName);
            textConverter.Clear();
        }
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            WriteFile(folderName, fileName!, indexConverter.ToString());
        }
        //	Clear
        indexConverter.Clear();
    }

    /// <summary>
    /// Load Form for documents.
    /// </summary>
    private void LoadForm()
    {
        var formList = new Query(GetCtx(), I_AD_Form.Table_Name, null, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .List<MForm>();
        //	Get Result
        if (formList is null
            || formList.Count == 0)
        {
            return;
        }
        var folderName = GetDirectory() + Path.DirectorySeparatorChar + FormFolderName;
        var fileName = textConverter.GetIndexFileName();
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            indexConverter.AddHeaderIndexName(FormFolderName);
            indexConverter.NewLine();
            indexConverter.AddSection("Forms");
            indexConverter.NewLine();
            ((IIndex)indexConverter).AddTreeDefinition(1, true);
            ((IIndex)indexConverter).AddGroup("Form", ProcessFolderName, 2);
        }
        //
        foreach (var form in formList)
        {
            //	For Window
            DocumentForForm(form, folderName);
            textConverter.Clear();
        }
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            WriteFile(folderName, fileName!, indexConverter.ToString());
        }
        //	Clear
        indexConverter.Clear();
    }

    /// <summary>
    /// Load Smart Browse for documents.
    /// </summary>
    private void LoadSmartBrowse()
    {
        //	MBrowse is not ported; its generated row carries the same table and Name column.
        var smartBrowseList = new Query(GetCtx(), I_AD_Browse.Table_Name, null, Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .List<X_AD_Browse>();
        //	Get Result
        if (smartBrowseList is null
            || smartBrowseList.Count == 0)
        {
            return;
        }
        var folderName = GetDirectory() + Path.DirectorySeparatorChar + SmartBrowseFolderName;
        var fileName = textConverter.GetIndexFileName();
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            indexConverter.AddHeaderIndexName(SmartBrowseFolderName);
            indexConverter.NewLine();
            indexConverter.AddSection("Smart Browsers");
            indexConverter.NewLine();
            ((IIndex)indexConverter).AddTreeDefinition(1, true);
            ((IIndex)indexConverter).AddGroup("Smart Browsers", ProcessFolderName, 2);
        }
        //
        foreach (var smartBrowse in smartBrowseList)
        {
            //	For Window
            DocumentForSmartBrowse(smartBrowse, folderName);
            textConverter.Clear();
        }
        if (!global::Compiere.Util.Util.IsEmpty(fileName))
        {
            WriteFile(folderName, fileName!, indexConverter.ToString());
        }
        //	Clear
        indexConverter.Clear();
    }

    /// <summary>
    /// Create Document for menu.
    /// </summary>
    /// <param name="menu">Menu.</param>
    /// <param name="folderName">Target folder.</param>
    /// <remarks>
    /// Documented gap: <c>FunctionalDocsForMenu</c> (and its <c>AbstractDocumentationSource</c> contract) is not ported;
    /// Java's <c>createDocumentation</c>/<c>addIndex</c>/<c>getDocumentName</c>/<c>writeFile</c>/<c>addLog</c> block has no
    /// counterpart here, so the gap is logged and the document is skipped.
    /// </remarks>
    private void DocumentForMenu(MMenu menu, string? folderName)
    {
        log.Warning("Documentation for menu " + menu.Name + " skipped in " + folderName
                    + ": org.spin.util.docs.FunctionalDocsForMenu is not ported");
    }

    /// <summary>
    /// Create Document for process.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <param name="folderName">Target folder.</param>
    /// <remarks>Documented gap: <c>FunctionalDocsForProcess</c> is not ported; see <see cref="DocumentForMenu"/>.</remarks>
    private void DocumentForProcess(MProcess process, string? folderName)
    {
        log.Warning("Documentation for process " + process.Name + " skipped in " + folderName
                    + ": org.spin.util.docs.FunctionalDocsForProcess is not ported");
    }

    /// <summary>
    /// Create Document for Window.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <param name="folderName">Target folder.</param>
    /// <remarks>Documented gap: <c>FunctionalDocsForWindow</c> is not ported; see <see cref="DocumentForMenu"/>.</remarks>
    private void DocumentForWindow(MWindow window, string? folderName)
    {
        log.Warning("Documentation for window " + window.Name + " skipped in " + folderName
                    + ": org.spin.util.docs.FunctionalDocsForWindow is not ported");
    }

    /// <summary>
    /// Create Document for Form.
    /// </summary>
    /// <param name="form">Form.</param>
    /// <param name="folderName">Target folder.</param>
    /// <remarks>Documented gap: <c>FunctionalDocsForForm</c> is not ported; see <see cref="DocumentForMenu"/>.</remarks>
    private void DocumentForForm(MForm form, string? folderName)
    {
        log.Warning("Documentation for form " + form.Name + " skipped in " + folderName
                    + ": org.spin.util.docs.FunctionalDocsForForm is not ported");
    }

    /// <summary>
    /// Create Document for Smart Browse.
    /// </summary>
    /// <param name="smartBrowse">Smart browse (the generated <c>AD_Browse</c> row; <c>MBrowse</c> is not ported).</param>
    /// <param name="folderName">Target folder.</param>
    /// <remarks>Documented gap: <c>FunctionalDocsForSmartBrowse</c> is not ported; see <see cref="DocumentForMenu"/>.</remarks>
    private void DocumentForSmartBrowse(X_AD_Browse smartBrowse, string? folderName)
    {
        log.Warning("Documentation for smart browse " + smartBrowse.Name + " skipped in " + folderName
                    + ": org.spin.util.docs.FunctionalDocsForSmartBrowse is not ported");
    }

    /// <summary>
    /// Write file.
    /// </summary>
    /// <param name="folderName">Target folder (created when missing, like Java's <c>mkdirs</c>).</param>
    /// <param name="fileName">File name (may contain a sub-folder).</param>
    /// <param name="value">Content.</param>
    private void WriteFile(string folderName, string fileName, string? value)
    {
        Directory.CreateDirectory(folderName);
        //	Create File
        var exportFile = Path.Combine(folderName, fileName);
        File.WriteAllText(exportFile, value);
    }

    //	Java's getValidName(String) (Java lines 418-426) is omitted: it is only called by the five documentFor* methods,
    //	whose bodies are the documented gap above. Returning (fileName + "." + getExtension()).toLowerCase() has no
    //	caller until AbstractDocumentationSource/FunctionalDocsFor* are ported, so carrying it would leave an unused
    //	private member; the Java expression is retained in this note for that follow-up.
}
