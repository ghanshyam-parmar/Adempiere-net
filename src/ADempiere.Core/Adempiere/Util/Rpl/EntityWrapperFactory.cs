using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Util.Rpl;

/// <summary>
/// Persistence Object wrapper for data.
/// Port of <c>org.adempiere.util.rpl.EntityWrapperFactory</c> (835 lines).
/// </summary>
/// <remarks>
/// Language mappings: <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object?;
/// <c>BigDecimal</c> → <see cref="decimal"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>ArrayList</c> → <see cref="List{T}"/>; <c>Collection</c> → <see cref="ICollection{T}"/>;
/// <c>AtomicInteger</c> → a captured <see cref="int"/> local; Java's checked <c>XPathExpressionException</c> and
/// <c>throws Exception</c> have no C# counterpart and are not declared. Java's boxed
/// <c>Integer</c> replication mode/event are kept nullable (<see cref="int"/>?) because <c>wipeValues</c> clears them, and
/// are unboxed where Java unboxes them.
/// <para>
/// Substitutions for classes/members that are not on disk:
/// <list type="bullet">
/// <item><c>org.adempiere.process.rpl.exp.WrapperUtil</c>, <c>org.adempiere.process.rpl.IExportProcessorAsWrapper</c> and
/// <c>org.adempiere.process.rpl.IExportProcessor</c> are not ported. In <see cref="SaveEntity"/> the broadcast branch
/// therefore omits Java's <c>WrapperUtil.exportRecord(...)</c> call (and the replication strategy it builds): the wrapper
/// export through the export processor cannot be reproduced without those classes. The entity save that Java performs on
/// the next line is kept.</item>
/// <item><c>MColumn.getAD_Table()</c> is not on disk; <c>MTable.Get(ctx, column.GetAD_Table_ID())</c> loads the same
/// <c>AD_Table</c> record (the substitution established by <c>ImportHelper</c>).</item>
/// <item><c>MEXPFormat.getAD_Table()</c> and <c>MEXPFormatLine.getAD_Table()</c> (generated helpers of the Java models) are
/// not on disk; the same record is loaded with <c>MTable.Get(ctx, format.AD_Table_ID)</c>.</item>
/// <item><c>PO.set_ValueOfColumn(int AD_Column_ID, Object value)</c> is not ported (only the <c>String</c> overload is);
/// the calls are made with the column name of the <c>MColumn</c> already loaded for the same line, which is what Java's
/// implementation resolves the id to.</item>
/// <item><c>Query.list()</c> over a table whose PO class is only known at run time cannot use the port's generic
/// <c>Query.List&lt;T&gt;</c> (<c>T</c> would be the abstract <see cref="PO"/>); <see cref="GetPOList"/> executes the same
/// SELECT and materializes each row with <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>.</item>
/// <item><c>Query.setApplyAccessFilter(true)</c> is not implemented by the ported <c>Query</c> (documented gap of that
/// class), so the affected statements are issued without the access filter — the same SQL the Java code asks for when the
/// filter is disabled.</item>
/// <item><c>PO.saveReplica(boolean)</c> is not ported. Java's body is exactly <c>setReplication(isFromReplication)</c>
/// followed by <c>saveEx()</c>, so the port calls those two existing members in that order.</item>
/// <item><c>Env.setContext(ctx, "#AD_Client_ID", value)</c> has no port equivalent (<c>Env</c> declares no
/// <c>SetContext</c>); the value is written into the context dictionary under <see cref="Env.AD_CLIENT_ID"/>, the
/// substitution used by <c>ImportHelper</c>, <c>CConnection</c> and <c>MRole</c> in this port.</item>
/// <item><c>MEXPFormatLine.isCreateNonExisting()</c> (a generated helper of the Java model) is not declared by the ported
/// generated class; <c>Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsCreateNonExisting)</c> reproduces its body.</item>
/// <item><c>MOrder.DOCSTATUS_Drafted</c> is private in the ported <c>MOrder</c>; <see cref="DocAction.STATUS_Drafted"/> is
/// used instead: both constants are <c>"DR"</c> (the substitution documented by <c>PaymentCreateFromInvoice</c>).</item>
/// <item>The generated <c>X_EXP_FormatLine.TYPE_*</c>, <c>X_AD_ReplicationTable.REPLICATIONTYPE_*</c>,
/// <c>X_AD_ReplicationDocument.REPLICATIONTYPE_Merge</c> (the same <c>"M"</c>) and
/// <c>MTable.ACCESSLEVEL_All</c>/<c>ACCESSLEVEL_SystemPlusClient</c> constants are not declared by the ported generated
/// classes; they are declared here with their Java values ("E", "A", "M", "R"), ("L", "M", "R", "B") and ("7", "6").</item>
/// <item>Java's <c>Integer.valueOf(int)</c> is the boxed <see cref="int"/> of the port; <c>Integer.parseInt</c> →
/// <see cref="int.Parse(string, IFormatProvider)"/> and <c>new BigDecimal(String)</c> →
/// <see cref="decimal.Parse(string, IFormatProvider)"/> (a malformed value fails with <see cref="FormatException"/> where
/// Java fails with <c>NumberFormatException</c>).</item>
/// <item>Java's <c>Class.cast(Object)</c> is reproduced by <see cref="CastTo"/>; <c>ex.printStackTrace()</c> → the
/// exception recorded through <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>Exception.getLocalizedMessage()</c> → <see cref="GetLocalizedMessage"/>: the ported
/// <see cref="AdempiereException"/> exposes its translation as a separate method, so it is called explicitly for that
/// type and <see cref="Exception.Message"/> is used otherwise.</item>
/// <item>Java's <c>entity instanceof DocAction</c> → <c>entity is DocAction</c> over
/// <see cref="Compiere.Process.DocAction"/>. Note that some document models that implement <c>DocAction</c> in Java do not
/// declare the interface in this port (e.g. <c>MOrder</c>), which is a gap of those ports, not of this one.</item>
/// </list>
/// </para>
/// </remarks>
public class EntityWrapperFactory
{
    /// <summary>Replication type: broadcast (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Broadcast</c>).</summary>
    private const string REPLICATIONTYPE_Broadcast = "B";

