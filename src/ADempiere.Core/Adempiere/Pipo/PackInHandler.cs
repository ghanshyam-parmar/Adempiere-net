using System.Globalization;
using System.Text;
using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Pipo.Handler;
using Compiere.Model;
using Compiere.Model.Wf;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// SAX handler that reads a 2pack XML file, maintains the package import log and delegates every element to the
/// registered element handler (the generic handler for <c>GenericPO_*</c> elements).
/// Port of <c>org.adempiere.pipo.PackInHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>org.xml.sax.helpers.DefaultHandler</c> has no port (the SAX parser itself is replaced by
/// <see cref="System.Xml"/>). The two callbacks keep the Java names and parameter lists, with the attribute view
/// passed as a <see cref="XmlElement"/> instead of <c>org.xml.sax.Attributes</c>; the (not yet ported) <c>PackIn</c>
/// process reads the file with an <see cref="XmlReader"/> loop and calls <see cref="StartElement"/> /
/// <see cref="EndElement"/> with the element's <c>Name</c>/<c>LocalName</c>/<c>NamespaceURI</c> and the element itself.
/// </item>
/// <item><c>javax.xml.transform.sax.TransformerHandler</c> (import log) → <see cref="XmlWriter"/>, created over the
/// log file stream with the same output properties (indentation, ISO-8859-1). .NET spells ISO-8859-1
/// <see cref="Encoding.Latin1"/>, and .NET has no <c>SAXTransformerFactory</c>/<c>XMLUtils.setDefaultFeatures</c>
/// equivalent, so that factory configuration call is dropped.</item>
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>java.util.Stack</c> →
/// <see cref="Stack{T}"/>; <c>ArrayList</c> → <see cref="List{T}"/>; <c>SimpleDateFormat</c> →
/// <see cref="DateTime.ToString(string, IFormatProvider)"/> with the same patterns (the RFC-822 <c>Z</c> suffix of
/// <c>yyMMddHHmmssZ</c> is formatted by <see cref="ToRfc822Offset"/>).</item>
/// <item><c>java.sql.Connection/DatabaseMetaData/PreparedStatement/ResultSet</c> DDL handling in
/// <see cref="CreateImp_Sum_table"/>: the table-existence probe becomes a <c>SELECT COUNT(*)</c> that fails when the
/// table is absent (the port's <see cref="DB"/> exposes no database metadata through its connection wrapper), the
/// Oracle DDL text is kept verbatim, and the statements run through <see cref="DB.ExecuteUpdate(string, IReadOnlyList{object?}?, string?, int)"/>.
/// <c>MSequence.createTableSequence</c> is not ported (the port's <see cref="MSequence"/> only has
/// <c>GetNextID</c>, see its remarks), so its call is logged and skipped.</item>
/// <item><c>log.isLoggable(Level.INFO)</c> has no <see cref="CLogger"/> counterpart; the level check is dropped and the
/// message is logged directly (same output, no guard).</item>
/// <item><c>MColumn.syncDatabase()</c> is not ported (its DDL/synchronisation helpers are explicitly deferred in the
/// port's <see cref="MColumn"/>), so the column synchronisation step is logged as skipped.</item>
/// <item><c>Arrays.asList(...)</c> + <c>Optional&lt;MWFNode&gt;</c> → <see cref="MWorkflow.GetNodes(bool,int)"/> and a
/// <see langword="null"/> check; <c>MWFNode.getUUID()</c> → <see cref="PO.Get_UUID"/>.</item>
/// <item><c>AttributeFiller.getUUIDAttribute</c> is used through the local <see cref="GetUUIDAttribute"/> wrapper;
/// <c>e.attributes.getValue(0)</c> (Java's first-attribute value used in log messages) is reproduced by
/// <see cref="GetAttributeValue"/>.</item>
/// </list>
/// The companion types are ported alongside this handler: <see cref="PackIn"/> (its static configuration fields and the
/// process instance kept in the context as <c>PackInProcess</c>), <see cref="Element"/>, <see cref="ElementHandler"/>
/// and <see cref="PackinCustomHandler"/> (the handler registry that dispatches the elements).
/// </remarks>
public class PackInHandler
{
    /// <summary>Set this if you want to update the Dictionary.</summary>
    private bool updateMode = true;

