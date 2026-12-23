using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo.Handler;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// Convert an AD package definition into the 2pack XML package (documentation XML, dictionary XML and the compressed
/// archive).
/// Port of <c>org.adempiere.pipo.PackOut</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java extends <c>PackOutAbstract</c> (generated process metadata only) which extends <c>SvrProcess</c>; the
/// generated abstract class is not part of this port, so this class extends <see cref="SvrProcess"/> directly and
/// carries the same process identity constants (<c>PackOut</c> / 50004) plus the empty <see cref="Prepare"/>.
/// </item>
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>java.io.File</c> → <see cref="FileInfo"/> / <see cref="DirectoryInfo"/>; file separator →
/// <see cref="Path.DirectorySeparatorChar"/>.</item>
/// <item><c>javax.xml.transform.sax.SAXTransformerFactory</c>/<c>TransformerHandler</c>/<c>Transformer</c> →
/// <see cref="XmlWriter"/>: <c>startDocument</c>→<see cref="XmlWriter.WriteStartDocument()"/>,
/// <c>processingInstruction</c>→<see cref="XmlWriter.WriteProcessingInstruction(string,string)"/>,
/// <c>startElement</c>/<c>endElement</c>/<c>characters</c>/<c>endDocument</c> →
/// <see cref="XmlWriter.WriteStartElement(string)"/>/<see cref="XmlWriter.WriteEndElement"/>/
/// <see cref="XmlWriter.WriteString(string)"/>/<see cref="XmlWriter.WriteEndDocument"/>. The transformer properties
/// (UTF-8, indentation) become <see cref="XmlWriterSettings"/>; <c>indent-number</c> 4 becomes
/// <see cref="XmlWriterSettings.IndentChars"/> <c>"    "</c>.</item>
/// <item><c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value
/// with the helpers <see cref="AddAttribute"/> (Java's five-argument <c>addAttribute</c>) and
/// <see cref="StartElement"/> (writes the element and its attributes).</item>
/// <item><c>Env.setContext(ctx, key, value)</c>: the port's <see cref="Env"/> has no setter, so the value is written to
/// the context dictionary directly (<see cref="SetContext"/>); like <c>Properties.setProperty</c> the stored value is
/// text, but a <see langword="null"/> value is stored as <see langword="null"/> (Java throws a
/// <c>NullPointerException</c> from <c>Properties.setProperty</c>; the port keeps the export running).</item>
/// <item>The <c>X_AD_Package_Exp_Detail.TYPE_*</c> constants are not emitted by the generated C# class (the same gap
/// <see cref="IDFinder"/> documents for other generated constants); the private constants below carry the Java
/// values verbatim.</item>
/// <item><c>java.sql.Timestamp.toString()</c> (documentation XML) → <see cref="ToTimestampString"/> with Java's
/// <c>yyyy-MM-dd HH:mm:ss.fffffff</c> shape.</item>
/// <item>The ZK branch (reflective <c>org.zkoss.zul.Filedownload</c> call) is not ported: the web client does not exist
/// in this port and <c>ProcessUtil</c> (used only as its class-loader fallback) is not ported either. The archive is
/// still produced; only the forced browser download is skipped (documented at the call site).</item>
/// <item><c>MADPackageExpCustom.getById(...).getExporterInstance()</c> (<c>org.spin.model</c>) is not ported, so
/// <c>createCustomExport</c> and the <c>TYPE_CustomExport</c> dispatch branch are omitted (documented at the call
/// site).</item>
/// </list>
/// Pending ports (referenced, not yet present in this staging wave; Java has them, this repository does not): the 26
/// element handlers of <c>org.adempiere.pipo.handler</c> used as dispatch targets below (<c>ProcessElementHandler</c>,
/// <c>TaskElementHandler</c>, <c>FormElementHandler</c>, <c>WindowElementHandler</c>, <c>ViewElementHandler</c>,
/// <c>BrowseElementHandler</c>, <c>MenuElementHandler</c>, <c>ReportViewElementHandler</c>, <c>DataElementHandler</c>,
/// <c>TableElementHandler</c>, <c>RoleElementHandler</c>, <c>SQLStatementElementHandler</c>,
/// <c>ImpFormatElementHandler</c>, <c>CodeSnipitElementHandler</c>, <c>WorkflowElementHandler</c>,
/// <c>DynValRuleElementHandler</c>, <c>MessageElementHandler</c>, <c>PrintFormatElementHandler</c>,
/// <c>DistFileElementHandler</c>, <c>ReferenceElementHandler</c>, <c>AdElementHandler</c>,
/// <c>EntityTypeElementHandler</c>, <c>ASPModuleElementHandler</c>, <c>WindowCustomElementHandler</c>,
/// <c>ProcessCustomElementHandler</c>, <c>BrowseCustomElementHandler</c>). Their expected port shape is the Java one:
/// every handler implements <see cref="ElementHandler"/> and exposes
/// <c>Create(IDictionary&lt;string, object?&gt; ctx, XmlWriter document)</c>.
/// </remarks>
public class PackOut : SvrProcess
{
    private const string PackOutVer = "005";
    private string? packagedir;
    private string? packagename;
    private string? includesdir;

