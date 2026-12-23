using System.Text;
using Adempiere.Exceptions;
using Adempiere.Process;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Export Validator which is responsible to create XML document.
/// Line-for-line port of <c>org.adempiere.model.ExportModelValidator</c> (268 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// <b>General substitutions (house rules).</b> <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>; the generated
/// <c>get*</c>/<c>is*</c> accessors are the properties of the generated rows
/// (<c>IsValidateError</c>, <c>ReplicationType</c>, <c>AD_Table_ID</c>); the Java streams
/// (<c>.stream().forEach(...)</c>, <c>.filter(x -> x != null)</c>) are plain <c>foreach</c> loops over the same ported
/// lists, whose elements are non-nullable in C#.
/// </para>
/// <para>
/// <b><c>ModelValidator</c> interface adaptation.</b> Java's <c>ModelValidator</c> declares
/// <c>tableEventValidators</c>/<c>documentEventValidators</c> as <c>public static String[]</c> fields on the interface;
/// a C# interface cannot hold shared static data, so the ported <see cref="Compiere.Util.ModelValidator"/> exposes them as
/// instance properties and every implementing class must supply them. This class therefore declares the two standard
/// tables (same Java values, built from the ported <c>EVENTMODELVALIDATOR_*</c> constants) — the class inherits these
/// tables from the interface in Java, so restating them is the faithful C# expression of that inheritance, not an
/// addition. The ported <see cref="ModelValidationEngine"/> keeps its own private copies for firing events.
/// </para>
/// <para>
/// <b><c>initialize</c> (Java lines 107-120).</b> The Java parameter is typed <c>ModelValidationEngine</c>; the ported
/// interface declares it as <see cref="object"/> because the interface was written before the engine was ported (see its
/// remarks). The body casts the parameter back to <see cref="ModelValidationEngine"/>, so the field has the Java type and
/// the <c>addModelChange</c>/<c>addDocValidate</c> calls below compile against it. Any non-engine argument fails with an
/// <see cref="InvalidCastException"/> instead of a Java compile error — the only deviation.
/// </para>
/// <para>
/// <b><c>Y/N</c> columns.</b> Java's generated <c>isValidateError()</c> returns a boolean; in this port the column is the
/// generated Y/N string property, so the test is <c>replicationStrategy.IsValidateError == "Y"</c> (the port's Y/N rule,
/// the same form used by the ported model code).
/// </para>
/// <para>
/// <b><c>Env.setContext</c> (Java line 213).</b> The ported <see cref="Env"/> is a read-only context accessor with no
/// <c>SetContext</c>; the context value is written directly into the context dictionary, the substitution already used by
/// the ported <c>PackOut</c>/<c>MRelationType</c>/<c>DeveloperModeBL</c>.
/// </para>
/// <para>
/// <b>Reference-list constants.</b> The generator does not emit <c>X_AD_ReplicationTable</c>'s /
/// <c>X_AD_ReplicationDocument</c>'s <c>REPLICATIONTYPE_*</c> constants (both use <c>AD_Reference_ID=126</c>), so the
/// values Java compares are declared on this class with the Java names and values (<c>M</c>, <c>B</c>, <c>R</c>) — the
/// same substitution the ported <c>MChartDatasource</c>/<c>MMeasure</c> make for their absent reference-list constants.
/// </para>
/// <para>
/// <b>Absent dependencies.</b> None of the classes this validator calls is missing: the strategy/document/table models,
/// <see cref="MTable"/>, <see cref="ModelValidationEngine"/>, <see cref="MClient"/>, <see cref="PO"/> and
/// <see cref="ExportHelper"/> are all ported. <c>MReplicationStrategy.getByOrgAndRole</c> returns
/// <see cref="List{T}"/> of non-null strategies, so Java's explicit <c>!= null</c> filter has no C# counterpart and is
/// dropped (it can never fire).
/// </para>
/// <para><b>No Java member is omitted.</b> <c>serialVersionUID</c> does not exist in the Java source.</para>
/// </remarks>
public class ExportModelValidator : Compiere.Util.ModelValidator
{
    /// <summary>Context variable which says if replication is enabled.</summary>
    public const string CTX_IsReplicationEnabled = "#IsReplicationEnabled";