    private string? packageDirectory;
    private string databaseType = "Oracle";
    private bool synchronizeColumns = true;
    private int clientId;
    private int AD_Package_Imp_ID;
    private int AD_Package_Imp_Inst_ID;
    private readonly CLogger log = CLogger.GetCLogger(typeof(PackInHandler));
    private Stream? fw_document;
    private XmlWriter? logDocument;
    private int Start_Doc;
    private string? logDate;
    private string PK_Status = "Installing";
    // transaction name
    private string? trxName;
    private IDictionary<string, object?>? context;

    private readonly List<Element> workflow = [];
    private readonly List<DeferEntry> defer = [];
    private readonly Stack<Element> stack = new();
    private readonly List<Element> columns = [];
    private PackIn? packIn;

    /// <summary>Constructor (Java touches the handler registry here).</summary>
    public PackInHandler()
    {
        PackinCustomHandler.GetInstance();
    }

    /// <summary>Open the package log and read the package configuration.</summary>
    private void Init()
    {
        if (packIn is null)
        {
            packIn = new PackIn();
        }

        packageDirectory = PackIn.packageDirectory;
        updateMode = PackIn.updateMode;
        databaseType = PackIn.database;
        synchronizeColumns = PackIn.isRequiresSync;

        var today = DateTime.Now;
        var fileDate = today.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture) + ToRfc822Offset(today);
        logDate = today.ToString("MM/dd/yy HH:mm:ss", CultureInfo.InvariantCulture);

        var fileDocument = packageDirectory + Path.DirectorySeparatorChar + "doc" + Path.DirectorySeparatorChar
                           + "Importlog_" + fileDate + ".xml";
        log.Info("file_document=" + fileDocument);
        try
        {
            fw_document = new FileStream(fileDocument, FileMode.Create, FileAccess.Write);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            log.Warning("Failed to create log file:" + e);
        }

        if (fw_document is not null)
        {
            var settings = new XmlWriterSettings
            {
                Encoding = Encoding.Latin1,	//	Java: OutputKeys.ENCODING "ISO-8859-1"
                Indent = true,
            };
            logDocument = XmlWriter.Create(fw_document, settings);
            logDocument.WriteStartDocument();
            logDocument.WriteProcessingInstruction("xml-stylesheet",
                "type=\"text/css\" href=\"adempiereDocument.css\"");
        }

        var tmp = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (context is not null)
        {
            foreach (var entry in context)
            {
                tmp[entry.Key] = entry.Value;
            }
        }
        else
        {
            foreach (var entry in Env.GetCtx())
            {
                tmp[entry.Key] = entry.Value;
            }
        }

        context = tmp;
        trxName ??= Trx.CreateTrxName("PackIn");

        clientId = Env.GetContextAsInt(context, "AD_Client_ID");