    /// <summary>Replication type: local (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Local</c>).</summary>
    private const string REPLICATIONTYPE_Local = "L";

    /// <summary>Replication type: merge (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Merge</c>).</summary>
    private const string REPLICATIONTYPE_Merge = "M";

    /// <summary>Replication type: reference (Java <c>X_AD_ReplicationTable.REPLICATIONTYPE_Reference</c>).</summary>
    private const string REPLICATIONTYPE_Reference = "R";

    /// <summary>Format line type: XML element (Java <c>X_EXP_FormatLine.TYPE_XMLElement</c>).</summary>
    private const string TYPE_XMLElement = "E";

    /// <summary>Format line type: XML attribute (Java <c>X_EXP_FormatLine.TYPE_XMLAttribute</c>).</summary>
    private const string TYPE_XMLAttribute = "A";

    /// <summary>Format line type: embedded export format (Java <c>X_EXP_FormatLine.TYPE_EmbeddedEXPFormat</c>).</summary>
    private const string TYPE_EmbeddedEXPFormat = "M";

    /// <summary>Format line type: referenced export format (Java <c>X_EXP_FormatLine.TYPE_ReferencedEXPFormat</c>).</summary>
    private const string TYPE_ReferencedEXPFormat = "R";

    /// <summary>Access level "all" (Java <c>MTable.ACCESSLEVEL_All</c>).</summary>
    private const string ACCESSLEVEL_All = "7";