    /// <summary>Highest id that is still an official (system) record id.</summary>
    public const int MAX_OFFICIAL_ID = 999999;

    private IDictionary<string, object?>? localContext;

    private readonly ProcessElementHandler processHandler = new();
    private readonly TaskElementHandler taskHandler = new();
    private readonly FormElementHandler formHandler = new();
    private readonly WindowElementHandler windowHandler = new();
    private readonly ViewElementHandler viewHandler = new();
    private readonly BrowseElementHandler browseHandler = new();
    private readonly MenuElementHandler menuHandler = new();
    private readonly ReportViewElementHandler reportViewHandler = new();
    private readonly DataElementHandler dataHandler = new();
    private readonly TableElementHandler tableHandler = new();
    private readonly RoleElementHandler roleHandler = new();
    private readonly SQLStatementElementHandler sqlHandler = new();
    private readonly ImpFormatElementHandler impFormtHandler = new();
    private readonly CodeSnipitElementHandler codeHandler = new();
    private readonly WorkflowElementHandler workflowHandler = new();
    private readonly DynValRuleElementHandler dynValRuleHandler = new();
    private readonly MessageElementHandler messageHandler = new();
    private readonly PrintFormatElementHandler printFormatHandler = new();
    private readonly DistFileElementHandler distFileHandler = new();
    private readonly ReferenceElementHandler referenceHandler = new();
    private readonly AdElementHandler adElementHandler = new();
    private readonly EntityTypeElementHandler entitytypeHandler = new();
    private readonly ASPModuleElementHandler aspModuleHandler = new();
    private readonly WindowCustomElementHandler windowCustomizationHandler = new();
    private readonly ProcessCustomElementHandler processCustomizationHandler = new();
    private readonly BrowseCustomElementHandler browseCustomizationHandler = new();
    private readonly GenericPOHandler genericPOHandler = new();

    //	TYPE_* values of the generated Java X_AD_Package_Exp_Detail (not emitted by the C# generator).
    private const string TYPE_File_CodeOrOther = "C";
    private const string TYPE_Data = "D";
    private const string TYPE_Workflow = "F";
    private const string TYPE_ImportFormat = "IMP";
    private const string TYPE_ApplicationOrModule = "M";
    private const string TYPE_ProcessReport = "P";
    private const string TYPE_ReportView = "R";
    private const string TYPE_Role = "S";
    private const string TYPE_CodeSnipit = "SNI";
    private const string TYPE_SQLStatement = "SQL";
    private const string TYPE_Table = "T";
    private const string TYPE_Window = "W";
    private const string TYPE_Form = "X";
    private const string TYPE_DynamicValidationRule = "V";
    private const string TYPE_Message = "MSG";
    private const string TYPE_PrintFormat = "PFT";
    private const string TYPE_Reference = "REF";
    private const string TYPE_ModelValidator = "MV";
    private const string TYPE_EntityType = "ET";
    private const string TYPE_SmartBrowse = "SB";
    private const string TYPE_SmartView = "SV";
    private const string TYPE_ASPModule = "ASP";

    /// <summary>PackOut process value (from the generated <c>PackOutAbstract</c>).</summary>
    public const string ProcessValue = "PackOut";

    /// <summary>PackOut process name (from the generated <c>PackOutAbstract</c>).</summary>
    public const string ProcessName = "PackOut";

    /// <summary>PackOut process id (from the generated <c>PackOutAbstract</c>).</summary>
    public const int ProcessId = 50004;

    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        InitContext();

        Stream? packageDocStream = null;
        Stream? packOutDocStream = null;
        XmlWriter? packageDocument = null;
        XmlWriter? packOutDocument = null;
        log.Info("doIt - AD_PACKAGE_EXP_ID=" + GetRecord_ID());
        if (GetRecord_ID() == 0)
        {
            throw new ArgumentException("No Record");	//
        }