        Start_Doc = 1;
    }

    /// <summary>
    /// Receive notification of the start of an element.
    /// </summary>
    /// <param name="uri">Namespace.</param>
    /// <param name="localName">Simple name.</param>
    /// <param name="qName">Qualified name.</param>
    /// <param name="atts">Attributes of the element.</param>
    public void StartElement(string uri, string localName, string qName, XmlElement atts)
    {
        // Create the package log
        if (Start_Doc == 0)
        {
            Init();
        }

        //	Init() always leaves a context (Java reads the field the same way).
        var ctx = context!;

        // Check namespace.
        string elementValue;
        if (string.Equals(uri, "", StringComparison.Ordinal))
        {
            elementValue = qName;
        }
        else
        {
            elementValue = uri + localName;
        }

        // adempiereAD.
        if (elementValue == "adempiereAD")
        {
            log.Info("adempiereAD updateMode=" + updateMode);
            // Start package log
            //	Local copy of the field so the log writes below cannot see a null writer (Init opened it).
            var logDocument = this.logDocument!;
            logDocument.WriteStartElement("adempiereDocument");
            logDocument.WriteStartElement("header");
            var packageName = atts.GetAttribute("Name");
            logDocument.WriteString(packageName + " Install Log");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("H3");
            logDocument.WriteString("Package Name:");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("packagename4log");
            logDocument.WriteString(packageName);
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("H3");
            logDocument.WriteString("Version:");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("Version");
            logDocument.WriteString(atts.GetAttribute("Version"));
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("H3");
            logDocument.WriteString("Package Install Date:");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("installDate");
            logDocument.WriteString(logDate);
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("H3");
            logDocument.WriteString("Min. Compiere Version:");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("CompVer");
            logDocument.WriteString(atts.GetAttribute("CompVer"));
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("H3");
            logDocument.WriteString("Min. Database Date:");
            logDocument.WriteEndElement();
            logDocument.WriteStartElement("DataBase");
            logDocument.WriteString(atts.GetAttribute("DataBase"));
            logDocument.WriteEndElement();

            CreateImp_Sum_table("AD_Package_Imp_Backup");
            CreateImp_Sum_table("AD_Package_Imp");
            CreateImp_Sum_table("AD_Package_Imp_Inst");
            CreateImp_Sum_table("AD_Package_Imp_Detail");

            // Update Summary Package History Table
            var sql2 = "SELECT AD_PACKAGE_IMP_INST_ID FROM AD_PACKAGE_IMP_INST WHERE NAME ="
                       + "'" + atts.GetAttribute("Name")
                       + "' AND PK_VERSION ='" + atts.GetAttribute("Version") + "'";
            var PK_preInstalled = DB.GetSQLValue(trxName, sql2);

            AD_Package_Imp_ID = DB.GetNextID(Env.GetAD_Client_ID(ctx), "AD_Package_Imp", null);

            var sqlB = new StringBuilder("INSERT INTO AD_Package_Imp")
                .Append("(AD_Client_ID, AD_Org_ID, CreatedBy, UpdatedBy, ")
                .Append("AD_PACKAGE_IMP_ID, RELEASENO, PK_VERSION, VERSION ")
                .Append(", DESCRIPTION, NAME, CREATOR")
                .Append(", CREATORCONTACT, CREATEDDATE,UPDATEDDATE,PK_STATUS)")
                .Append("VALUES(")
                .Append(' ').Append(Env.GetAD_Client_ID(ctx))
                .Append(", ").Append(Env.GetAD_Org_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(Env.GetAD_User_ID(ctx))
                .Append(", ").Append(AD_Package_Imp_ID)
                .Append(", '").Append(atts.GetAttribute("CompVer"))
                .Append("', '").Append(atts.GetAttribute("Version"))
                .Append("', '").Append(atts.GetAttribute("DataBase"))
                .Append("', '").Append(atts.GetAttribute("Description").Replace("'", "''", StringComparison.Ordinal))
                .Append("', '").Append(atts.GetAttribute("Name"))
                .Append("', '").Append(atts.GetAttribute("creator"))
                .Append("', '").Append(atts.GetAttribute("creatorcontact"))
                .Append("', '").Append(atts.GetAttribute("createddate"))
                .Append("', '").Append(atts.GetAttribute("updateddate"))
                .Append("', '").Append(PK_Status)
                .Append("')");
            Env.GetAD_User_ID(ctx);
            var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: trxName);
            if (no == -1)
            {
                log.Info("Insert to Package import failed");
            }

            if (PK_preInstalled == -1)
            {
                AD_Package_Imp_Inst_ID = DB.GetNextID(Env.GetAD_Client_ID(ctx), "AD_Package_Imp_Inst", null);

                // Insert Package into package install log
                sqlB = new StringBuilder("INSERT INTO AD_Package_Imp_Inst")
                    .Append("(AD_Client_ID, AD_Org_ID, CreatedBy, UpdatedBy, ")
                    .Append("AD_PACKAGE_IMP_INST_ID, RELEASENO, PK_VERSION, VERSION ")
                    .Append(", DESCRIPTION, NAME, CREATOR")
                    .Append(", CREATORCONTACT, CREATEDDATE,UPDATEDDATE,PK_STATUS)")
                    .Append("VALUES(")
                    .Append(' ').Append(Env.GetAD_Client_ID(ctx))
                    .Append(", ").Append(Env.GetAD_Org_ID(ctx))
                    .Append(", ").Append(Env.GetAD_User_ID(ctx))
                    .Append(", ").Append(Env.GetAD_User_ID(ctx))
                    .Append(", ").Append(AD_Package_Imp_Inst_ID)
                    .Append(", '").Append(atts.GetAttribute("CompVer"))
                    .Append("', '").Append(atts.GetAttribute("Version"))
                    .Append("', '").Append(atts.GetAttribute("DataBase"))
                    .Append("', '")
                    .Append(atts.GetAttribute("Description").Replace("'", "''", StringComparison.Ordinal))
                    .Append("', '").Append(atts.GetAttribute("Name"))
                    .Append("', '").Append(atts.GetAttribute("creator"))
                    .Append("', '").Append(atts.GetAttribute("creatorcontact"))
                    .Append("', '").Append(atts.GetAttribute("createddate"))
                    .Append("', '").Append(atts.GetAttribute("updateddate"))
                    .Append("', '").Append(PK_Status)
                    .Append("')");

                Env.GetAD_User_ID(ctx);
                no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: trxName);
                if (no == -1)
                {
                    log.Info("Insert to Package List import failed");
                }
            }
            else
            {
                // Update package list with package status
                AD_Package_Imp_Inst_ID = PK_preInstalled;
                sqlB = new StringBuilder("UPDATE AD_Package_Imp_Inst "
                                         + "SET PK_Status = '" + PK_Status
                                         + "' WHERE AD_Package_Imp_Inst_ID = " + AD_Package_Imp_Inst_ID);
                no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: trxName);
                if (no == -1)
                {
                    log.Info("Update to package summary failed");
                }
            }

            ctx["AD_Package_Imp_ID"] = AD_Package_Imp_ID;
            ctx["UpdateMode"] = updateMode;
            ctx["TrxName"] = trxName;
            ctx["SynchronizeColumns"] = synchronizeColumns;
            ctx["PackageDirectory"] = packageDirectory;
            ctx["LogDocument"] = logDocument;
            ctx["PackInProcess"] = packIn;
        }

        //	Java copies the parsed attributes into its Element; the port keeps a copy of the DOM element.
        var e = new Element(uri, localName, qName, (XmlElement)atts.CloneNode(true));
        if (stack.Count > 0)
        {
            e.Parent = stack.Peek();
        }

        stack.Push(e);
        if (elementValue.StartsWith(GenericPOHandler.TAG_Name + "_" + I_AD_Workflow.Table_Name,
                StringComparison.Ordinal))
        {
            workflow.Add(e);
        }

        if (elementValue == GenericPOHandler.Column_TAG_Name)
        {
            columns.Add(e);
        }

        //	for generic handler
        ElementHandler? handler = PackinCustomHandler.GetInstance().GetHandler(elementValue);
        if (handler is null
            && elementValue.StartsWith(GenericPOHandler.TAG_Name, StringComparison.Ordinal))
        {
            handler = new GenericPOHandler();
        }

        if (handler is not null)
        {
            handler.StartElement(ctx, e);
        }

        if (e.Defer)
        {
            defer.Add(new DeferEntry(e, true));
        }
    }

    /// <summary>
    /// Check if the package history table exists in the database; if not, create it.
    /// </summary>
    /// <param name="tablename">Table name.</param>
    public void CreateImp_Sum_table(string tablename)
    {
        // Check if table exists (Java: DatabaseMetaData.getTables, which is probed upper-case for Oracle and
        // lower-case for PostgreSQL; the port probes with a scalar select using the same case).
        var probeName = databaseType == "Oracle" ? tablename.ToUpperInvariant() : tablename.ToLowerInvariant();
        var tableFound = false;
        try
        {
            DB.GetSQLValueEx(trxName, "SELECT COUNT(*) FROM " + probeName);
            tableFound = true;
        }
        catch (Exception e)
        {
            log.Info("createImp_Sum_table:" + e);
        }

        if (tableFound)
        {
            log.Info("Table Found");
            return;
        }

        if (tablename == "AD_Package_Imp")
        {
            var sqlB = new StringBuilder("CREATE TABLE " + tablename.ToUpperInvariant() + "( ")
                .Append(tablename.ToUpperInvariant() + "_ID   NUMBER(10) NOT NULL, ")
                .Append("AD_CLIENT_ID NUMBER(10) NOT NULL, ")
                .Append("AD_ORG_ID  NUMBER(10) NOT NULL, ")
                .Append("ISACTIVE CHAR(1) DEFAULT 'Y' NOT NULL, ")
                .Append("CREATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("CREATEDBY NUMBER(10) NOT NULL, ")
                .Append("UPDATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("UPDATEDBY NUMBER(10) NOT NULL, ")
                .Append("NAME NVARCHAR2(60) NOT NULL, ")
                .Append("PK_STATUS NVARCHAR2(22), ")
                .Append("RELEASENO NVARCHAR2(20), ")
                .Append("PK_VERSION NVARCHAR2(20), ")
                .Append("VERSION NVARCHAR2(20), ")
                .Append("DESCRIPTION NVARCHAR2(1000) NOT NULL, ")
                .Append("EMAIL NVARCHAR2(60), ")
                .Append("PROCESSED CHAR(1) DEFAULT 'N', ")
                .Append("PROCESSING CHAR(1) DEFAULT 'N', ")
                .Append("CREATOR VARCHAR2(60 ), ")
                .Append("CREATORCONTACT VARCHAR2(255), ")
                .Append(" CREATEDDATE  VARCHAR2(25), ")
                .Append("UPDATEDDATE VARCHAR2(25), ")
                .Append("PRIMARY KEY( " + tablename.ToUpperInvariant() + "_ID)" + ")");
            try
            {
                DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName);
                //	Java: MSequence.createTableSequence(context, "AD_Package_Imp", trxName) - not ported (see remarks).
                log.Info("createImp_Sum_table: MSequence.createTableSequence is not ported; sequence not created");
            }
            catch (Exception e)
            {
                log.Info("createImp_Sum_table:" + e);
            }
        }

        if (tablename == "AD_Package_Imp_Inst")
        {
            var sqlB = new StringBuilder("CREATE TABLE " + tablename.ToUpperInvariant() + "( ")
                .Append(tablename.ToUpperInvariant() + "_ID   NUMBER(10) NOT NULL, ")
                .Append("AD_CLIENT_ID NUMBER(10) NOT NULL, ")
                .Append("AD_ORG_ID  NUMBER(10) NOT NULL, ")
                .Append("ISACTIVE CHAR(1) DEFAULT 'Y' NOT NULL, ")
                .Append("CREATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("CREATEDBY NUMBER(10) NOT NULL, ")
                .Append("UPDATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("UPDATEDBY NUMBER(10) NOT NULL, ")
                .Append("NAME NVARCHAR2(60) NOT NULL, ")
                .Append("PK_STATUS NVARCHAR2(22), ")
                .Append("RELEASENO NVARCHAR2(20), ")
                .Append("PK_VERSION NVARCHAR2(20), ")
                .Append("VERSION NVARCHAR2(20), ")
                .Append("DESCRIPTION NVARCHAR2(1000) NOT NULL, ")
                .Append("EMAIL NVARCHAR2(60), ")
                .Append("PROCESSED CHAR(1) DEFAULT 'N', ")
                .Append("PROCESSING CHAR(1) DEFAULT 'N', ")
                .Append("CREATOR VARCHAR2(60 ), ")
                .Append("CREATORCONTACT VARCHAR2(255), ")
                .Append(" CREATEDDATE  VARCHAR2(25), ")
                .Append("UPDATEDDATE VARCHAR2(25), ")
                .Append("PRIMARY KEY( " + tablename.ToUpperInvariant() + "_ID)" + ")");
            try
            {
                DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName);
                //	Java: MSequence.createTableSequence(context, "AD_Package_Imp_Inst", trxName) - not ported.
                log.Info("createImp_Sum_table: MSequence.createTableSequence is not ported; sequence not created");
            }
            catch (Exception e)
            {
                log.Info("createImp_Sum_table:" + e);
            }
        }

        if (tablename == "AD_Package_Imp_Detail")
        {
            var sqlB = new StringBuilder("CREATE TABLE " + tablename.ToUpperInvariant() + "( ")
                .Append(tablename.ToUpperInvariant() + "_ID   NUMBER(10) NOT NULL, ")
                .Append("AD_CLIENT_ID NUMBER(10) NOT NULL, ")
                .Append("AD_ORG_ID  NUMBER(10) NOT NULL, ")
                .Append("ISACTIVE CHAR(1) DEFAULT 'Y' NOT NULL, ")
                .Append("CREATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("CREATEDBY NUMBER(10) NOT NULL, ")
                .Append("UPDATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("UPDATEDBY NUMBER(10) NOT NULL, ")
                .Append("NAME NVARCHAR2(60), ")
                .Append("AD_PACKAGE_IMP_ID Number(10) NOT NULL, ")
                .Append("AD_ORIGINAL_ID Number(10) NOT NULL, ")
                .Append("AD_BACKUP_ID Number(10), ")
                .Append("ACTION NVARCHAR2(20), ")
                .Append("SUCCESS NVARCHAR2(20), ")
                .Append("TYPE NVARCHAR2(60), ")
                .Append("TABLENAME NVARCHAR2(60), ")
                .Append("AD_TABLE_ID NUMBER(10), ")
                .Append("UNINSTALL CHAR(1), ")
                .Append("PRIMARY KEY( " + tablename.ToUpperInvariant() + "_ID)" + ")");
            try
            {
                DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName);
                //	Java: MSequence.createTableSequence(context, "AD_Package_Imp_Detail", trxName) - not ported.
                log.Info("createImp_Sum_table: MSequence.createTableSequence is not ported; sequence not created");
            }
            catch (Exception e)
            {
                log.Info("createImp_Sum_table:" + e);
            }
        }

        if (tablename == "AD_Package_Imp_Backup")
        {
            var sqlB = new StringBuilder("CREATE TABLE " + tablename.ToUpperInvariant() + "( ")
                .Append(tablename.ToUpperInvariant() + "_ID NUMBER(10) NOT NULL, ")
                .Append("AD_CLIENT_ID NUMBER(10) NOT NULL, ")
                .Append("AD_ORG_ID  NUMBER(10) NOT NULL, ")
                .Append("ISACTIVE CHAR(1) DEFAULT 'Y' NOT NULL, ")
                .Append("CREATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("CREATEDBY NUMBER(10) NOT NULL, ")
                .Append("UPDATED DATE DEFAULT SYSDATE NOT NULL, ")
                .Append("UPDATEDBY NUMBER(10) NOT NULL, ")
                .Append("AD_PACKAGE_IMP_ID Number(10) NOT NULL, ")
                .Append("AD_PACKAGE_IMP_DETAIL_ID Number(10) NOT NULL, ")
                .Append("AD_TABLE_ID NUMBER(10), ")
                .Append("AD_COLUMN_ID NUMBER(10), ")
                .Append("AD_REFERENCE_ID NUMBER(10), ")
                .Append("AD_PACKAGE_IMP_BCK_DIR NVARCHAR2(255), ")
                .Append("AD_PACKAGE_IMP_ORG_DIR NVARCHAR2(255), ")
                .Append("COLVALUE NVARCHAR2(2000), ")
                .Append("UNINSTALL CHAR(1), ")
                .Append("PRIMARY KEY( " + tablename.ToUpperInvariant() + "_ID)" + ")");
            try
            {
                DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName);
                //	Java: MSequence.createTableSequence(context, "AD_Package_Imp_Backup", trxName) - not ported.
                log.Info("createImp_Sum_table: MSequence.createTableSequence is not ported; sequence not created");
            }
            catch (Exception e)
            {
                log.Info("createImp_Sum_table:" + e);
            }
        }
    }

    /// <summary>
    /// Receive notification of the end of an element.
    /// </summary>
    /// <param name="uri">Namespace.</param>
    /// <param name="localName">Simple name.</param>
    /// <param name="qName">Qualified name.</param>
    public void EndElement(string uri, string localName, string qName)
    {
        // Check namespace.
        string elementValue;
        if (string.Equals(uri, "", StringComparison.Ordinal))
        {
            elementValue = qName;
        }
        else
        {
            elementValue = uri + localName;
        }

        //	Init() ran for the first start element (Java reads the context field the same way).
        var ctx = context!;

        if (elementValue == "adempiereAD")
        {
            ProcessDeferElements();
            if (PK_Status != "Completed with errors")
            {
                PK_Status = "Completed successfully";
            }

            // Update package history log with package status
            var sqlB = new StringBuilder("UPDATE AD_Package_Imp "
                                         + "SET PK_Status = '" + PK_Status
                                         + "' WHERE AD_Package_Imp_ID = " + AD_Package_Imp_ID);
            var no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: trxName);
            if (no == -1)
            {
                log.Info("Update to package summary failed");
            }

            // Update package list with package status
            sqlB = new StringBuilder("UPDATE AD_Package_Imp_Inst "
                                     + "SET PK_Status = '" + PK_Status
                                     + "' WHERE AD_Package_Imp_Inst_ID = " + AD_Package_Imp_Inst_ID);
            no = DB.ExecuteUpdate(sqlB.ToString(), parameters: null, trxName: trxName);
            if (no == -1)
            {
                log.Info("Update to package list failed");
            }

            if (workflow.Count > 0)
            {
                foreach (var e in workflow)
                {
                    var atts = e.Attributes;
                    var workflowUuid = GetAttributeValue(atts, GetUUIDAttribute(I_AD_Workflow.Table_Name));
                    MWorkflow? workflowEntity = null;
                    var workflowId = IDFinder.GetIdFromUUID(Env.GetCtx(), I_AD_Workflow.Table_Name, workflowUuid,
                        clientId, trxName);
                    if (workflowId > 0)
                    {
                        workflowEntity = new MWorkflow(ctx, workflowId, trxName);
                        var workFlowNodeUuid = GetAttributeValue(atts,
                            GetUUIDAttribute(I_AD_Workflow.COLUMNNAME_AD_WF_Node_ID));
                        if (!global::Compiere.Util.Util.IsEmpty(workFlowNodeUuid))
                        {
                            var nodesList = workflowEntity.GetNodes(false, clientId);
                            var node = nodesList.FirstOrDefault(item =>
                                string.Equals(item.Get_UUID(), workFlowNodeUuid, StringComparison.Ordinal));
                            if (node is not null)
                            {
                                workflowEntity.AD_WF_Node_ID = node.AD_WF_Node_ID;
                                workflowEntity.SaveEx();
                            }
                        }
                    }
                }
            }

            //
            //	Columns
            if (Env.GetContext(ctx, "SynchronizeColumns") == "Y" && columns.Count > 0)
            {
                foreach (var e in columns)
                {
                    var atts = e.Attributes;
                    var columnUuid = GetAttributeValue(atts, GetUUIDAttribute(I_AD_Column.Table_Name));
                    var id = IDFinder.GetIdFromUUID(ctx, I_AD_Column.Table_Name, columnUuid, 0, trxName);
                    if (id > 0)
                    {
                        var column = new MColumn(ctx, id, trxName);
                        if (column.GetAD_Table_ID() > 0)
                        {
                            try
                            {
                                //	Java: column.syncDatabase() - MColumn's DDL/synchronisation is not ported (see remarks).
                                log.Warning("SyncDatabase skipped (MColumn.syncDatabase is not ported): "
                                            + e.GetElementValue());
                            }
                            catch (Exception ex)
                            {
                                log.Warning("SyncDatabase Error: " + e.GetElementValue() + " - " + ex.Message);
                            }
                        }
                    }
                }
            }

            var document = logDocument!;
            document.WriteEndElement();
            document.WriteEndDocument();
            document.Dispose();
            fw_document?.Dispose();

            //	reset
            PackinCustomHandler.GetInstance();
        }
        else
        {
            var e = stack.Pop();
            if (e.Defer)
            {
                defer.Add(new DeferEntry(e, false));
            }
            else
            {
                var handler = PackinCustomHandler.GetInstance().GetHandler(elementValue);
                if (handler is not null)
                {
                    handler.EndElement(ctx, e);
                }

                if (e.Defer || e.DeferEnd)
                {
                    defer.Add(new DeferEntry(e, false));
                }
                else if (!e.Skip)
                {
                    log.Info("Processed: " + e.GetElementValue() + " - " + GetAttributeValue(e.Attributes, 0));
                }
            }
        }
    }

    /// <summary>Reprocess the deferred elements until no dependency remains.</summary>
    private void ProcessDeferElements()
    {
        if (defer.Count == 0)
        {
            return;
        }

        var ctx = context!;

        do
        {
            var startSize = defer.Count;
            var tmp = new List<DeferEntry>(defer);
            defer.Clear();
            foreach (var d in tmp)
            {
                if (d.StartElement)
                {
                    d.Element.Defer = false;
                    d.Element.Unresolved = "";
                    d.Element.Pass++;
                }
                else
                {
                    if (d.Element.DeferEnd)
                    {
                        d.Element.DeferEnd = false;
                        d.Element.Unresolved = "";
                    }
                }

                log.Info("Processing Defer Element: " + d.Element.GetElementValue() + " - "
                         + GetAttributeValue(d.Element.Attributes, 0));
                var handler = PackinCustomHandler.GetInstance().GetHandler(d.Element.GetElementValue());
                if (handler is not null)
                {
                    if (d.StartElement)
                    {
                        handler.StartElement(ctx, d.Element);
                    }
                    else
                    {
                        handler.EndElement(ctx, d.Element);
                    }
                }

                if (d.Element.Defer)
                {
                    defer.Add(d);
                }
                else if (!d.StartElement)
                {
                    if (d.Element.DeferEnd)
                    {
                        defer.Add(d);
                    }
                    else
                    {
                        log.Info("Imported Defer Element: " + d.Element.GetElementValue() + " - "
                                 + GetAttributeValue(d.Element.Attributes, 0));
                    }
                }
            }

            var endSize = defer.Count;
            if (startSize == endSize)
            {
                break;
            }
        }
        while (defer.Count > 0);

        if (defer.Count > 0)
        {
            var count = 0;
            foreach (var d in defer)
            {
                if (!d.StartElement)
                {
                    count++;
                    log.Severe("Unresolved: " + d.Element.GetElementValue() + " - "
                               + GetAttributeValue(d.Element.Attributes, 0) + ", " + d.Element.Unresolved);
                }
            }

            throw new InvalidOperationException("Failed to resolve dependency for " + count + " elements.");
        }
    }

    /// <summary>Set the transaction name (globalqss - add support for trx in 3.1.2).</summary>
    /// <param name="trxName">Transaction name.</param>
    public void Set_TrxName(string? trxName) => this.trxName = trxName;

    /// <summary>Set the context (globalqss - add support for trx in 3.1.2).</summary>
    /// <param name="ctx">Context.</param>
    public void SetCtx(IDictionary<string, object?>? ctx) => context = ctx;

    /// <summary>Set the running import process.</summary>
    /// <param name="packIn">Process instance.</param>
    public void SetProcess(PackIn packIn) => this.packIn = packIn;

    /// <summary>Java's <c>AttributeFiller.getUUIDAttribute</c>.</summary>
    /// <param name="name">Column name.</param>
    /// <returns>The column name followed by <c>UUID</c>.</returns>
    private static string GetUUIDAttribute(string name) => AttributeFiller.GetUUIDAttribute(name);

    /// <summary>Java's <c>Attributes.getValue(int)</c> for the first attributes used in log messages.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="index">Attribute position.</param>
    /// <returns>The attribute value, or <see langword="null"/>.</returns>
    private static string? GetAttributeValue(XmlElement? element, int index)
        => element is not null && element.Attributes.Count > index ? element.Attributes[index]!.Value : null;

    /// <summary>Java's <c>Attributes.getValue(String)</c>.</summary>
    /// <param name="element">Element carrying the attributes.</param>
    /// <param name="name">Attribute name.</param>
    /// <returns>The attribute value, or <see langword="null"/> when the attribute is absent.</returns>
    private static string? GetAttributeValue(XmlElement? element, string name)
        => element is not null && element.HasAttribute(name) ? element.GetAttribute(name) : null;

    /// <summary>
    /// Format the local UTC offset like the RFC-822 <c>Z</c> pattern of <c>SimpleDateFormat</c> (e.g. <c>+0530</c>).
    /// </summary>
    /// <param name="value">Date/time.</param>
    /// <returns>The signed offset.</returns>
    private static string ToRfc822Offset(DateTime value)
    {
        var offset = TimeZoneInfo.Local.GetUtcOffset(value);
        var sign = offset < TimeSpan.Zero ? "-" : "+";
        return sign + offset.Duration().ToString(@"hhmm", CultureInfo.InvariantCulture);
    }

    /// <summary>A deferred element and whether it is waiting for its start or its end callback.</summary>
    private sealed class DeferEntry
    {
        /// <summary>Deferred element.</summary>
        internal Element Element { get; }

        /// <summary>Whether the entry waits for the start callback (otherwise for the end callback).</summary>
        internal bool StartElement { get; }

        /// <summary>Creates a deferred entry.</summary>
        /// <param name="e">Element.</param>
        /// <param name="startElement">Start or end callback flag.</param>
        internal DeferEntry(Element e, bool startElement)
        {
            Element = e;
            StartElement = startElement;
        }
    }
}