    /// <summary>Replication type: merge ("M"; Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Merge</c>).</summary>
    private const string REPLICATIONTYPE_Merge = "M";

    /// <summary>Replication type: broadcast ("B"; Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Broadcast</c>).</summary>
    private const string REPLICATIONTYPE_Broadcast = "B";

    /// <summary>Replication type: reference ("R"; Java <c>X_AD_ReplicationDocument.REPLICATIONTYPE_Reference</c>).</summary>
    private const string REPLICATIONTYPE_Reference = "R";

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ExportModelValidator));

    /// <summary>Client.</summary>
    private int clientId = -1;

    /// <summary>Organization.</summary>
    private int orgId = -1;

    /// <summary>Role.</summary>
    private int roleId = -1;

    /// <summary>User.</summary>
    private int userId = -1;

    /// <summary>Company.</summary>
    private MClient? client;

    /// <summary>ModelValidationEngine.</summary>
    private ModelValidationEngine? modelValidationEngine;

    /// <summary>
    /// Correlation between change-type constants and event-validator codes (Java <c>ModelValidator.tableEventValidators</c>).
    /// </summary>
    /// <remarks>
    /// Interface adaptation: Java inherits this static table from the interface; the ported interface requires it as an
    /// instance property, so the implementing class supplies the same values. See the type remarks.
    /// </remarks>
    public string[] TableEventValidators { get; } =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeNew, // TYPE_BEFORE_NEW = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeChange, // TYPE_BEFORE_CHANGE = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDelete, // TYPE_BEFORE_DELETE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNew, // TYPE_AFTER_NEW = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChange, // TYPE_AFTER_CHANGE = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterDelete, // TYPE_AFTER_DELETE = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterNewReplication, // TYPE_AFTER_NEW_REPLICATION = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableAfterChangeReplication, // TYPE_AFTER_CHANGE_REPLICATION = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_TableBeforeDeleteReplication, // TYPE_BEFORE_DELETE_REPLICATION = 9
    ];

    /// <summary>
    /// Correlation between document-timing constants and event-validator codes (Java
    /// <c>ModelValidator.documentEventValidators</c>).
    /// </summary>
    /// <remarks>
    /// Interface adaptation as for <see cref="TableEventValidators"/>. Java's entry for <c>TIMING_PREPAREPOST = 17</c> is
    /// commented out there too, so the table ends at index 16.
    /// </remarks>
    public string[] DocumentEventValidators { get; } =
    [
        "", // 0
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePrepare, // TIMING_BEFORE_PREPARE = 1
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeVoid, // TIMING_BEFORE_VOID = 2
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeClose, // TIMING_BEFORE_CLOSE = 3
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReactivate, // TIMING_BEFORE_REACTIVATE = 4
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseCorrect, // TIMING_BEFORE_REVERSECORRECT = 5
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeReverseAccrual, // TIMING_BEFORE_REVERSEACCRUAL = 6
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforeComplete, // TIMING_BEFORE_COMPLETE = 7
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPrepare, // TIMING_AFTER_PREPARE = 8
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterComplete, // TIMING_AFTER_COMPLETE = 9
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterVoid, // TIMING_AFTER_VOID = 10
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterClose, // TIMING_AFTER_CLOSE = 11
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReactivate, // TIMING_AFTER_REACTIVATE = 12
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseCorrect, // TIMING_AFTER_REVERSECORRECT = 13
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterReverseAccrual, // TIMING_AFTER_REVERSEACCRUAL = 14
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentBeforePost, // TIMING_BEFORE_POST = 15
        Compiere.Util.ModelValidator.EVENTMODELVALIDATOR_DocumentAfterPost, // TIMING_AFTER_POST = 16
    ];

    /// <summary>
    /// Constructor. The class is instantiated when logging in and client is selected/known.
    /// </summary>
    public ExportModelValidator()
    {
    }

    /// <summary>
    /// Initialize Validation. Port of <c>initialize</c> (Java lines 102-120).
    /// </summary>
    /// <param name="modelValidationEngine">Validation engine (interface-typed as <see cref="object"/>; see remarks).</param>
    /// <param name="client">Client.</param>
    public void Initialize(object modelValidationEngine, MClient? client)
    {
        this.modelValidationEngine = (ModelValidationEngine)modelValidationEngine;
        this.client = client;
        if (client is not null)
        {
            clientId = client.GetAD_Client_ID();
            log.Info(client.ToString());
        }
        else
        {
            log.Warning("Export Model Validator cannot be used as a global validator, it needs to be defined in a per-client (tenant) basis");
            return;
        }
    }

    /// <summary>
    /// Model Change of a monitored Table. Called after PO.beforeSave/PO.beforeDelete.
    /// Port of <c>modelChange</c> (Java lines 130-154).
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="type">TYPE_ constant.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    /// <remarks>
    /// Java declares <c>throws Exception</c>; C# has no checked exceptions, so the method may throw anything (the nested
    /// <see cref="AdempiereException"/> wrapped from an export failure propagates exactly as in Java).
    /// </remarks>
    public string? ModelChange(PO po, int type)
    {
        //String Mode = "Table";
        log.Info("po.get_TableName() = " + po.Get_TableName());
        if (type == Compiere.Util.ModelValidator.TYPE_AFTER_CHANGE
            || type == Compiere.Util.ModelValidator.TYPE_AFTER_NEW
            || type == Compiere.Util.ModelValidator.TYPE_BEFORE_DELETE) // After Change or After New
        {
            foreach (var replicationStrategy in MReplicationStrategy.GetByOrgAndRole(po.GetCtx(), orgId, roleId, po.Get_TrxName()))
            {
                var replicationTable = MReplicationStrategy.GetReplicationTable(po.GetCtx(), replicationStrategy.GetID(), po.Get_Table_ID());
                if (replicationTable is not null)
                {
                    var exportHelper = new ExportHelper(client!, replicationStrategy);
                    try
                    {
                        exportHelper.ExportRecord(po, replicationTable, type);
                    }
                    catch (Exception exeption)
                    {
                        if (replicationStrategy.IsValidateError == "Y")
                        {
                            throw new AdempiereException(exeption);
                        }
                        else
                        {
                            log.Warning(exeption.Message);
                        }
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Validate Document. Called as first step of DocAction.prepareIt when you called addDocValidate for the table.
    /// Port of <c>docValidate</c> (Java lines 165-202).
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="type">See TIMING_ constants.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    public string? DocValidate(PO po, int type)
    {
        log.Info("Replicate the Document = " + po.Get_TableName() + " with Type = " + type);
        string? result = null;
        if (type == Compiere.Util.ModelValidator.TIMING_AFTER_COMPLETE
            || type == Compiere.Util.ModelValidator.TIMING_AFTER_CLOSE
            || type == Compiere.Util.ModelValidator.TIMING_AFTER_REVERSECORRECT
            || type == Compiere.Util.ModelValidator.TIMING_AFTER_VOID
            || type == Compiere.Util.ModelValidator.TIMING_AFTER_REACTIVATE
            //|| type == TIMING_AFTER_PREPARE
           )
        {
            foreach (var replicationStrategy in MReplicationStrategy.GetByOrgAndRole(po.GetCtx(), orgId, roleId, po.Get_TrxName()))
            {
                MReplicationDocument? replicationDocument = null;
                // Java: po.get_ValueAsInt("C_DocType_ID"); the port exposes the int overload by column index.
                var cDocTypeId = po.Get_ValueAsInt(po.GetColumnIndex("C_DocType_ID"));
                if (cDocTypeId > 0)
                {
                    replicationDocument = MReplicationStrategy.GetReplicationDocument(
                        po.GetCtx(), replicationStrategy.GetID(), po.Get_Table_ID(), cDocTypeId);
                }
                else
                {
                    replicationDocument = MReplicationStrategy.GetReplicationDocument(
                        po.GetCtx(), replicationStrategy.GetID(), po.Get_Table_ID());
                }

                //
                if (replicationDocument is not null)
                {
                    var exportHelper = new ExportHelper(client!, replicationStrategy);
                    try
                    {
                        exportHelper.ExportRecord(po, replicationDocument, type);
                    }
                    catch (Exception exeption)
                    {
                        if (replicationStrategy.IsValidateError == "Y")
                        {
                            throw new AdempiereException(exeption);
                        }
                        else
                        {
                            log.Warning(exeption.Message);
                        }
                    }
                }
            }
        }

        return result;
    }

    /// <summary>
    /// User Login. Called when preferences are set. Port of <c>login</c> (Java lines 212-223).
    /// </summary>
    /// <param name="orgId">Organization.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="userId">User.</param>
    /// <returns>Error message or <see langword="null"/>.</returns>
    public string? Login(int orgId, int roleId, int userId)
    {
        //	Java: Env.setContext(Env.getCtx(), CTX_IsReplicationEnabled, true); the ported Env is read-only.
        Env.GetCtx()[CTX_IsReplicationEnabled] = true;
        this.orgId = orgId;
        this.roleId = roleId;
        this.userId = userId;

        log.Info("AD_Org_ID  =" + this.orgId);
        log.Info("AD_Role_ID =" + this.roleId);
        log.Info("AD_User_ID =" + this.userId);
        LoadReplicationStrategy(Env.GetCtx());
        return null;
    }

    /// <summary>
    /// Get Client to be monitored. Port of <c>getAD_Client_ID</c> (Java lines 230-232).
    /// </summary>
    /// <returns>AD_Client_ID client.</returns>
    public int GetAD_Client_ID()
    {
        return clientId;
    }

    /// <summary>
    /// Registers the model-change and document validators of the replication strategies. Port of
    /// <c>loadReplicationStrategy</c> (Java lines 234-258).
    /// </summary>
    /// <param name="ctx">Context.</param>
    public void LoadReplicationStrategy(IDictionary<string, object?> ctx)
    {
        foreach (var replicationStrategy in MReplicationStrategy.GetByOrgAndRole(ctx, orgId, roleId, null))
        {
            foreach (var rplTable in replicationStrategy.GetReplicationTables())
            {
                if (REPLICATIONTYPE_Merge == rplTable.ReplicationType
                    || REPLICATIONTYPE_Broadcast == rplTable.ReplicationType
                    || REPLICATIONTYPE_Reference == rplTable.ReplicationType)
                {
                    var tableName = MTable.GetTableName(replicationStrategy.GetCtx(), rplTable.AD_Table_ID);
                    modelValidationEngine!.AddModelChange(tableName, this);
                }
            }

            // Add Documents
            // We want to be informed when Replication documents are created/updated/deleted!
            foreach (var rplDocument in replicationStrategy.GetReplicationDocuments())
            {
                if (REPLICATIONTYPE_Merge == rplDocument.ReplicationType
                    || REPLICATIONTYPE_Reference == rplDocument.ReplicationType)
                {
                    var tableName = MTable.GetTableName(replicationStrategy.GetCtx(), rplDocument.AD_Table_ID);
                    modelValidationEngine!.AddDocValidate(tableName, this);
                }
            }
        }
    }

    /// <summary>
    /// String Representation. Port of <c>toString</c> (Java lines 264-267).
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        // Java: new StringBuffer(ExportModelValidator.class.getName())
        var stringBuffer = new StringBuilder(typeof(ExportModelValidator).FullName);
        return stringBuffer.ToString();
    }
}