        try
        {
            var exportPackage = new MPackageExp(GetCtx(), GetRecord_ID(), Get_TrxName());
            //	Create the package documentation
            packagedir = exportPackage.File_Directory!.Trim();
            if (!packagedir.EndsWith("/", StringComparison.Ordinal)
                && !packagedir.EndsWith("\\", StringComparison.Ordinal))
            {
                packagedir += Path.DirectorySeparatorChar;
            }

            packagename = packagedir + exportPackage.Name;
            includesdir = exportPackage.Name + Path.DirectorySeparatorChar + "**";
            Directory.CreateDirectory(packagename + Path.DirectorySeparatorChar + "doc"
                                      + Path.DirectorySeparatorChar);
            var file_document = packagename + Path.DirectorySeparatorChar + "doc" + Path.DirectorySeparatorChar
                                + exportPackage.Name + "Doc.xml";
            packageDocStream = new FileStream(file_document, FileMode.Create, FileAccess.Write);
            packageDocument = XmlWriter.Create(packageDocStream, CreateTransformerSettings(new UTF8Encoding(false)));
            packageDocument.WriteStartDocument();
            var atts = new Dictionary<string, string>(StringComparer.Ordinal);
            atts.Clear();
            packageDocument.WriteProcessingInstruction("xml-stylesheet",
                "type=\"text/css\" href=\"adempiereDocument.css\"");
            StartElement(packageDocument, "", "", "adempiereDocument", atts);
            StartElement(packageDocument, "", "", "header", atts);
            Characters(packageDocument, (exportPackage.Name + " Package Description").ToCharArray(), 0,
                (exportPackage.Name + " Package Description").Length);
            EndElement(packageDocument, "", "", "header");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Package Name:").ToCharArray(), 0, ("Package Name:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "packagename", atts);
            Characters(packageDocument, exportPackage.Name!.ToCharArray(), 0, exportPackage.Name!.Length);
            EndElement(packageDocument, "", "", "packagename");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Creator:").ToCharArray(), 0, ("Creator:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "creator", atts);
            Characters(packageDocument, exportPackage.UserName!.ToCharArray(), 0, exportPackage.UserName!.Length);
            EndElement(packageDocument, "", "", "creator");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Email Address:").ToCharArray(), 0, ("Email Address:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "creatorcontact", atts);
            Characters(packageDocument, exportPackage.EMail!.ToCharArray(), 0, exportPackage.EMail!.Length);
            EndElement(packageDocument, "", "", "creatorcontact");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Created:").ToCharArray(), 0, ("Created:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "createddate", atts);
            Characters(packageDocument, ToTimestampString(exportPackage.Created).ToCharArray(), 0,
                ToTimestampString(exportPackage.Created).Length);
            EndElement(packageDocument, "", "", "createddate");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Updated:").ToCharArray(), 0, ("Updated:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "updateddate", atts);
            Characters(packageDocument, ToTimestampString(exportPackage.Updated).ToCharArray(), 0,
                ToTimestampString(exportPackage.Updated).Length);
            EndElement(packageDocument, "", "", "updateddate");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Description:").ToCharArray(), 0, ("Description:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "description", atts);
            var description = exportPackage.Description ?? "";
            Characters(packageDocument, description.ToCharArray(), 0, description.Length);
            EndElement(packageDocument, "", "", "description");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Instructions:").ToCharArray(), 0, ("Instructions:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "instructions", atts);
            var instructions = exportPackage.Instructions ?? "";
            Characters(packageDocument, instructions.ToCharArray(), 0, instructions.Length);
            EndElement(packageDocument, "", "", "instructions");
            StartElement(packageDocument, "", "", "H1", atts);
            Characters(packageDocument, ("Files in Package:").ToCharArray(), 0, ("Files in Package:").Length);
            EndElement(packageDocument, "", "", "H1");
            StartElement(packageDocument, "", "", "file", atts);
            Characters(packageDocument, ("File: PackOut.xml").ToCharArray(), 0, ("File: PackOut.xml").Length);
            EndElement(packageDocument, "", "", "file");
            StartElement(packageDocument, "", "", "filedirectory", atts);
            Characters(packageDocument, ("Directory: \\dict\\").ToCharArray(), 0, ("Directory: \\dict\\").Length);
            EndElement(packageDocument, "", "", "filedirectory");
            StartElement(packageDocument, "", "", "filenotes", atts);
            Characters(packageDocument, ("Notes: Contains all application/object settings for package").ToCharArray(),
                0, ("Notes: Contains all application/object settings for package").Length);
            EndElement(packageDocument, "", "", "filenotes");
            Directory.CreateDirectory(packagename + Path.DirectorySeparatorChar + "dict"
                                      + Path.DirectorySeparatorChar);
            var file_menu = packagename + Path.DirectorySeparatorChar + "dict" + Path.DirectorySeparatorChar
                            + "PackOut.xml";
            packOutDocStream = new FileStream(file_menu, FileMode.Create, FileAccess.Write);
            packOutDocument = XmlWriter.Create(packOutDocStream, CreateTransformerSettings(new UTF8Encoding(false)));
            packOutDocument.WriteStartDocument();
            atts.Clear();
            AddAttribute(atts, "", "", "Name", "CDATA", exportPackage.Name);
            AddAttribute(atts, "", "", "Version", "CDATA", exportPackage.PK_Version);
            AddAttribute(atts, "", "", "CompVer", "CDATA", exportPackage.ReleaseNo);
            AddAttribute(atts, "", "", "DataBase", "CDATA", exportPackage.Version);
            AddAttribute(atts, "", "", "Description", "CDATA", exportPackage.Description);
            AddAttribute(atts, "", "", "creator", "CDATA", exportPackage.UserName);
            AddAttribute(atts, "", "", "creatorcontact", "CDATA", exportPackage.EMail);
            AddAttribute(atts, "", "", "createddate", "CDATA", ToTimestampString(exportPackage.Created));
            AddAttribute(atts, "", "", "updateddate", "CDATA", ToTimestampString(exportPackage.Updated));
            AddAttribute(atts, "", "", "PackOutVer", "CDATA", PackOutVer);

            StartElement(packOutDocument, "", "", "adempiereAD", atts);
            atts.Clear();

            var packageDetailList = new Query(GetCtx(), I_AD_Package_Exp_Detail.Table_Name,
                    I_AD_Package_Exp.COLUMNNAME_AD_Package_Exp_ID + " = ?", Get_TrxName())
                .SetParameters(GetRecord_ID())
                .SetOnlyActiveRecords(true)
                .SetOrderBy(I_AD_Package_Exp_Detail.COLUMNNAME_Line)
                .List<MPackageExpDetail>();
            //	Iterate
            foreach (var detail in packageDetailList)
            {
                var type = detail.Type;
                SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID, detail.AD_EntityType_ID);
                //
                log.Info("Line = " + detail.Line);
                if (string.Equals(type, TYPE_ApplicationOrModule, StringComparison.Ordinal))
                {
                    CreateMenu(detail.AD_Menu_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_ProcessReport, StringComparison.Ordinal))
                {
                    CreateProcess(detail.AD_Process_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_ReportView, StringComparison.Ordinal))
                {
                    CreateReportview(detail.AD_ReportView_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Data, StringComparison.Ordinal))
                {
                    CreateData(detail.AD_Table_ID, detail.SQLStatement, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Table, StringComparison.Ordinal))
                {
                    CreateTable(detail.AD_Table_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Form, StringComparison.Ordinal))
                {
                    CreateForm(detail.AD_Form_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Window, StringComparison.Ordinal))
                {
                    CreateWindow(detail.AD_Window_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_SmartBrowse, StringComparison.Ordinal))
                {
                    CreateBrowse(detail.AD_Browse_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_SmartView, StringComparison.Ordinal))
                {
                    CreateView(detail.AD_ReportView_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Role, StringComparison.Ordinal))
                {
                    CreateRoles(detail.AD_Role_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_SQLStatement, StringComparison.Ordinal))
                {
                    CreateSQL(detail.SQLStatement, detail.DBType, packOutDocument);
                }
                else if (string.Equals(type, TYPE_ImportFormat, StringComparison.Ordinal))
                {
                    CreateImpFormat(detail.AD_ImpFormat_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Reference, StringComparison.Ordinal))
                {
                    CreateReference(detail.AD_Reference_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_CodeSnipit, StringComparison.Ordinal))
                {
                    CreateSnipit(
                        detail.Destination_Directory,
                        detail.Destination_FileName,
                        detail.AD_Package_Code_Old,
                        detail.AD_Package_Code_New,
                        detail.ReleaseNo,
                        packOutDocument);
                }
                else if (string.Equals(type, TYPE_Workflow, StringComparison.Ordinal))
                {
                    CreateWorkflow(detail.AD_Workflow_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_DynamicValidationRule, StringComparison.Ordinal))
                {
                    CreateDynamicRuleValidation(detail.AD_Val_Rule_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_Message, StringComparison.Ordinal))
                {
                    CreateMessage(detail.AD_Message_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_PrintFormat, StringComparison.Ordinal))
                {
                    CreatePrintFormat(detail.AD_PrintFormat_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_ModelValidator, StringComparison.Ordinal))
                {
                    CreateModelValidator(detail.AD_ModelValidator_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_EntityType, StringComparison.Ordinal))
                {
                    CreateEntityType(detail.AD_EntityType_ID, packOutDocument);
                }
                else if (string.Equals(type, TYPE_ASPModule, StringComparison.Ordinal))
                {
                    CreateASPModule(detail.ASP_Module_ID, packOutDocument);
                }
                //	TYPE_CustomExport ("CEP"): Java calls createCustomExport(detail.getAD_Package_Exp_Custom_ID()...)
                //	through MADPackageExpCustom, which is not ported (see the type remarks); branch omitted.
                else if (string.Equals(type, TYPE_File_CodeOrOther, StringComparison.Ordinal))
                {
                    log.Log(LogLevel.Info, "In PackOut.java handling Code or Other 2pack module creation");

                    string? fullDirectory = exportPackage.File_Directory + exportPackage.Name + detail.Target_Directory;
                    log.Log(LogLevel.Info, "fullDirectory" + fullDirectory);
                    string? targetDirectoryModified;
                    const char fileseperator1 = '/';
                    const char fileseperator2 = '\\';
                    //	Correct package for proper file separator
                    if (string.Equals(Path.DirectorySeparatorChar.ToString(), "/", StringComparison.Ordinal))
                    {
                        targetDirectoryModified = fullDirectory!.Replace(fileseperator2, fileseperator1);
                    }
                    else
                    {
                        targetDirectoryModified = fullDirectory!.Replace(fileseperator1, fileseperator2);
                    }

                    var target_File = targetDirectoryModified!;
                    Directory.CreateDirectory(target_File);
                    fullDirectory = detail.File_Directory;
                    targetDirectoryModified = null;
                    //	Correct package for proper file separator (Java replaces the same way in both branches)
                    if (string.Equals(Path.DirectorySeparatorChar.ToString(), "/", StringComparison.Ordinal))
                    {
                        targetDirectoryModified = fullDirectory!.Replace(fileseperator2, fileseperator1);
                    }
                    else
                    {
                        targetDirectoryModified = fullDirectory!.Replace(fileseperator2, fileseperator1);
                    }

                    CopyCode(
                        targetDirectoryModified + detail.FileName,
                        target_File + detail.FileName);

                    atts.Clear();

                    if (detail.Destination_Directory is not null)
                    {
                        fullDirectory = detail.Destination_Directory;
                        string? destinationDirectoryModified;

                        //	Correct package for proper file separator
                        if (string.Equals(Path.DirectorySeparatorChar.ToString(), "/", StringComparison.Ordinal))
                        {
                            destinationDirectoryModified = fullDirectory!.Replace(fileseperator2, fileseperator1);
                        }
                        else
                        {
                            destinationDirectoryModified = fullDirectory!.Replace(fileseperator2, fileseperator1);
                        }

                        CreateDistributeFile(
                            detail.FileName,
                            detail.Target_Directory,
                            detail.ReleaseNo,
                            destinationDirectoryModified,
                            packOutDocument);
                    }

                    if (detail.FileName is not null)
                    {
                        StartElement(packageDocument, "", "", "file", atts);
                        Characters(packageDocument, ("File: " + detail.FileName).ToCharArray(), 0,
                            ("File: " + detail.FileName).Length);
                        EndElement(packageDocument, "", "", "file");
                    }

                    StartElement(packageDocument, "", "", "filedirectory", atts);
                    Characters(packageDocument,
                        ("Directory: " + detail.Target_Directory).ToCharArray(),
                        0,
                        ("Directory: " + detail.Target_Directory).Length);
                    EndElement(packageDocument, "", "", "filedirectory");

                    StartElement(packageDocument, "", "", "filenotes", atts);
                    Characters(packageDocument,
                        ("Notes: " + detail.Description).ToCharArray(),
                        0,
                        ("Notes: " + detail.Description).Length);
                    EndElement(packageDocument, "", "", "filenotes");
                }
            }

            //	Remove Entity Type from context
            GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID);
            atts.Clear();
            EndElement(packOutDocument, "", "", "adempiereAD");
            packOutDocument.WriteEndDocument();
            EndElement(packageDocument, "", "", "adempiereDocument");
            packageDocument.WriteEndDocument();
            //m_Exp.setProcessed(true);
            //m_Exp.saveEx();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
            throw;
        }
        finally
        {
            // Close the writers and the streams they wrap - teo_sarca [ 1704762 ]
            packageDocument?.Dispose();
            packOutDocument?.Dispose();
            packageDocStream?.Dispose();
            packOutDocStream?.Dispose();
        }

        //	create compressed packages
        //	set the files
        var srcFolder = new DirectoryInfo(packagedir!);
        var destZipFile = new FileInfo(packagename + ".zip");
        var destTarFile = new FileInfo(packagename + ".tar");
        var destGZipFile = new FileInfo(packagename + ".tar.gz");

        //	delete the old packages if necessary
        destZipFile.Delete();
        destTarFile.Delete();
        destGZipFile.Delete();

        //	create the compressed packages
        CreateZipFile.ZipFolder(srcFolder, destZipFile, includesdir!);
        CreateZipFile.TarFolder(srcFolder, destTarFile, includesdir!);
        CreateZipFile.GzipFile(destTarFile, destGZipFile);

        if (string.Equals(ProcessInfo.INTERFACE_TYPE_ZK, GetProcessInfo().GetInterfaceType(), StringComparison.Ordinal))
        {
            //	Java forces a browser download through the ZK class org.zkoss.zul.Filedownload here. Neither the ZK
            //	client nor ProcessUtil (its class-loader fallback) is ported, and no server-side counterpart exists, so
            //	this branch is omitted (see the type remarks). The archive has been written above.
        }

        //	Clean .tar file up
        destTarFile.Delete();

        return "Finish Process";
    }

    /// <summary>Copy the context and add the transaction/process entries used by the handlers.</summary>
    private void InitContext()
    {
        var tmp = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (GetCtx() is not null)
        {
            foreach (var entry in GetCtx())
            {
                tmp[entry.Key] = entry.Value;
            }
        }

        tmp["TrxName"] = Get_TrxName();
        tmp["PackOutProcess"] = this;
        localContext = tmp;
    }

    /// <summary>Copy a source file into the package.</summary>
    /// <param name="sourceName">Source file.</param>
    /// <param name="copyName">Destination file.</param>
    private void CopyCode(string sourceName, string copyName) => CopyFile(sourceName, copyName);

    /// <summary>Create a menu element.</summary>
    /// <param name="adMenuId">AD_Menu_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateMenu(int adMenuId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Menu_ID", adMenuId);
        menuHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Menu_ID");
    }

    /// <summary>Create a print format element.</summary>
    /// <param name="printFormatId">AD_PrintFormat_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreatePrintFormat(int printFormatId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_PrintFormat_ID, printFormatId);
        printFormatHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_PrintFormat_ID);
    }

    /// <summary>Create a message element.</summary>
    /// <param name="adMessageId">AD_Message_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateMessage(int adMessageId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Message_ID, adMessageId);
        messageHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Message_ID);
    }

    /// <summary>Create a dynamic validation rule element.</summary>
    /// <param name="valRuleId">AD_Val_Rule_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateDynamicRuleValidation(int valRuleId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Val_Rule_ID, valRuleId);
        dynValRuleHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Val_Rule_ID);
    }

    /// <summary>Create a workflow element.</summary>
    /// <param name="adWorkflowId">AD_Workflow_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateWorkflow(int adWorkflowId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Workflow_ID, adWorkflowId);
        workflowHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Workflow_ID);
    }

    /// <summary>Create a distribute-file element.</summary>
    /// <param name="fileName">File name (Java allows <see langword="null"/>).</param>
    /// <param name="sourceDirectory">Source directory (Java allows <see langword="null"/>).</param>
    /// <param name="releaseNo">Release number (Java allows <see langword="null"/>).</param>
    /// <param name="targetDirectory">Target directory (Java allows <see langword="null"/>).</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateDistributeFile(string? fileName, string? sourceDirectory, string? releaseNo,
        string? targetDirectory, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_FileName, fileName);
        SetContext(GetCtx(), "Source_Directory", sourceDirectory);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo, releaseNo);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_Target_Directory, targetDirectory);
        distFileHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_FileName);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_Target_Directory);
        GetCtx().Remove("Source_Directory");
    }

    /// <summary>Create a form element.</summary>
    /// <param name="adFormId">AD_Form_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateForm(int adFormId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Form_ID", adFormId);
        formHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Form_ID");
    }

    /// <summary>Create a task element.</summary>
    /// <param name="adTaskId">AD_Task_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateTask(int adTaskId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Task_ID", adTaskId);
        taskHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Task_ID");
    }

    /// <summary>Create a process element.</summary>
    /// <param name="processId">AD_Process_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateProcess(int processId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Process_ID", processId);
        processHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Process_ID");
    }

    /// <summary>Create a window element.</summary>
    /// <param name="adWindowId">AD_Window_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateWindow(int adWindowId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Window_ID", adWindowId);
        windowHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Window_ID");
    }

    /// <summary>Create a view element.</summary>
    /// <param name="adViewId">AD_View_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateView(int adViewId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_View_ID", adViewId);
        viewHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_View_ID");
    }

    /// <summary>Create a browse element.</summary>
    /// <param name="adBrowseId">AD_Browse_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateBrowse(int adBrowseId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), "AD_Browse_ID", adBrowseId);
        browseHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove("AD_Browse_ID");
    }

    /// <summary>Create a data element.</summary>
    /// <param name="tableId">AD_Table_ID.</param>
    /// <param name="sql">SQL statement (Java allows <see langword="null"/>).</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateData(int tableId, string? sql, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID, tableId);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement, sql);
        dataHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement);
    }

    /// <summary>Create a report view element.</summary>
    /// <param name="reportviewId">AD_ReportView_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateReportview(int reportviewId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_ReportView_ID, reportviewId);
        reportViewHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_ReportView_ID);
    }

    /// <summary>Create a SQL statement element.</summary>
    /// <param name="sqlStatement">SQL statement (Java allows <see langword="null"/>).</param>
    /// <param name="dbType">Database type (Java allows <see langword="null"/>).</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateSQL(string? sqlStatement, string? dbType, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement, sqlStatement);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_DBType, dbType);
        sqlHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_SQLStatement);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_DBType);
    }

    /// <summary>Create a code snippet element.</summary>
    /// <param name="fileDir">File directory (Java allows <see langword="null"/>).</param>
    /// <param name="fileName">File name (Java allows <see langword="null"/>).</param>
    /// <param name="oldCode">Old code (Java allows <see langword="null"/>).</param>
    /// <param name="newCode">New code (Java allows <see langword="null"/>).</param>
    /// <param name="releaseNo">Release number (Java allows <see langword="null"/>).</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateSnipit(string? fileDir, string? fileName, string? oldCode, string? newCode, string? releaseNo,
        XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_File_Directory, fileDir);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_FileName, fileName);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_Old, oldCode);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_New, newCode);
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo, releaseNo);
        codeHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_File_Directory);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_FileName);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_Old);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Package_Code_New);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_ReleaseNo);
    }

    /// <summary>Create a role element.</summary>
    /// <param name="roleId">AD_Role_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateRoles(int roleId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Role_ID, roleId);
        roleHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Role_ID);
    }

    /// <summary>Create a reference element.</summary>
    /// <param name="referenceId">AD_Reference_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateReference(int referenceId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Reference.COLUMNNAME_AD_Reference_ID, referenceId);
        referenceHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Reference.COLUMNNAME_AD_Reference_ID);
    }

    /// <summary>Create an import format element.</summary>
    /// <param name="importId">AD_ImpFormat_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateImpFormat(int importId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_ImpFormat_ID, importId);
        impFormtHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_ImpFormat_ID);
    }

    /// <summary>Create a table element.</summary>
    /// <param name="tableId">AD_Table_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateTable(int tableId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID, tableId);
        tableHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_Table_ID);
    }

    /// <summary>Create an AD element.</summary>
    /// <param name="elementId">AD_Element_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateAdElement(int elementId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Element.COLUMNNAME_AD_Element_ID, elementId);
        adElementHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Element.COLUMNNAME_AD_Element_ID);
    }

    /// <summary>Create the translations of a table record.</summary>
    /// <param name="parentTableName">Parent table name.</param>
    /// <param name="parentId">Parent record id.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateTranslations(string parentTableName, int parentId, XmlWriter packOutDocument)
        => genericPOHandler.CreateTranslation(GetCtx(), packOutDocument,
            MTable.Get(GetCtx(), parentTableName)!.GetPO(parentId, Get_TrxName())!);

    /// <summary>Get the generic PO handler.</summary>
    /// <returns>The generic PO handler.</returns>
    public GenericPOHandler GetGenericPOHandler() => genericPOHandler;

    /// <summary>Create a model validator element.</summary>
    /// <param name="modelValidatorId">AD_ModelValidator_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateModelValidator(int modelValidatorId, XmlWriter packOutDocument)
        => CreateGenericPO(packOutDocument, I_AD_ModelValidator.Table_ID, modelValidatorId);

    /// <summary>Create an entity type element.</summary>
    /// <param name="adEntityTypeId">AD_EntityType_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateEntityType(int adEntityTypeId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID, adEntityTypeId);
        entitytypeHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID);
    }

    /// <summary>Create a window customization element.</summary>
    /// <param name="windowCustomizationId">AD_WindowCustom_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateWindowCustomization(int windowCustomizationId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), I_AD_WindowCustom.COLUMNNAME_AD_WindowCustom_ID, windowCustomizationId);
        windowCustomizationHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(I_AD_WindowCustom.COLUMNNAME_AD_WindowCustom_ID);
    }

    /// <summary>Create a process customization element.</summary>
    /// <param name="processCustomizationId">AD_ProcessCustom_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateProcessCustomization(int processCustomizationId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), I_AD_ProcessCustom.COLUMNNAME_AD_ProcessCustom_ID, processCustomizationId);
        processCustomizationHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(I_AD_ProcessCustom.COLUMNNAME_AD_ProcessCustom_ID);
    }

    /// <summary>Create a browse customization element.</summary>
    /// <param name="browseCustomizationId">AD_BrowseCustom_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateBrowseCustomization(int browseCustomizationId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), I_AD_BrowseCustom.COLUMNNAME_AD_BrowseCustom_ID, browseCustomizationId);
        browseCustomizationHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(I_AD_BrowseCustom.COLUMNNAME_AD_BrowseCustom_ID);
    }

    /// <summary>Create an ASP module element.</summary>
    /// <param name="aspModuleId">ASP_Module_ID.</param>
    /// <param name="packOutDocument">Output writer.</param>
    public void CreateASPModule(int aspModuleId, XmlWriter packOutDocument)
    {
        SetContext(GetCtx(), I_ASP_Module.COLUMNNAME_ASP_Module_ID, aspModuleId);
        aspModuleHandler.Create(GetCtx(), packOutDocument);
        GetCtx().Remove(I_ASP_Module.COLUMNNAME_ASP_Module_ID);
    }

    /// <summary>Create a generic PO element including its parents.</summary>
    /// <param name="packOutDocument">Output writer.</param>
    /// <param name="entity">Entity to export.</param>
    /// <param name="includeParents">Whether the referenced parents are exported.</param>
    /// <param name="excludedParentList">Parent tables that must not be exported.</param>
    public void CreateGenericPO(XmlWriter packOutDocument, PO entity, bool includeParents,
        List<string>? excludedParentList)
        => genericPOHandler.Create(GetCtx(), packOutDocument, entity, includeParents, excludedParentList);

    /// <summary>Create a generic PO element without parents.</summary>
    /// <param name="packOutDocument">Output writer.</param>
    /// <param name="entity">Entity to export.</param>
    public void CreateGenericPO(XmlWriter packOutDocument, PO entity)
        => CreateGenericPO(packOutDocument, entity, false, null);

    /// <summary>Create a generic PO element.</summary>
    /// <param name="packOutDocument">Output writer.</param>
    /// <param name="tableId">Table id.</param>
    /// <param name="recordId">Record id.</param>
    /// <param name="includeParents">Whether the referenced parents are exported.</param>
    /// <param name="excludedParentList">Parent tables that must not be exported.</param>
    public void CreateGenericPO(XmlWriter packOutDocument, int tableId, int recordId, bool includeParents,
        List<string>? excludedParentList)
    {
        SetContext(GetCtx(), GenericPOHandler.TABLE_ID_TAG, tableId);
        SetContext(GetCtx(), GenericPOHandler.RECORD_ID_TAG, recordId);
        genericPOHandler.Create(GetCtx(), packOutDocument, null, includeParents, excludedParentList);
        GetCtx().Remove(GenericPOHandler.TABLE_ID_TAG);
        GetCtx().Remove(GenericPOHandler.RECORD_ID_TAG);
    }

    /// <summary>Create a generic PO element without parents.</summary>
    /// <param name="packOutDocument">Output writer.</param>
    /// <param name="tableId">Table id.</param>
    /// <param name="recordId">Record id.</param>
    public void CreateGenericPO(XmlWriter packOutDocument, int tableId, int recordId)
        => CreateGenericPO(packOutDocument, tableId, recordId, false, null);

    /// <summary>Copy a file byte by byte.</summary>
    /// <param name="sourceName">Source file.</param>
    /// <param name="copyName">Destination file.</param>
    public void CopyFile(string sourceName, string copyName)
    {
        Stream? source = null;	// Stream for reading from the source file.
        Stream? copy = null;	// Stream for writing the copy.
        var force = true;	// This is set to true if the "-f" option is specified on the command line.
        var byteCount = 0;	// Number of bytes copied from the source file.
        try
        {
            source = new FileStream(sourceName, FileMode.Open, FileAccess.Read);
            var file = new FileInfo(copyName);
            if (file.Exists && !force)
            {
                Console.WriteLine(
                    "Output file exists.  Use the -f option to replace it.");
                return;
            }

            copy = new FileStream(copyName, FileMode.Create, FileAccess.Write);
            while (true)
            {
                var data = source.ReadByte();
                if (data < 0)
                {
                    break;
                }

                copy.WriteByte((byte)data);
                byteCount++;
            }

            Console.WriteLine("Successfully copied " + byteCount + " bytes.");
        }
        catch (Exception e)
        {
            Console.WriteLine("Error occurred while copying.  " + byteCount + " bytes copied.");
            Console.WriteLine(e.ToString());
        }
        finally
        {
            try
            {
                source?.Dispose();
                copy?.Dispose();
            }
            catch (IOException)
            {
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>Java returns the local context once the export started (BR [1019]).</remarks>
    public override IDictionary<string, object?> GetCtx() => localContext ?? base.GetCtx();

    /// <summary>Set the local context (BR [1019]).</summary>
    /// <param name="localContext">Context to use instead of the process context.</param>
    public void SetLocalContext(IDictionary<string, object?>? localContext) => this.localContext = localContext;

    /// <summary>Write a processing value to the context (Java's <c>Env.setContext</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="key">Context key.</param>
    /// <param name="value">Context value.</param>
    private static void SetContext(IDictionary<string, object?> ctx, string key, int value)
        => ctx[key] = value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Write a processing value to the context (Java's <c>Env.setContext</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="key">Context key.</param>
    /// <param name="value">Context value.</param>
    private static void SetContext(IDictionary<string, object?> ctx, string key, string? value)
        => ctx[key] = value;

    /// <summary>Write an element together with its attributes.</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="uri">Namespace.</param>
    /// <param name="localName">Simple name.</param>
    /// <param name="name">Qualified name.</param>
    /// <param name="atts">Attributes.</param>
    private static void StartElement(XmlWriter document, string uri, string localName, string name,
        Dictionary<string, string> atts)
    {
        document.WriteStartElement(name);
        foreach (var attribute in atts)
        {
            document.WriteAttributeString(attribute.Key, attribute.Value);
        }
    }

    /// <summary>Close the current element.</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="uri">Namespace (unused; Java passes it to the SAX handler).</param>
    /// <param name="localName">Simple name (unused; Java passes it to the SAX handler).</param>
    /// <param name="name">Qualified name (unused; the writer keeps the open element).</param>
    private static void EndElement(XmlWriter document, string uri, string localName, string name)
        => document.WriteEndElement();

    /// <summary>Write character content.</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="chars">Characters.</param>
    /// <param name="start">Start offset.</param>
    /// <param name="length">Number of characters.</param>
    private static void Characters(XmlWriter document, char[] chars, int start, int length)
        => document.WriteString(new string(chars, start, length));

    /// <summary>Add an attribute to the attribute bag (Java's <c>AttributesImpl.addAttribute</c>).</summary>
    /// <param name="atts">Attribute bag.</param>
    /// <param name="uri">Namespace (unused; Java's SAX handler takes it).</param>
    /// <param name="localName">Simple name (unused; Java's SAX handler takes it).</param>
    /// <param name="qName">Qualified name.</param>
    /// <param name="type">Attribute type (unused; Java's SAX handler takes it).</param>
    /// <param name="value">Attribute value; <see langword="null"/> is written as an empty string.</param>
    private static void AddAttribute(Dictionary<string, string> atts, string uri, string localName, string qName,
        string type, string? value)
        => atts[qName] = value ?? "";

    /// <summary>Transformer settings equivalent to the Java serializer properties (UTF-8, indentation of 4).</summary>
    /// <param name="encoding">Output encoding.</param>
    /// <returns>The writer settings.</returns>
    private static XmlWriterSettings CreateTransformerSettings(Encoding encoding) => new()
    {
        Encoding = encoding,
        Indent = true,
        IndentChars = "    ",	//	Java: tf.setAttribute("indent-number", Integer.valueOf(4))
        NewLineHandling = NewLineHandling.None,
    };

    /// <summary>Render a timestamp like <c>java.sql.Timestamp.toString()</c>.</summary>
    /// <param name="value">Timestamp.</param>
    /// <returns>The formatted value.</returns>
    private static string ToTimestampString(DateTime? value)
        => value is { } timestamp
            ? timestamp.ToString("yyyy-MM-dd HH:mm:ss.fffffff", CultureInfo.InvariantCulture)
            : "";
}