    /// <summary>Access level "system plus client" (Java <c>MTable.ACCESSLEVEL_SystemPlusClient</c>).</summary>
    private const string ACCESSLEVEL_SystemPlusClient = "6";

    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(EntityWrapperFactory));

    /// <summary>Entity to be parsed.</summary>
    private PO? entity;

    /// <summary>Client.</summary>
    private MClient? client;

    /// <summary>Export format configuration.</summary>
    private MEXPFormat? exportFormat;

    /// <summary>Replication Mode.</summary>
    private int? replicationMode;

    /// <summary>Replication Type.</summary>
    private string? replicationType;

    /// <summary>Replication Event.</summary>
    private int? replicationEvent;

    /// <summary>Entity Wrapper.</summary>
    private EntityWrapper? wrapper;

    /// <summary>Transaction Name.</summary>
    private string? transactionName;

    /// <summary>Context.</summary>
    private IDictionary<string, object?>? context;

    /// <summary>Default instance.</summary>
    private static EntityWrapperFactory? s_instance;

    /// <summary>
    /// Creates (or reuses and clears) the default instance.
    /// </summary>
    /// <returns>The shared factory, with all per-call values wiped.</returns>
    public static EntityWrapperFactory Create()
    {
        if (s_instance is null)
        {
            s_instance = new EntityWrapperFactory();
        }

        //	Wipe values of instance
        s_instance.WipeValues();
        return s_instance;
    }

    /// <summary>
    /// Get Context from client.
    /// </summary>
    /// <returns>The context.</returns>
    /// <remarks>
    /// Java returns the field as-is and every caller dereferences it (a <c>NullPointerException</c> before one of the
    /// <c>With*</c> methods supplied it); the null-forgiving operator keeps that contract.
    /// </remarks>
    private IDictionary<string, object?> GetContext() => context!;

    /// <summary>
    /// Get transaction name.
    /// </summary>
    /// <returns>The transaction name.</returns>
    private string? GetTransactionName() => transactionName;

    /// <summary>
    /// Wipe values for reuse it.
    /// </summary>
    private void WipeValues()
    {
        entity = null;
        wrapper = null;
        exportFormat = null;
        replicationMode = null;
        replicationType = null;
        replicationEvent = null;
    }

    /// <summary>
    /// Gets the entity.
    /// </summary>
    /// <returns>The entity.</returns>
    public PO? GetEntity() => entity;

    /// <summary>
    /// Sets the entity and takes over its context and transaction.
    /// </summary>
    /// <param name="entity">The entity to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithEntity(PO? entity)
    {
        if (entity is null)
        {
            throw new AdempiereException("@Entity@ @NotFound@");
        }

        this.entity = entity;
        context = entity.GetCtx();
        transactionName = entity.Get_TrxName();
        return this;
    }

    /// <summary>
    /// Gets the export format.
    /// </summary>
    /// <returns>The export format.</returns>
    public MEXPFormat? GetExportFormat() => exportFormat;

    /// <summary>
    /// Sets the export format.
    /// </summary>
    /// <param name="exportFormat">The export format to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithExportFormat(MEXPFormat exportFormat)
    {
        this.exportFormat = exportFormat;
        return this;
    }

    /// <summary>
    /// Gets the replication mode.
    /// </summary>
    /// <returns>The replication mode.</returns>
    public int? GetReplicationMode() => replicationMode;

    /// <summary>
    /// Sets the replication mode.
    /// </summary>
    /// <param name="replicationMode">The replication mode to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithReplicationMode(int? replicationMode)
    {
        this.replicationMode = replicationMode;
        return this;
    }

    /// <summary>
    /// Gets the replication type.
    /// </summary>
    /// <returns>The replication type.</returns>
    public string? GetReplicationType() => replicationType;

    /// <summary>
    /// Sets the replication type.
    /// </summary>
    /// <param name="replicationType">The replication type to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithReplicationType(string? replicationType)
    {
        this.replicationType = replicationType;
        return this;
    }

    /// <summary>
    /// Gets the replication event.
    /// </summary>
    /// <returns>The replication event.</returns>
    public int? GetReplicationEvent() => replicationEvent;

    /// <summary>
    /// Sets the replication event.
    /// </summary>
    /// <param name="replicationEvent">The replication event to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithReplicationEvent(int? replicationEvent)
    {
        this.replicationEvent = replicationEvent;
        return this;
    }

    /// <summary>
    /// Gets the wrapper.
    /// </summary>
    /// <returns>The wrapper.</returns>
    public EntityWrapper? GetWrapper() => wrapper;

    /// <summary>
    /// Sets the wrapper and takes over its replication attributes, context and transaction.
    /// </summary>
    /// <param name="wrapper">The wrapper to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithWrapper(EntityWrapper? wrapper)
    {
        if (wrapper is null)
        {
            throw new AdempiereException("@Wrapper@ @NotFound@");
        }

        this.wrapper = wrapper;
        WithReplicationEvent(wrapper.GetReplicationEvent());
        WithReplicationMode(wrapper.GetReplicationMode());
        WithReplicationType(wrapper.GetReplicationType());
        context = wrapper.GetContext();
        transactionName = wrapper.GetTransactionName();
        return this;
    }

    /// <summary>
    /// Get Client.
    /// </summary>
    /// <returns>The client.</returns>
    public MClient? GetClient() => client;

    /// <summary>
    /// Sets the client.
    /// </summary>
    /// <param name="client">The client to set.</param>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory WithClient(MClient client)
    {
        this.client = client;
        return this;
    }

    /// <summary>
    /// Build wrapper and export from defined export format.
    /// </summary>
    /// <returns>The built wrapper.</returns>
    public EntityWrapper BuildWrapper()
    {
        //	Validate before process
        if (client is null)
        {
            throw new AdempiereException("@AD_Client_ID@ @NotFound@");
        }

        if (exportFormat is null || exportFormat.EXP_Format_ID == 0)
        {
            throw new AdempiereException("@EXP_Format_ID@ @NotFound@");
        }

        if (entity is null || entity.GetID() == 0 || global::Compiere.Util.Util.IsEmpty(entity.Get_UUID()))
        {
            throw new AdempiereException("@Entity@ @NotFound@");
        }

        //	Instance wrapper
        wrapper = CreateWrapper(exportFormat, entity);
        //	Java unboxes its boxed Integer mode/event here; a null (never the case for a built wrapper) becomes 0 instead of
        //	the Java NullPointerException.
        wrapper.SetAttributes(exportFormat, client, replicationMode ?? 0, replicationType, replicationEvent ?? 0);
        return wrapper;
    }

    /// <summary>
    /// Build PO entity from wrapper.
    /// This can validate if exist a wrapper, client and export format.
    /// </summary>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory BuildEntity()
    {
        //	Validate before process
        if (client is null)
        {
            throw new AdempiereException("@AD_Client_ID@ @NotFound@");
        }

        if (exportFormat is null || exportFormat.EXP_Format_ID == 0)
        {
            throw new AdempiereException("@EXP_Format_ID@ @NotFound@");
        }

        if (wrapper is null || global::Compiere.Util.Util.IsEmpty(wrapper.GetUuid()))
        {
            throw new AdempiereException("@Wrapper0@ @NotFound@");
        }

        //	Build it
        entity = BuildEntity(exportFormat, wrapper, GetTransactionName());
        //	
        return this;
    }

    /// <summary>
    /// Save Entity wrapper.
    /// </summary>
    /// <returns>This factory.</returns>
    public EntityWrapperFactory SaveEntity()
    {
        if (ModelValidator.TYPE_BEFORE_DELETE == replicationEvent
            || ModelValidator.TYPE_BEFORE_DELETE_REPLICATION == replicationEvent
            || ModelValidator.TYPE_DELETE == replicationEvent)
        {
            //	Java's empty statement; the delete case is handled by the table-mode block below.
        }

        if (entity is null)
        {
            return this;
        }
        else if (!entity.Is_Changed())
        {
            s_log.Info("Object not changed = " + entity.ToString());
            return this;
        }

        //	Java: Env.setContext(entity.getCtx(), "#AD_Client_ID", entity.getAD_Client_ID());
        //	Env has no SetContext in this port, so the value is written into the context dictionary (see remarks).
        entity.GetCtx()[Env.AD_CLIENT_ID] = entity.GetAD_Client_ID().ToString(CultureInfo.InvariantCulture);

        if (MReplicationStrategy.REPLICATION_TABLE == replicationMode)
        {
            // Here must invoke other method else we get cycle...
            if (ModelValidator.TYPE_BEFORE_DELETE == replicationEvent
                || ModelValidator.TYPE_BEFORE_DELETE_REPLICATION == replicationEvent
                || ModelValidator.TYPE_DELETE == replicationEvent)
            {
                entity.DeleteEx(true, entity.Get_TrxName());
            }
            else
            {
                if (REPLICATIONTYPE_Broadcast.Equals(replicationType, StringComparison.Ordinal))
                {
                    //	Documented gap: Java builds the replication strategy and hands the wrapper to the export
                    //	processor here —
                    //	MReplicationStrategy rplStrategy = new MReplicationStrategy(client.getCtx(),
                    //		client.getAD_ReplicationStrategy_ID(), entity.get_TrxName());
                    //	WrapperUtil.exportRecord(entity, client, MReplicationStrategy.REPLICATION_TABLE,
                    //		REPLICATIONTYPE_Merge, ModelValidator.TYPE_AFTER_CHANGE, rplStrategy, exportFormat);
                    //	WrapperUtil and IExportProcessorAsWrapper are not on disk, so the export itself is omitted (see
                    //	the type remarks); the save that follows it is kept.
                    entity.SetReplication(true);
                    entity.SaveEx();
                }
                else if (REPLICATIONTYPE_Merge.Equals(replicationType, StringComparison.Ordinal)
                         || REPLICATIONTYPE_Reference.Equals(replicationType, StringComparison.Ordinal))
                {
                    //	Java: entity.saveReplica(true); — setReplication + saveEx, see remarks.
                    entity.SetReplication(true);
                    entity.SaveEx();
                }
                else if (REPLICATIONTYPE_Local.Equals(replicationType, StringComparison.Ordinal))
                {
                    //Do nothing??
                }
                else
                {
                    // Replication Type is not one of the possible values...ERROR
                    throw new AdempiereException("@EXPReplicationTypeNonValidType@");
                }
            }
        }
        else if (MReplicationStrategy.REPLICATION_DOCUMENT == replicationMode
                 && REPLICATIONTYPE_Merge.Equals(replicationType, StringComparison.Ordinal)
                 && entity is DocAction document)
        {
            var action = document.GetDocAction();
            var status = document.GetDocStatus();
            s_log.Info("Document:" + document.ToString() + " DocStauts:" + status + " DocAction:" + action);

            if (ModelValidator.TIMING_AFTER_REVERSECORRECT == replicationEvent)
            {
                if (DocAction.STATUS_Reversed.Equals(status, StringComparison.Ordinal)
                    && DocAction.ACTION_None.Equals(action, StringComparison.Ordinal))
                {
                    entity.SaveEx();
                    return this;
                }
            }

            if (((DocAction.ACTION_Prepare.Equals(action, StringComparison.Ordinal)
                  || DocAction.ACTION_Complete.Equals(action, StringComparison.Ordinal))
                 && (!DocAction.STATUS_Completed.Equals(status, StringComparison.Ordinal)
                     && !DocAction.STATUS_Closed.Equals(status, StringComparison.Ordinal)
                     && !DocAction.STATUS_Voided.Equals(status, StringComparison.Ordinal)
                     && !DocAction.STATUS_Reversed.Equals(status, StringComparison.Ordinal)))
                || (DocAction.ACTION_Close.Equals(action, StringComparison.Ordinal)
                    && DocAction.STATUS_Completed.Equals(status, StringComparison.Ordinal)
                    && !DocAction.STATUS_Voided.Equals(status, StringComparison.Ordinal)
                    && !DocAction.STATUS_Reversed.Equals(status, StringComparison.Ordinal)))
            {
                try
                {
                    //	Java dereferences the document action (a NullPointerException on a null DocAction).
                    if (!document.ProcessIt(action!))
                    {
                        s_log.Info("PO.toString() = can not " + entity.Get_Value("DocAction"));
                    }

                    entity.SaveEx();
                }
                catch (Exception e)
                {
                    throw new AdempiereException(GetLocalizedMessage(e));
                }
            }
            else
            {
                entity.SaveEx();
            }
        }

        return this;
    }

    /// <summary>
    /// Build Entity based on wrapper, client and export format.
    /// </summary>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="wrapper">Wrapper.</param>
    /// <returns>The entity, or <see langword="null"/> for an unmatched reference record.</returns>
    private PO? FindEntityFromWrapper(MEXPFormat exportFormat, EntityWrapper wrapper)
    {
        s_log.Info("expFormat = " + exportFormat);
        // Get list with all Unique columns!
        try
        {
            ICollection<MEXPFormatLine> uniqueFormatLines = exportFormat.GetUniqueColumns();
            if (uniqueFormatLines is null || uniqueFormatLines.Count < 1)
            {
                throw new AdempiereException("@EXPFormatLineNoUniqueColumns@");
            }

            //	Java uses an AtomicInteger because a lambda cannot assign to a local; a captured local does it here.
            var replicationId = 0;
            var parameters = new List<object?>();
            var whereClause = new StringBuilder("");
            foreach (var uniqueFormatLine in uniqueFormatLines)
            {
                var column = MColumn.Get(GetContext(), uniqueFormatLine.AD_Column_ID);
                s_log.Info("UNIQUE column = [" + MTable.Get(GetContext(), column.GetAD_Table_ID())!.GetTableName() + "."
                                                                     + column.GetColumnName() + "]");
                var columnName = column.GetColumnName();
                var key = uniqueFormatLine.Value;
                var type = uniqueFormatLine.Type;
                object? value = null;
                if (TYPE_XMLElement.Equals(type, StringComparison.Ordinal)
                    || TYPE_XMLAttribute.Equals(type, StringComparison.Ordinal))
                {
                    // XML Element
                    value = wrapper.GetValueAsObject(key);
                    s_log.Info("value=" + value);
                }
                else if (TYPE_ReferencedEXPFormat.Equals(type, StringComparison.Ordinal))
                {
                    // Referenced Export Format
                    s_log.Info("referencedExpFormat.EXP_EmbeddedFormat_ID = " + uniqueFormatLine.EXP_EmbeddedFormat_ID);
                    //get from cache
                    var referencedExpFormat = MEXPFormat.Get(GetContext(), uniqueFormatLine.EXP_EmbeddedFormat_ID,
                        GetTransactionName());
                    s_log.Info("referencedExpFormat = " + referencedExpFormat);
                    //	
                    var referencedWrapper = wrapper.GetReference(key);
                    if (referencedWrapper is null)
                    {
                        throw new AdempiereException("@ReferencedRecordNotFound@");
                    }

                    var childEntity = BuildEntity(referencedExpFormat, referencedWrapper, GetTransactionName());
                    // If ReferencedExport format has checkbox "CreateNonExisting" marked then NON existing record MUST be created!!!
                    // Add new column to EXP_FormatLine "IsCreateNonExisting"
                    var createNonExistingRecords =
                        uniqueFormatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsCreateNonExisting);
                    if (createNonExistingRecords
                        && (childEntity is null || childEntity.GetID() <= 0))
                    {
                        //	TODO: To be defined
                        //	Java declares PO and dereferences it below (a NullPointerException for an unmatched
                        //	reference), hence the null-forgiving operator.
                        PO entityToCreate = BuildEntity(referencedExpFormat, referencedWrapper, GetTransactionName())!;
                        s_log.Info("Embeded - entityToCreate = " + entityToCreate);
                        if (!entityToCreate.Is_Changed())
                        {
                            s_log.Info("Object not changed = " + entityToCreate.ToString());
                        }
                        else
                        {
                            //	Java: entityToCreate.saveReplica(true);
                            entityToCreate.SetReplication(true);
                            entityToCreate.SaveEx();
                        }
                    }

                    //	Java dereferences the child entity (a NullPointerException when the format resolves to no record).
                    value = childEntity!.GetID();
                }
                else
                {
                    // Export Format Line is not one of two possible values...ERROR
                    throw new AdempiereException("@EXPFormatLineNonValidType@");
                }

                //	Get ID
                if (value is null)
                {
                    if (DisplayType.IsID(column.GetAD_Reference_ID())
                        || DisplayType.Integer == column.GetAD_Reference_ID())
                    {
                        if (wrapper.GetValueAsInt(key) > 0)
                        {
                            //double doubleValue = Double.parseDouble(value.toString());
                            if (DisplayType.ID == column.GetAD_Reference_ID())
                            {
                                replicationId = wrapper.GetValueAsInt(key);
                            }
                        }
                        else
                        {
                            value = null;
                        }
                    }
                    else if (value is null)
                    {
                        value = wrapper.GetValueAsObject(key);
                    }
                }

                //	
                if (parameters.Count == 0)
                {
                    whereClause.Append(' ').Append(columnName).Append(" = ? ");
                }
                else
                {
                    whereClause.Append(" AND ").Append(columnName).Append(" = ? ");
                }

                parameters.Add(value);
            }

            //	Java: values = new Query(getContext(), MTable.get(getContext(), exportFormat.getAD_Table_ID()),
            //		whereClause.toString(), getTransactionName()).setParameters(parameters).list(); — see GetPOList.
            var values = GetPOList(MTable.Get(GetContext(), exportFormat.AD_Table_ID)!, whereClause.ToString(),
                parameters, GetTransactionName());

            if (values.Count > 1) //	The Return Object must be always one
            {
                throw new AdempiereException("@EXPFormatLineNoUniqueColumns@ : " + exportFormat.Name);
            }

            //	Validate values
            if (values.Count <= 0) //	Means that is a new record
            {
                //	Java dereferences the new PO (a NullPointerException when the table has no PO class).
                var po = MTable.Get(GetContext(), exportFormat.AD_Table_ID)!.GetPO(0, GetTransactionName())!;
                if (replicationId > 0)
                {
                    po.Set_CustomColumn(po.Get_KeyColumns()[0], replicationId);
                }

                return po;
            }

            //`
            return values[0]; //Return the first (unique) record.
        }
        catch (Exception e)
        {
            throw new AdempiereException(GetLocalizedMessage(e));
        }
    }

    /// <summary>
    /// Builds the entity of a wrapper.
    /// </summary>
    /// <param name="expFormat">Export format.</param>
    /// <param name="wrapper">Wrapper.</param>
    /// <param name="trxName">Transaction (unused in Java as well).</param>
    /// <returns>The entity, or <see langword="null"/> for a reference record that does not exist on this side.</returns>
    private PO? BuildEntity(MEXPFormat expFormat, EntityWrapper wrapper, string? trxName)
    {
        var entity = FindEntityFromWrapper(expFormat, wrapper);
        //	Getting the Object for the replicate
        if (entity is null)
        {
            throw new AdempiereException("@UnableToLoadEntity@");
        }

        // If this is just for push and exists we do nothing
        if (REPLICATIONTYPE_Reference.Equals(replicationType, StringComparison.Ordinal))
        {
            if (entity.GetID() == 0)
            {
                return null;
            }
        }

        s_log.Info("PO.toString() = " + entity.ToString());

        if (entity.Get_KeyColumns().Length < 1)
        {
            throw new AdempiereException("@EDIMultiColumnNotSupported@");
        }

        //	
        ICollection<MEXPFormatLine> formatLines = expFormat.GetFormatLinesOrderedBy(
            MEXPFormatLine.COLUMNNAME_IsMandatory + " , " + MEXPFormatLine.COLUMNNAME_Position);
        if (formatLines is null || formatLines.Count < 1)
        {
            throw new AdempiereException("@EXPFormatNoLines@");
        }

        // Iterate all Export Format Lines (even this marked as part of unique index)
        //  and set value of column!
        foreach (var formatLine in formatLines)
        {
            s_log.Info("=================== Beginnig of Format Line ===============================");
            s_log.Info("formatLine: [" + formatLine.ToString() + "]");
            //Set the value
            SetReplicaValues(formatLine, wrapper, entity);
        }

        return entity;
    }

    /// <summary>
    /// Set value on entity as replication.
    /// </summary>
    /// <param name="formatLine">Format line.</param>
    /// <param name="wrapper">Wrapper.</param>
    /// <param name="entity">Entity.</param>
    private void SetReplicaValues(MEXPFormatLine formatLine, EntityWrapper wrapper, PO entity)
    {
        var value = GetValueFromFormat(formatLine, entity, wrapper);
        if (value is null) // @Trifon - If XML document contains XML element then even if value is EMPTY we will update the DB record! - OLD: || value.toString().equals("")
        {
            return;
        }

        var column = MColumn.Get(GetContext(), formatLine.AD_Column_ID);
        s_log.Info("column=[" + column + "]");

        if (value is not null)
        {
            if (!TYPE_EmbeddedEXPFormat.Equals(formatLine.Type, StringComparison.Ordinal))
            {
                // Clazz
                var clazz = DisplayType.GetClass(column.GetAD_Reference_ID(), true);

                //	Handle Posted
                if (string.Equals(column.GetColumnName(), "Posted", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(column.GetColumnName(), "Processed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(column.GetColumnName(), "Processing", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(bool);
                }
                else if (string.Equals(column.GetColumnName(), "Record_ID", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(int);
                }
                else if (string.Equals(column.GetColumnName(), "AD_Language", StringComparison.OrdinalIgnoreCase)
                         || string.Equals(column.GetColumnName(), "EntityType", StringComparison.OrdinalIgnoreCase))
                {
                    clazz = typeof(string);
                }

                s_log.Info("clazz = " + clazz.Name);

                // Handle Date and Time
                s_log.Info("formatLinesType = " + formatLine.Type);
                if (TYPE_EmbeddedEXPFormat.Equals(formatLine.Type, StringComparison.Ordinal))
                {
                    // DO NOTHING
                    throw new AdempiereException("@WeCantBeHere@");
                }
                else
                {
                    if (DisplayType.DateTime == column.GetAD_Reference_ID()
                        || DisplayType.Date == column.GetAD_Reference_ID())
                    {
                        //	Java: entity.set_ValueOfColumn(formatLine.getAD_Column_ID(), value) — the int overload is
                        //	not ported; the loaded column name is what it resolves the id to (see remarks).
                        entity.Set_ValueOfColumn(column.GetColumnName(), value);
                        s_log.Info("Set value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.IsID(column.GetAD_Reference_ID())
                             || DisplayType.Integer == column.GetAD_Reference_ID())
                    {
                        //
                        if (!global::Compiere.Util.Util.IsEmpty(value.ToString()))
                        {
                            var intValue = int.Parse(value.ToString()!, CultureInfo.InvariantCulture);
                            value = intValue;
                        }
                        else
                        {
                            value = null;
                        }

                        s_log.Info("About to set int value of column [" + column.GetColumnName() + "]=[" + value + "]");
                        entity.Set_ValueOfColumn(column.GetColumnName(), value);
                        s_log.Info("Set int value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.IsNumeric(column.GetAD_Reference_ID())
                             && column.GetAD_Reference_ID() != DisplayType.Integer)
                    {
                        //
                        if (!global::Compiere.Util.Util.IsEmpty(value.ToString()))
                        {
                            value = decimal.Parse(value.ToString()!, CultureInfo.InvariantCulture);
                            //value = new Double( doubleValue );
                        }
                        else
                        {
                            value = null;
                        }

                        s_log.Info("About to set BigDecimal value of column [" + column.GetColumnName() + "]=[" + value
                            + "]");
                        entity.Set_ValueOfColumn(column.GetColumnName(), value);
                        s_log.Info("Set BigDecimal value of column [" + column.GetColumnName() + "]=[" + value + "]");
                    }
                    else if (DisplayType.YesNo == column.GetAD_Reference_ID())
                    {
                        if (clazz == typeof(bool))
                        {
                            var v = value.ToString() == "true" ? "Y" : "N";
                            entity.Set_ValueOfColumn(column.GetColumnName(), v);
                        }
                    }
                    else
                    {
                        //
                        try
                        {
                            s_log.Info("About to set value of column [" + column.GetColumnName() + "]=[" + value + "]");

                            if (clazz == typeof(bool))
                            {
                                var v = value.ToString() == "true" ? "Y" : "N";
                                entity.Set_ValueOfColumn(column.GetColumnName(), v);
                            }
                            else
                            {
                                entity.Set_ValueOfColumn(column.GetColumnName(), CastTo(clazz, value));
                            }

                            s_log.Info("Set value of column [" + column.GetColumnName() + "]=[" + value + "]");
                        }
                        catch (InvalidCastException ex)
                        {
                            //	Java: ex.printStackTrace();
                            s_log.Log(LogLevel.Severe, ex.ToString());
                            throw new AdempiereException(ex);
                        }
                    }
                } //end else
            } //end if TYPE_EmbeddedEXPFormat
        } //end if value !=null
    }

    /// <summary>
    /// Get the value from format.
    /// </summary>
    /// <param name="line">Format line.</param>
    /// <param name="entity">Entity.</param>
    /// <param name="wrapper">Wrapper.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    private object? GetValueFromFormat(MEXPFormatLine line, PO entity, EntityWrapper wrapper)
    {
        object? value = null;
        var key = line.Value;
        var type = line.Type;
        if (TYPE_XMLElement.Equals(type, StringComparison.Ordinal)
            || TYPE_XMLAttribute.Equals(type, StringComparison.Ordinal))
        {
            // XML Element
            value = wrapper.GetValueAsObject(key);
            s_log.Info("value=[" + value + "]");
        }
        else if (TYPE_ReferencedEXPFormat.Equals(type, StringComparison.Ordinal))
        {
            // Referenced Export Format. Get it from cache
            var referencedExpFormat = MEXPFormat.Get(GetContext(), line.EXP_EmbeddedFormat_ID, GetTransactionName());
            s_log.Info("referencedExpFormat = " + referencedExpFormat);
            // Find Record_ID by ???Value??? In fact by Columns set as Part Of Unique Index in Export Format!
            s_log.Info("Seach for XML Element = " + key);
            var referencedWrapper = wrapper.GetReference(key);
            s_log.Info("referencedNode = " + referencedWrapper);
            if (referencedWrapper is not null)
            {
                var embeddedEntity = FindEntityFromWrapper(referencedExpFormat, referencedWrapper);
                if (embeddedEntity is not null
                    && embeddedEntity.GetID() > 0)
                {
                    value = embeddedEntity.GetID();
                }

                s_log.Info("referenced Record_ID = " + value);
            }
            else
            {
                s_log.Info("NULL VALUE FOR " + key);
                value = null;
            }

            s_log.Info("value=[" + value + "]");
        }
        else if (TYPE_EmbeddedEXPFormat.Equals(line.Type, StringComparison.Ordinal))
        {
            if (entity.Is_Changed())
            {
                if (entity is DocAction)
                {
                    //	Java: entity.set_ValueOfColumn(I_C_Order.COLUMNNAME_DocStatus, MOrder.DOCSTATUS_Drafted);
                    entity.Set_ValueOfColumn(I_C_Order.COLUMNNAME_DocStatus, DocAction.STATUS_Drafted);
                    entity.Set_ValueOfColumn(I_C_Order.COLUMNNAME_Processing, false);
                    entity.Set_ValueOfColumn(I_C_Order.COLUMNNAME_Processed, false);
                }

                //	Java: entity.saveReplica(true);
                entity.SetReplication(true);
                entity.SaveEx();
            }
            else
            {
                return value;
            }

            // Embedded Export Format It is used for Parent-Son records like Order&OrderLine
            //get from cache
            var referencedExpFormat = MEXPFormat.Get(GetContext(), line.EXP_EmbeddedFormat_ID, GetTransactionName());
            s_log.Info("embeddedExpFormat = " + referencedExpFormat);

            // Skip View tables!
            if (MTable.Get(GetContext(), referencedExpFormat.AD_Table_ID)!.IsView())
            {
                // SKIP
            }
            else
            {
                var embeddedList = wrapper.GetChildren(key);
                if (embeddedList is not null)
                {
                    foreach (var embeddedWrapper in embeddedList)
                    {
                        //	Java declares PO and dereferences it below (a NullPointerException for an unmatched
                        //	reference), hence the null-forgiving operator.
                        PO embeddedEntity = BuildEntity(referencedExpFormat, embeddedWrapper, GetTransactionName())!;
                        s_log.Info("embeddedPo = " + embeddedEntity);
                        if (!embeddedEntity.Is_Changed())
                        {
                            s_log.Info("Object not changed = " + entity.ToString());
                        }
                        else
                        {
                            //	Java: embeddedEntity.saveReplica(true);
                            embeddedEntity.SetReplication(true);
                            embeddedEntity.SaveEx();
                        }
                    }
                }
            }
        }
        else
        {
            // Export Format Line is not one of the possible values...ERROR
            throw new AdempiereException("@EXPFormatLineNonValidType@");
        }

        return value;
    }

    /// <summary>
    /// Create wrapper.
    /// </summary>
    /// <param name="exportFormat">Export format.</param>
    /// <param name="entity">Entity.</param>
    /// <returns>The wrapper.</returns>
    private EntityWrapper CreateWrapper(MEXPFormat exportFormat, PO entity)
    {
        var wrapperToCreate = new EntityWrapper();
        wrapperToCreate.SetTableName(entity.Get_TableName());
        foreach (var exportFormatLine in exportFormat.GetFormatLines())
        {
            CreateWrapperFromLine(exportFormatLine, entity, wrapperToCreate);
        }

        return wrapperToCreate;
    }

    /// <summary>
    /// Create Wrapper from export format line.
    /// </summary>
    /// <param name="exportFormatLine">Export format line.</param>
    /// <param name="entity">Entity.</param>
    /// <param name="wrapper">Wrapper being built.</param>
    private void CreateWrapperFromLine(MEXPFormatLine exportFormatLine, PO entity, EntityWrapper wrapper)
    {
        if (TYPE_XMLElement.Equals(exportFormatLine.Type, StringComparison.Ordinal)
            || TYPE_XMLAttribute.Equals(exportFormatLine.Type, StringComparison.Ordinal))
        {
            // process single XML Attribute
            // Create new element
            s_log.Info("Format Line Search key: " + exportFormatLine.Value);
            if (exportFormatLine.AD_Column_ID == 0)
            {
                throw new AdempiereException(Msg.GetMsg(entity.GetCtx(), "EXPColumnMandatory"));
            }

            var column = MColumn.Get(entity.GetCtx(), exportFormatLine.AD_Column_ID);
            if (column is null)
            {
                throw new AdempiereException(Msg.GetMsg(entity.GetCtx(), "EXPColumnMandatory"));
            }

            if (column.IsVirtualColumn())
            {
                s_log.Info("This is Virtual Column!");
            }

            var value = entity.Get_Value(column.GetColumnName());
            if (value is null
                && TYPE_XMLAttribute.Equals(exportFormatLine.Type, StringComparison.Ordinal)
                && exportFormatLine.Get_ValueAsBoolean(X_EXP_FormatLine.COLUMNNAME_IsMandatory))
            {
                throw new AdempiereException(Msg.GetMsg(entity.GetCtx(), "EXPFieldMandatory"));
            }
            else
            {
                if (column.GetAD_Reference_ID() == DisplayType.Image
                    && TYPE_XMLElement.Equals(exportFormatLine.Type, StringComparison.Ordinal))
                {
                    //	Java: int imageId = ((Integer)value).intValue(); — a NullPointerException for a null value and a
                    //	ClassCastException for another type, as in Java.
                    var imageId = (int)value!;
                    // Read AD_Image
                    var image = new MImage(entity.GetCtx(), imageId, null);
                    if (image.AD_Image_ID > 0)
                    {
                        //	Java builds this child wrapper but never attaches it to the wrapper being created, so the
                        //	branch has no effect on the result beyond loading the image; it is kept as-is.
                        var childElement = new EntityWrapper();
                        childElement.SetTableName(I_AD_Image.Table_Name);
                        childElement.SetId(imageId);
                        childElement.SetUuid(image.Get_UUID());
                        childElement.SetValue(I_AD_Image.COLUMNNAME_Name, image.Name);
                        //	Description
                        if (!global::Compiere.Util.Util.IsEmpty(image.Description))
                        {
                            childElement.SetValue(I_AD_Image.COLUMNNAME_Description, image.Description);
                        }

                        if (!global::Compiere.Util.Util.IsEmpty(image.ImageURL))
                        {
                            childElement.SetValue(I_AD_Image.COLUMNNAME_ImageURL, image.ImageURL);
                        }

                        if (image.GetBinaryData() is not null && image.GetBinaryData()!.Length > 0)
                        {
                            childElement.SetValue(I_AD_Image.COLUMNNAME_BinaryData, image.GetBinaryData());
                        }
                    }
                }
                else
                {
                    wrapper.SetValue(column.GetColumnName(), entity.Get_Value(column.GetColumnName()));
                }
            }
        }
        else if (TYPE_EmbeddedEXPFormat.Equals(exportFormatLine.Type, StringComparison.Ordinal))
        {
            // get from cache
            var embeddedFormat = MEXPFormat.Get(entity.GetCtx(), exportFormatLine.EXP_EmbeddedFormat_ID,
                GetTransactionName());
            var tableEmbedded = MTable.Get(entity.GetCtx(), embeddedFormat.AD_Table_ID)!;
            s_log.Info("Table Embedded = " + tableEmbedded);

            var whereClause = new StringBuilder(entity.Get_KeyColumns()[0] + "=?");

            if (embeddedFormat.WhereClause is not null & !"".Equals(embeddedFormat.WhereClause))
            {
                whereClause.Append(" AND ").Append(embeddedFormat.WhereClause);
            }

            //	Java adds .setApplyAccessFilter(true); the ported Query has no access filter (see remarks), so the
            //	statement is the unfiltered one Java issues when the filter is off.
            foreach (var embeddedEntity in GetPOList(tableEmbedded, whereClause.ToString(),
                         new object?[] { entity.GetID() }, GetTransactionName()))
            {
                var child = CreateWrapper(embeddedFormat, embeddedEntity);
                wrapper.AddChild(exportFormatLine.Value, child);
            }
        }
        else if (TYPE_ReferencedEXPFormat.Equals(exportFormatLine.Type, StringComparison.Ordinal))
        {
            // process Referenced Export Format

            var embeddedFormatId = exportFormatLine.EXP_EmbeddedFormat_ID;
            //get from cache
            var referencedFormat = MEXPFormat.Get(entity.GetCtx(), embeddedFormatId, GetTransactionName());

            var tableEmbedded = MTable.Get(entity.GetCtx(), referencedFormat.AD_Table_ID)!;
            s_log.Info("Table Embedded = " + tableEmbedded);

            var whereClause = new StringBuilder(tableEmbedded.GetTableName() + "_ID =?");
            if (referencedFormat.WhereClause is not null & !"".Equals(referencedFormat.WhereClause))
            {
                whereClause.Append(" AND ").Append(referencedFormat.WhereClause);
            }

            string? columnName;
            if (exportFormatLine.AD_Column_ID != 0)
            {
                var column = MColumn.Get(entity.GetCtx(), exportFormatLine.AD_Column_ID);
                if (column.GetAD_Reference_ID() == DisplayType.Table
                    || column.GetAD_Reference_ID() == DisplayType.Search)
                {
                    columnName = column.GetColumnName();
                }
                else
                {
                    columnName = tableEmbedded.GetTableName() + "_ID";
                }
            }
            else
            {
                columnName = tableEmbedded.GetTableName() + "_ID";
            }

            var value = entity.Get_Value(columnName);
            if (value is not null)
            {
                List<PO> instances;
                var tableForGet = MTable.Get(GetContext(), tableEmbedded.GetTableName())!;
                //	Java: tableForGet.getAccessLevel().equals(MTable.ACCESSLEVEL_All) — the static comparison keeps the
                //	same result without dereferencing a nullable access level.
                if (string.Equals(tableForGet.GetAccessLevel(), ACCESSLEVEL_All, StringComparison.Ordinal)
                    || string.Equals(tableForGet.GetAccessLevel(), ACCESSLEVEL_SystemPlusClient, StringComparison.Ordinal))
                {
                    // SYSTEM records
                    //	Java adds .setApplyAccessFilter(true) to the second query only; neither is filtered here.
                    instances = GetPOList(tableEmbedded, whereClause.ToString(), new object?[] { value },
                        GetTransactionName());
                    // Tenant specific records
                    var tenantSpecificInstances = GetPOList(tableEmbedded, whereClause.ToString(),
                        new object?[] { value }, GetTransactionName());

                    instances.AddRange(tenantSpecificInstances);
                }
                else
                {
                    instances = GetPOList(tableEmbedded, whereClause.ToString(), new object?[] { value },
                        GetTransactionName());
                }

                //	Iterate
                if (instances.Count > 0)
                {
                    var reference = CreateWrapper(referencedFormat, instances[0]);
                    wrapper.SetReference(exportFormatLine.Value, reference);
                }
            }
        }
        else
        {
            throw new AdempiereException(Msg.GetMsg(entity.GetCtx(), "EXPUnknownLineType"));
        }
    }

    /// <summary>
    /// Reproduces <c>Query.list()</c> for a table whose PO class is only known at run time.
    /// </summary>
    /// <remarks>
    /// Java's <c>Query.list()</c> instantiates the rows through <c>MTable.getPO(ResultSet, trxName)</c>. The port's
    /// <c>Query.List&lt;T&gt;</c> requires a static PO type and cannot build the abstract <see cref="PO"/>, so the same
    /// <c>SELECT *</c> (including the where filter of <c>Query</c>) is executed here and each row is materialized with
    /// <see cref="MTable.GetPO(System.Data.Common.DbDataReader, string?)"/>.
    /// </remarks>
    /// <param name="table">Table.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="parameters">Bind parameters.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>The matching records, in query order.</returns>
    private static List<PO> GetPOList(MTable table, string? whereClause, IReadOnlyList<object?>? parameters,
        string? trxName)
    {
        var sql = new StringBuilder("SELECT * FROM ").Append(table.GetTableName());
        if (!global::Compiere.Util.Util.IsEmpty(whereClause))
        {
            sql.Append(" WHERE (").Append(whereClause).Append(')');
        }

        var list = new List<PO>();
        using var statement = DB.PrepareStatement(sql.ToString(), parameters, trxName);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            var po = table.GetPO(reader, trxName);
            if (po is not null)
            {
                list.Add(po);
            }
        }

        return list;
    }

    /// <summary>
    /// Reproduces <c>Class.cast(Object)</c>.
    /// </summary>
    /// <param name="clazz">Target class.</param>
    /// <param name="value">Value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="InvalidCastException">The value is not an instance of <paramref name="clazz"/>.</exception>
    private static object CastTo(Type clazz, object value)
        => clazz.IsInstanceOfType(value)
            ? value
            : throw new InvalidCastException("Cannot cast " + value.GetType() + " to " + clazz);

    /// <summary>
    /// Java's <c>Exception.getLocalizedMessage()</c>.
    /// </summary>
    /// <param name="exception">Exception.</param>
    /// <returns>The translated message for <see cref="AdempiereException"/>, its message otherwise.</returns>
    private static string? GetLocalizedMessage(Exception exception)
        => exception is AdempiereException adempiereException ? adempiereException.GetLocalizedMessage() : exception.Message;
}
