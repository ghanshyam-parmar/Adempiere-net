using System.Xml;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Pipo.Handler;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Pipo;

/// <summary>
/// Generic handler that exports a PO of any table (and, in Java, imports the matching <c>GenericPO_*</c> element).
/// Port of <c>org.adempiere.pipo.handler.GenericPOHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>javax.xml.transform.sax.TransformerHandler</c>
/// → <see cref="XmlWriter"/> (see <see cref="AbstractElementHandler"/>).</item>
/// <item><c>org.xml.sax.helpers.AttributesImpl</c> → <see cref="Dictionary{TKey,TValue}"/> of attribute name to value:
/// the SAX attribute bag is only ever built (<c>addAttribute</c>/<c>clear</c>/<c>setAttributes</c>) and then handed to the
/// writer, which the port does by writing the name/value pairs into the <see cref="XmlWriter"/>.</item>
/// <item><c>POInfo.getPOInfo(ctx, tableName, trxName)</c> is not on the port's <see cref="POInfo"/>, which is keyed by
/// table id: the id is resolved with <see cref="MTable.GetTableID(string?)"/> first (see <see cref="GetPOInfo"/>).</item>
/// <item><c>MTree</c> is not ported. The three things this handler reads from it are replaced with generic queries over
/// the same tables (the "generic Query where a model is absent" rule):
/// <c>MTree.get</c> → <see cref="GetTree"/> (a <see cref="GenericPO"/> on <c>AD_Tree</c>),
/// <c>MTree.hasTree</c> → <see cref="HasTree"/> (<c>SELECT DISTINCT AD_Table_ID FROM AD_Tree</c>, which is what
/// <c>MTree.fillUserTables</c> reads), and <c>MTree.getDefaultTreeIdFromTableId</c> →
/// <see cref="GetDefaultTreeIdFromTableId(int,int,int,string?)"/> (the Java SQL, including the <c>C_Element</c> filter).
/// <c>MTree.getNodeTableName</c> is reproduced by <see cref="GetNodeTableName(GenericPO)"/> with the Java tree-type
/// suffix table.</item>
/// <item><c>Query.list()</c> for an arbitrary table: the port's <see cref="Query.List{T}"/> instantiates a PO through a
/// public <c>(ctx, reader, trxName)</c> constructor, which only generated classes have (and <see cref="GenericPO"/>'s
/// reader constructor also takes the table name). The same SELECT/reader loop is therefore written out in
/// <see cref="ListPOs"/>, which builds <see cref="GenericPO"/> rows exactly like <c>MTable.getPO(DbDataReader)</c>.</item>
/// <item><c>X_AD_Table.ACCESSLEVEL_SystemOnly</c> → <see cref="MTable.ACCESSLEVEL_SystemOnly"/> (same value <c>"4"</c>;
/// the generated C# X_AD_Table does not emit the constant).</item>
/// <item>Java's uncaught <c>POSaveFailedException</c> wrapper: the class is not ported, its ancestor
/// <see cref="AdempiereException"/> is thrown instead (the same statement the import caller catches as an
/// <c>AdempiereException</c>).</item>
/// <item><c>entity.get_ValueAsInt(String)</c> is only exposed by index on the port's <see cref="PO"/>; the column index
/// is resolved first (see the helpers of <see cref="CreateParent"/>).</item>
/// </list>
/// The companion types of this handler are ported alongside it (<see cref="Element"/>, <see cref="ElementHandler"/>,
/// <see cref="AttributeFiller"/>, <see cref="PoFiller"/>); this class supplies the three <see cref="ElementHandler"/>
/// members (<see cref="StartElement"/>, <see cref="EndElement"/>, <see cref="Create"/>).
/// </remarks>
public class GenericPOHandler : AbstractElementHandler
{
    private readonly List<string?> list = [];

    private readonly AttributeFiller customValues = new(new Dictionary<string, string>(StringComparer.Ordinal));

    /// <summary>Table name attribute (static values).</summary>
    public const string TABLE_NAME_TAG = "TableNameTag";

    /// <summary>Table id attribute.</summary>
    public const string TABLE_ID_TAG = "TableIdTag";

    /// <summary>Record id attribute.</summary>
    public const string RECORD_ID_TAG = "RecordIdTag";

    /// <summary>Element tag name prefix.</summary>
    public const string TAG_Name = "GenericPO";

    /// <summary>SysConfig flag that enables the translation export.</summary>
    public const string HANDLE_TRANSLATION_FLAG = "2PACK_HANDLE_TRANSLATIONS";

    /// <summary>Tag for a column element.</summary>
    public const string Column_TAG_Name = TAG_Name + "_" + I_AD_Column.Table_Name;

    /// <summary>Attribute: ignore the row when saving fails on import.</summary>
    public const string IGNORE_WHEN_SAVE_ERROR = "Ignore_When_Save_Error";

    /// <summary>Attribute: ignore the row when a mandatory reference is missing.</summary>
    public const string IGNORE_WHEN_MISSING_MANDATORY_REFERENCE = "Ignore_When_Missing_Mandatory_Reference";

    /// <summary>Attribute holding the before-save class name.</summary>
    public const string IMPORT_HANDLER_CLASS_NAME = "ImportClassNameHandler";

    /// <summary>Add a string value to set for export.</summary>
    /// <param name="key">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    protected void AddStringValue(string key, string? value) => customValues.AddString(key, value);

    /// <summary>Add a boolean value for export.</summary>
    /// <param name="key">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    protected void AddBooleanValue(string key, bool value) => customValues.AddBoolean(key, value);

    /// <summary>Add an integer to export.</summary>
    /// <param name="key">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    protected void AddIntValue(string key, int value) => customValues.AddInt(key, value);

    /// <summary>Add a long value to export.</summary>
    /// <param name="key">Attribute name.</param>
    /// <param name="value">Attribute value.</param>
    protected void AddLongValue(string key, long value) => customValues.AddLong(key, value);

    /// <summary>Clean the default values.</summary>
    protected void CleanValues() => customValues.CleanValues();

    /// <summary>Set the import class name handler (a class extending this handler).</summary>
    /// <param name="className">Class name.</param>
    public void SetImportHandlerClassName(string className) => AddStringValue(IMPORT_HANDLER_CLASS_NAME, className);

    /// <summary>Set whether a row is ignored when saving the import fails.</summary>
    /// <param name="ignore">Ignore flag.</param>
    public void SetIgnoreWhenSaveError(bool ignore) => AddBooleanValue(IGNORE_WHEN_SAVE_ERROR, ignore);

    /// <summary>Set whether a row is ignored when a mandatory parent is missing on import.</summary>
    /// <param name="ignore">Ignore flag.</param>
    public void SetIgnoreWhenMissingMandatoryReference(bool ignore)
        => AddBooleanValue(IGNORE_WHEN_MISSING_MANDATORY_REFERENCE, ignore);

    /// <summary>Handle the start of an element on import.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void StartElement(IDictionary<string, object?> ctx, Element element)
    {
        var elementValue = element.GetElementValue();
        var atts = element.Attributes;
        var tableName = GetStringValue(atts, TABLE_NAME_TAG);
        log.Info(elementValue + " " + tableName);
        //	Get UUID
        var uuid = GetUUIDValue(atts, tableName ?? "");
        if (global::Compiere.Util.Util.IsEmpty(uuid) || global::Compiere.Util.Util.IsEmpty(tableName))
        {
            element.Skip = true;
            return;
        }

        //	Fill attributes
        var poInfo = GetPOInfo(ctx, tableName!, GetTrxName(ctx));
        var keyColumnName = poInfo.GetKeyColumnName();
        var recordId = 0;
        //	Get Record Id
        if (!global::Compiere.Util.Util.IsEmpty(keyColumnName))
        {
            recordId = GetIdFromUUID(ctx, tableName!, uuid);
        }

        //	Java's MTable.getPO never returns null here (recordId &lt;= 0 creates a new PO).
        PO entity;
        //	Multi-Key
        if (poInfo.HasKeyColumn())
        {
            entity = GetCreatePO(ctx, tableName!, recordId, GetTrxName(ctx))!;
        }
        else
        {
            entity = GetCreatePOForMultyKey(ctx, poInfo, atts, GetTrxName(ctx));
        }

        //	Validate update time
        var importTime = GetLastUpdatedTime(atts);
        long currentPOTime = 0;
        if (entity.Get_ValueAsDateTime(entity.GetColumnIndex("Updated")) is { } updated)
        {
            currentPOTime = new DateTimeOffset(updated).ToUnixTimeMilliseconds();
        }

        //	Validate update time
        if (!string.Equals(Env.GetContext(ctx, "UpdateMode"), "Y", StringComparison.Ordinal))
        {
            //	Validate it
            if (importTime > 0
                && currentPOTime >= importTime
                && !entity.Is_New())
            {
                element.Skip = true;
                return;
            }
        }

        int backupId;
        string objectStatus;
        if (recordId > 0)
        {
            backupId = CopyRecord(ctx, poInfo.GetTableName()!, entity);
            objectStatus = "Update";
        }
        else
        {
            objectStatus = "New";
            backupId = 0;
        }

        //	Load filler
        var filler = new PoFiller(entity, atts);
        entity.SetIsDirectLoad(true);
        for (var index = 0; index < poInfo.GetColumnCount(); index++)
        {
            //	No SQL
            if (poInfo.IsVirtualColumn(index))
            {
                continue;
            }

            //	No Key if it is a major Official ID
            if (poInfo.IsKey(index))
            {
                if (entity.GetID() > PackOut.MAX_OFFICIAL_ID)
                {
                    continue;
                }
            }

            //	No Encrypted
            if (poInfo.IsEncrypted(index))
            {
                continue;
            }

            var columnName = poInfo.GetColumnName(index);
            if (columnName is null)
            {
                continue;
            }

            //	No user log
            if (columnName == I_AD_Element.COLUMNNAME_Created
                || columnName == I_AD_Element.COLUMNNAME_CreatedBy
                || columnName == I_AD_Element.COLUMNNAME_Updated
                || columnName == I_AD_Element.COLUMNNAME_UpdatedBy
                || columnName == I_AD_Element.COLUMNNAME_AD_Client_ID
                || columnName == I_AD_Element.COLUMNNAME_AD_Org_ID)
            {
                continue;
            }

            //	Verify reference
            if (IsLookup(poInfo.GetColumnDisplayType(index)))
            {
                var parentNameUuid = GetUUIDAttribute(columnName);
                var referenceUuid = atts.HasAttribute(parentNameUuid) ? atts.GetAttribute(parentNameUuid) : null;
                if (!global::Compiere.Util.Util.IsEmpty(referenceUuid))
                {
                    var parentTableName = GetParentTableName(ctx, poInfo.GetAD_Column_ID(columnName),
                        poInfo.GetColumnDisplayType(index));
                    if (!global::Compiere.Util.Util.IsEmpty(parentTableName))
                    {
                        var foreignId = GetParentId(ctx, parentTableName!, referenceUuid!);
                        if (foreignId > 0)
                        {
                            entity.Set_ValueOfColumn(columnName, foreignId);
                        }
                        else if (poInfo.IsColumnMandatory(index)
                                 && GetBooleanValue(atts, IGNORE_WHEN_MISSING_MANDATORY_REFERENCE))
                        {
                            element.Skip = true;
                            return;
                        }

                        continue;
                    }
                }
            }

            //	Multi-Key UUID
            if (columnName == I_AD_Element.COLUMNNAME_UUID
                && !poInfo.HasKeyColumn())
            {
                if (!global::Compiere.Util.Util.IsEmpty(entity.Get_UUID()))
                {
                    continue;
                }
            }

            //	Add Standard
            filler.SetAttribute(columnName);
        }

        //	For tree node
        var treeUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Tree_ID))
            ? atts.GetAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Tree_ID))
            : null;
        var treeType = atts.HasAttribute(I_AD_Tree.COLUMNNAME_TreeType)
            ? atts.GetAttribute(I_AD_Tree.COLUMNNAME_TreeType)
            : null;
        var treeTableUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Table_ID))
            ? atts.GetAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Table_ID))
            : null;
        var sourceUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Node_ID))
            ? atts.GetAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Node_ID))
            : null;
        var parentUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Parent_ID))
            ? atts.GetAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Parent_ID))
            : null;
        if (!global::Compiere.Util.Util.IsEmpty(treeUuid))
        {
            var treeId = GetIdFromUUID(ctx, I_AD_Tree.Table_Name, treeUuid);
            var parentId = GetIdFromNodeUUID(ctx, tableName!, parentUuid);
            string? parentTableName;
            if (treeId > 0)
            {
                var tree = GetTree(ctx, treeId, GetTrxName(ctx));
                var sourceTable = MTable.Get(ctx, GetTreeAD_Table_ID(tree));
                parentTableName = sourceTable?.GetTableName();
            }
            else
            {
                var treeTableId = GetIdFromUUID(ctx, I_AD_Table.Table_Name, treeTableUuid);
                parentTableName = MTable.GetTableName(ctx, treeTableId);
                treeId = GetDefaultTreeIdFromTableId(Env.GetAD_Client_ID(ctx), treeTableId, treeType,
                    GetTrxName(ctx));
            }

            var nodeId = GetIdFromUUID(ctx, parentTableName!, sourceUuid);
            entity.Set_ValueOfColumn(I_AD_Tree.COLUMNNAME_AD_Tree_ID, treeId);
            entity.Set_ValueOfColumn(I_AD_TreeNode.COLUMNNAME_Node_ID, nodeId);
            entity.Set_ValueOfColumn(I_AD_TreeNode.COLUMNNAME_Parent_ID, parentId);
        }

        //	Save
        try
        {
            BeforeSave(entity);
            try
            {
                entity.SaveEx(GetTrxName(ctx));
            }
            catch (Exception e)
            {
                if (GetBooleanValue(atts, IGNORE_WHEN_SAVE_ERROR))
                {
                    element.Skip = true;
                    log.Warning("Ignored Entity: " + tableName + " - " + entity + " - Error: " + e.Message);
                    return;
                }

                throw;
            }

            var originalId = entity.GetID();
            if (!poInfo.HasKeyColumn())
            {
                if (tableName!.EndsWith("_Trl", StringComparison.Ordinal))
                {
                    originalId = entity.Get_ValueAsInt(entity.GetColumnIndex(
                        tableName!.Replace("_Trl", "", StringComparison.Ordinal) + "_ID"));
                }
                else
                {
                    var table = MTable.Get(ctx, tableName);
                    if (table is not null)
                    {
                        foreach (var keyColumn in table.GetKeyColumns())
                        {
                            originalId = entity.Get_ValueAsInt(entity.GetColumnIndex(keyColumn));
                            if (originalId > 0)
                            {
                                break;
                            }
                        }
                    }
                }
            }

            RecordLog(ctx, 1, entity.Get_ValueAsString(I_AD_Element.COLUMNNAME_UUID), GetTagName(entity),
                originalId, backupId, objectStatus, I_AD_EntityType.Table_Name, I_AD_EntityType.Table_ID);
            //	After Save
            AfterSave(entity);
        }
        catch (Exception e)
        {
            if (backupId > 0)
            {
                RecordLog(ctx, 0, entity.Get_ValueAsString(I_AD_Element.COLUMNNAME_UUID), GetTagName(entity),
                    backupId, backupId, objectStatus, I_AD_EntityType.Table_Name, I_AD_EntityType.Table_ID);
            }

            //	Java: throw new POSaveFailedException(e) - not ported, its ancestor is thrown (see remarks).
            throw new AdempiereException(e);
        }
    }

    /// <summary>
    /// Get the default tree id from a table id (can be found in cache).
    /// </summary>
    /// <param name="clientId">Client id.</param>
    /// <param name="tableId">Table id.</param>
    /// <param name="treeType">Optional tree type filter.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The tree id, or -1.</returns>
    public static int GetDefaultTreeIdFromTableId(int clientId, int tableId, string? treeType, string? trxName)
    {
        if (tableId <= 0)
        {
            return -1;
        }

        //
        var whereClause = "";
        //	Valid Element
        if (!global::Compiere.Util.Util.IsEmpty(treeType))
        {
            whereClause = " AND TreeType = '" + treeType + "'";
        }

        var sql = "SELECT tr.AD_Tree_ID "
                  + "FROM AD_Tree tr "
                  + "WHERE tr.AD_Client_ID = ? "
                  + "AND tr.AD_Table_ID = ? "
                  + "AND tr.IsActive='Y' "
                  + whereClause
                  + "ORDER BY tr.IsDefault DESC";
        //	Get Tree
        return DB.GetSQLValue(trxName, sql, clientId, tableId);
    }

    /// <summary>Before-save trigger.</summary>
    /// <param name="entity">Entity being saved.</param>
    protected virtual void BeforeSave(PO entity)
    {
        //
    }

    /// <summary>After-save trigger.</summary>
    /// <param name="entity">Entity that was saved.</param>
    protected virtual void AfterSave(PO entity)
    {
        //
    }

    /// <summary>Handle the end of an element on import (nothing to do).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="element">Parsed element.</param>
    public override void EndElement(IDictionary<string, object?> ctx, Element element)
    {
    }

    /// <summary>Create the element with parents included by default.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public override void Create(IDictionary<string, object?> ctx, XmlWriter document)
        => Create(ctx, document, null, true, null);

    /// <summary>Create the element for a PO without parents.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity to export.</param>
    public void Create(IDictionary<string, object?> ctx, XmlWriter document, PO entity)
        => Create(ctx, document, entity, false, null);

    /// <summary>Create the element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity to export.</param>
    /// <param name="includeParents">Whether the referenced parents are exported first.</param>
    /// <param name="excludedParentList">Parent table names that must not be exported.</param>
    public void Create(IDictionary<string, object?> ctx, XmlWriter document, PO? entity, bool includeParents,
        List<string>? excludedParentList)
        => Create(ctx, document, entity, includeParents, excludedParentList, isFromParent: false);

    /// <summary>Create the element, including the parent flag.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity to export.</param>
    /// <param name="includeParents">Whether the referenced parents are exported first.</param>
    /// <param name="excludedParentList">Parent table names that must not be exported.</param>
    /// <param name="isFromParent">Whether this call comes from the parent recursion.</param>
    private void Create(IDictionary<string, object?> ctx, XmlWriter document, PO? entity, bool includeParents,
        List<string>? excludedParentList, bool isFromParent)
    {
        var tableId = 0;
        string? tableName = null;
        var recordId = 0;
        if (entity is not null)
        {
            tableId = entity.Get_Table_ID();
            tableName = entity.Get_TableName();
            recordId = entity.GetID();
        }
        else
        {
            tableId = Env.GetContextAsInt(ctx, TABLE_ID_TAG);
            recordId = Env.GetContextAsInt(ctx, RECORD_ID_TAG);
        }

        if (tableId <= 0)
        {
            return;
        }

        //	Instance PO
        entity ??= GetCreatePO(ctx, tableId, recordId, null);
        entity ??= GetCreatePO(ctx, tableName!, recordId, null);
        if (entity is null)
        {
            return;
        }

        //	Validate if it was processed
        var key = entity.Get_UUID();
        if (list.Contains(key))
        {
            return;
        }

        list.Add(key);
        //	Create parents
        if (includeParents)
        {
            CreateParent(ctx, document, entity, excludedParentList);
        }

        var defaultAttributes = customValues.GetAttributes();
        var atts = CreateBinding(ctx, entity, defaultAttributes);
        if (atts is not null)
        {
            WriteElement(document, GetTagName(entity), atts);
        }

        //	Create translation
        CreateTranslation(ctx, document, entity);
        //	Create Node
        CreateTreeNode(ctx, document, entity);
        if (!isFromParent)
        {
            customValues.CleanValues();
        }
    }

    /// <summary>Create the parents found through the lookup columns.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity being exported.</param>
    /// <param name="excludedParentList">Parent table names that must not be exported.</param>
    private void CreateParent(IDictionary<string, object?> ctx, XmlWriter document, PO entity,
        List<string>? excludedParentList)
    {
        var poInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID());
        for (var index = 0; index < poInfo.GetColumnCount(); index++)
        {
            //	No SQL
            if (poInfo.IsVirtualColumn(index))
            {
                continue;
            }

            //	No Encrypted
            if (poInfo.IsEncrypted(index))
            {
                continue;
            }

            var columnName = poInfo.GetColumnName(index);
            if (columnName is null)
            {
                continue;
            }

            //	No user log
            if (columnName == I_AD_Element.COLUMNNAME_Created
                || columnName == I_AD_Element.COLUMNNAME_CreatedBy
                || columnName == I_AD_Element.COLUMNNAME_Updated
                || columnName == I_AD_Element.COLUMNNAME_UpdatedBy
                || columnName == I_AD_Element.COLUMNNAME_AD_Client_ID
                || columnName == I_AD_Element.COLUMNNAME_AD_Org_ID)
            {
                continue;
            }

            var parentTableName = GetParentTableName(ctx, poInfo.GetAD_Column_ID(columnName),
                poInfo.GetColumnDisplayType(index));
            if (global::Compiere.Util.Util.IsEmpty(parentTableName))
            {
                continue;
            }

            var referenceId = entity.Get_ValueAsInt(entity.GetColumnIndex(columnName));
            if (referenceId <= 0)
            {
                continue;
            }

            //	Verify Exclusion
            if (excludedParentList is not null)
            {
                if (excludedParentList.Contains(parentTableName!))
                {
                    continue;
                }
            }

            var parentEntity = MTable.Get(ctx, parentTableName)!.GetPO(referenceId, null);
            if (parentEntity is null
                || parentEntity.GetID() <= 0)
            {
                continue;
            }

            //	Validate Access Level
            if (!IsValidAccess(MTable.Get(ctx, entity.Get_Table_ID())!.GetAccessLevel() ?? "",
                    MTable.Get(ctx, parentEntity.Get_Table_ID())!.GetAccessLevel() ?? "",
                    entity.GetAD_Client_ID() == parentEntity.GetAD_Client_ID()))
            {
                continue;
            }

            //	For others
            Create(ctx, document, parentEntity, true, excludedParentList, isFromParent: true);
        }
    }

    /// <summary>Validate the access level of a parent.</summary>
    /// <param name="accessLevel">Access level of the entity.</param>
    /// <param name="parentAccessLevel">Access level of the parent.</param>
    /// <param name="isSameClient">Whether both rows belong to the same client.</param>
    /// <returns>Whether the parent may be exported.</returns>
    private static bool IsValidAccess(string accessLevel, string parentAccessLevel, bool isSameClient)
    {
        //	Is same client
        if (isSameClient)
        {
            return true;
        }

        //	Validate system
        if (parentAccessLevel == MTable.ACCESSLEVEL_SystemOnly
            && accessLevel != MTable.ACCESSLEVEL_SystemOnly)
        {
            return false;
        }

        //	Ok
        return true;
    }

    /// <summary>Get the element tag name of a PO.</summary>
    /// <param name="entity">Entity.</param>
    /// <returns>The tag name.</returns>
    private static string GetTagName(PO entity) => TAG_Name + "_" + entity.Get_TableName();

    /// <summary>Create a PO from a table name and record id.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="recordId">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The PO, or <see langword="null"/>.</returns>
    private static PO? GetCreatePO(IDictionary<string, object?> ctx, string tableName, int recordId, string? trxName)
        => MTable.Get(ctx, tableName)?.GetPO(recordId, trxName);

    /// <summary>Create a PO from a table id and record id.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableId">Table id.</param>
    /// <param name="recordId">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The PO, or <see langword="null"/>.</returns>
    private static PO? GetCreatePO(IDictionary<string, object?> ctx, int tableId, int recordId, string? trxName)
        => MTable.Get(ctx, tableId)?.GetPO(recordId, trxName);

    /// <summary>Create a PO for a multi-key record.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="poInfo">Table metadata.</param>
    /// <param name="atts">Attributes of the element.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The existing or new PO.</returns>
    private PO GetCreatePOForMultyKey(IDictionary<string, object?> ctx, POInfo poInfo, XmlElement atts,
        string? trxName)
    {
        var table = MTable.Get(ctx, poInfo.GetTableName())!;
        var uuid = GetUUIDValue(atts, poInfo.GetTableName()!);
        var entity = MTable.Get(ctx, poInfo.GetTableName()!)!.GetPO("UUID = ?", [uuid], trxName);
        if (entity is null)
        {
            var parameters = new List<object?>();
            var keyColumnNamesForWhereClause = new System.Text.StringBuilder();
            foreach (var keyColumn in table.GetKeyColumns())
            {
                if (keyColumnNamesForWhereClause.Length > 0)
                {
                    keyColumnNamesForWhereClause.Append(" AND ");
                }

                keyColumnNamesForWhereClause.Append(keyColumn).Append(" = ?");
                var parentUuid = GetUUIDValue(atts, keyColumn);
                if (!global::Compiere.Util.Util.IsEmpty(parentUuid))
                {
                    var parentTableName = GetParentTableName(ctx, poInfo.GetAD_Column_ID(keyColumn),
                        poInfo.GetColumnDisplayType(poInfo.GetColumnIndex(keyColumn)));
                    if (global::Compiere.Util.Util.IsEmpty(parentTableName))
                    {
                        //	For tree
                        var treeUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Tree_ID))
                            ? atts.GetAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Tree_ID))
                            : null;
                        var treeType = atts.HasAttribute(I_AD_Tree.COLUMNNAME_TreeType)
                            ? atts.GetAttribute(I_AD_Tree.COLUMNNAME_TreeType)
                            : null;
                        var treeTableUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Table_ID))
                            ? atts.GetAttribute(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Table_ID))
                            : null;
                        var sourceUuid = atts.HasAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Node_ID))
                            ? atts.GetAttribute(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Node_ID))
                            : null;
                        if (!global::Compiere.Util.Util.IsEmpty(treeUuid)
                            && !global::Compiere.Util.Util.IsEmpty(sourceUuid))
                        {
                            var treeId = GetIdFromUUID(ctx, I_AD_Tree.Table_Name, treeUuid);
                            if (treeId > 0)
                            {
                                var tree = GetTree(ctx, treeId, GetTrxName(ctx));
                                var sourceTable = MTable.Get(ctx, GetTreeAD_Table_ID(tree));
                                parentTableName = sourceTable?.GetTableName();
                            }
                            else
                            {
                                var treeTableId = GetIdFromUUID(ctx, I_AD_Table.Table_Name, treeTableUuid);
                                parentTableName = MTable.GetTableName(ctx, treeTableId);
                                treeId = GetDefaultTreeIdFromTableId(Env.GetAD_Client_ID(ctx), treeTableId,
                                    treeType, GetTrxName(ctx));
                            }

                            var nodeId = GetIdFromUUID(ctx, parentTableName!, sourceUuid);
                            if (nodeId <= 0)
                            {
                                continue;
                            }
                        }
                        else
                        {
                            continue;
                        }
                    }

                    var parentId = GetIdFromUUID(ctx, parentTableName!, parentUuid);
                    parameters.Add(parentId);
                }
                else
                {
                    var filler = new PoFiller(poInfo, atts);
                    parameters.Add(filler.GetValueFromType(keyColumn));
                }
            }

            entity = MTable.Get(ctx, poInfo.GetTableName()!)!.GetPO(keyColumnNamesForWhereClause.ToString(),
                [.. parameters], trxName);
        }

        //	Create by default
        return entity ?? new GenericPO(poInfo.GetTableName()!, ctx, -1, trxName);
    }

    /// <summary>Create the export attributes of a PO.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="entity">Entity.</param>
    /// <param name="defaultAttributes">Attributes filled by the handler before the export.</param>
    /// <returns>The attribute bag, or <see langword="null"/>.</returns>
    private Dictionary<string, string>? CreateBinding(IDictionary<string, object?> ctx, PO entity,
        Dictionary<string, string>? defaultAttributes)
    {
        var atts = defaultAttributes is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(defaultAttributes, StringComparer.Ordinal);
        //	Fill attributes
        var poInfo = POInfo.GetPOInfo(entity.GetCtx(), entity.Get_Table_ID());
        var filler = new AttributeFiller(atts, entity);
        filler.AddUUID();
        filler.AddString(TABLE_NAME_TAG, entity.Get_TableName());
        filler.AddInt(TABLE_ID_TAG, entity.Get_Table_ID());
        //	Add last updated time
        filler.AddLastUpdatedTime();
        for (var index = 0; index < poInfo.GetColumnCount(); index++)
        {
            //	No SQL
            if (poInfo.IsVirtualColumn(index))
            {
                continue;
            }

            //	No Key if it is a major Official ID
            if (poInfo.IsKey(index) && entity.GetID() > PackOut.MAX_OFFICIAL_ID)
            {
                continue;
            }

            //	No Encrypted
            if (poInfo.IsEncrypted(index))
            {
                continue;
            }

            var columnName = poInfo.GetColumnName(index);
            if (columnName is null)
            {
                continue;
            }

            //	No user log
            if (columnName == I_AD_Element.COLUMNNAME_Created
                || columnName == I_AD_Element.COLUMNNAME_CreatedBy
                || columnName == I_AD_Element.COLUMNNAME_Updated
                || columnName == I_AD_Element.COLUMNNAME_UpdatedBy
                || columnName == I_AD_Element.COLUMNNAME_AD_Client_ID
                || columnName == I_AD_Element.COLUMNNAME_AD_Org_ID)
            {
                continue;
            }

            //
            filler.Add(columnName);
            var foreignUuid = GetParentUuid(ctx, poInfo.GetAD_Column_ID(columnName),
                poInfo.GetColumnDisplayType(index), columnName, entity);
            if (!global::Compiere.Util.Util.IsEmpty(foreignUuid))
            {
                filler.AddString(GetUUIDAttribute(columnName), foreignUuid);
            }

            //	For Tree Node Tables
            if (columnName == I_AD_Tree.COLUMNNAME_AD_Tree_ID)
            {
                var treeId = entity.Get_ValueAsInt(entity.GetColumnIndex(columnName));
                if (treeId > 0)
                {
                    var nodeId = entity.Get_ValueAsInt(entity.GetColumnIndex(I_AD_TreeNode.COLUMNNAME_Node_ID));
                    var parentId = entity.Get_ValueAsInt(entity.GetColumnIndex(I_AD_TreeNode.COLUMNNAME_Parent_ID));
                    var tree = GetTree(ctx, treeId, null);
                    var sourceTable = MTable.Get(ctx, GetTreeAD_Table_ID(tree));
                    var sourceUuid = GetUUIDFromId(ctx, sourceTable!.GetTableName()!, nodeId);
                    var parentUuid = GetUUIDFromNodeId(ctx, entity.Get_TableName()!, treeId, parentId);
                    //	Set
                    filler.AddString(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Node_ID), sourceUuid);
                    filler.AddString(GetUUIDAttribute(I_AD_TreeNode.COLUMNNAME_Parent_ID), parentUuid);
                    filler.AddString(GetUUIDAttribute(I_AD_Tree.COLUMNNAME_AD_Table_ID), sourceTable.Get_UUID());
                    filler.AddString(I_AD_Tree.COLUMNNAME_TreeType, GetTreeType(tree));
                }
            }
        }

        //	Return attributes
        return atts;
    }

    /// <summary>Verify whether a column is eligible for a parent.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="columnId">AD_Column_ID.</param>
    /// <param name="displayType">Display type.</param>
    /// <returns>The parent table name, or <see langword="null"/>.</returns>
    private static string? GetParentTableName(IDictionary<string, object?> ctx, int columnId, int displayType)
    {
        if (!IsLookup(displayType))
        {
            return null;
        }

        //	Validate list
        if (DisplayType.List == displayType)
        {
            return I_AD_Ref_List.Table_Name;
        }

        //	Validate account
        if (DisplayType.Account == displayType)
        {
            return I_C_ValidCombination.Table_Name;
        }

        //	Validate Location Address
        if (DisplayType.Location == displayType)
        {
            return I_C_Location.Table_Name;
        }

        //	Validate Locator Warehouse
        if (DisplayType.Locator == displayType)
        {
            return I_M_Locator.Table_Name;
        }

        //	Create Parent
        var info = MLookupFactory.GetLookupInfo(ctx, 0, columnId, displayType);
        if (info is null)
        {
            return null;
        }

        //	Default
        return info.TableName;
    }

    /// <summary>Whether the display type is a lookup (including account/location/locator/attribute).</summary>
    /// <param name="displayType">Display type.</param>
    /// <returns>Whether it is a lookup.</returns>
    private static bool IsLookup(int displayType)
        => DisplayType.IsLookup(displayType)
           || DisplayType.Account == displayType
           || DisplayType.Location == displayType
           || DisplayType.Locator == displayType
           || DisplayType.PAttribute == displayType;

    /// <summary>Get the parent UUID of a lookup column.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="columnId">AD_Column_ID.</param>
    /// <param name="displayType">Display type.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="entity">Entity.</param>
    /// <returns>The parent UUID, or <see langword="null"/>.</returns>
    private string? GetParentUuid(IDictionary<string, object?> ctx, int columnId, int displayType, string columnName,
        PO entity)
    {
        var parentTableName = GetParentTableName(ctx, columnId, displayType);
        if (global::Compiere.Util.Util.IsEmpty(parentTableName))
        {
            return null;
        }

        var foreignId = entity.Get_ValueAsInt(entity.GetColumnIndex(columnName));
        //	Add UUID reference
        var referenceUuid = GetUUIDFromId(ctx, parentTableName!, foreignId);
        //
        if (global::Compiere.Util.Util.IsEmpty(referenceUuid))
        {
            return null;
        }

        //	Default
        return referenceUuid;
    }

    /// <summary>Get a parent id from a UUID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="parentTableName">Parent table name.</param>
    /// <param name="uuid">Parent UUID.</param>
    /// <returns>The parent id, or -1.</returns>
    private int GetParentId(IDictionary<string, object?> ctx, string parentTableName, string uuid)
    {
        if (global::Compiere.Util.Util.IsEmpty(parentTableName))
        {
            return -1;
        }

        //	Get
        return GetIdFromUUID(ctx, parentTableName, uuid);
    }

    /// <summary>Create the translations of a PO.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity.</param>
    public void CreateTranslation(IDictionary<string, object?> ctx, XmlWriter document, PO entity)
    {
        if (!MSysConfig.GetBooleanValue(HANDLE_TRANSLATION_FLAG, false))
        {
            return;	//	translation import option is disabled
        }

        //	Validate table
        var tableName = entity.Get_TableName() + "_Trl";
        //	Verify if Table Exists
        var table = MTable.Get(ctx, tableName);
        if (table is null
            || global::Compiere.Util.Util.IsEmpty(table.GetTableName()))
        {
            return;
        }

        //	Where clause
        var whereClause = entity.Get_TableName() + "_ID = ? "
                          + "AND EXISTS(SELECT 1 FROM AD_Language l "
                          + "WHERE l.AD_Language = " + tableName + ".AD_Language "
                          + "AND l.IsSystemLanguage = ? "
                          + "AND l.IsBaseLanguage = ?)";
        //	Export
        var translationList = ListPOs(ctx, tableName, whereClause, [entity.GetID(), true, false]);
        //	Create
        foreach (var translation in translationList)
        {
            Create(ctx, document, translation, false, null, isFromParent: true);
        }
    }

    /// <summary>Create the tree node of a PO.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    /// <param name="entity">Entity.</param>
    public void CreateTreeNode(IDictionary<string, object?> ctx, XmlWriter document, PO entity)
    {
        var tableId = entity.Get_Table_ID();
        if (!HasTree(ctx, tableId))
        {
            return;
        }

        var treeId = GetDefaultTreeIdFromTableId(entity.GetAD_Client_ID(), tableId,
            entity.Get_ValueAsInt(entity.GetColumnIndex(I_C_ElementValue.COLUMNNAME_C_Element_ID)), null);
        if (treeId < 0)
        {
            return;
        }

        var tree = GetTree(ctx, treeId, null);
        //	Get Node Table Name
        var treeNodeTableName = GetNodeTableName(tree);
        if (global::Compiere.Util.Util.IsEmpty(treeNodeTableName))
        {
            return;
        }

        //	Get Node
        var nodeEntity = MTable.Get(ctx, treeNodeTableName)!
            .GetPO("AD_Tree_ID = ? AND Node_ID = ?", [treeId, entity.GetID()], null);
        //	Validate if it exists
        if (nodeEntity is null
            || nodeEntity.GetID() == 0)
        {
            return;
        }

        //	Create
        Create(ctx, document, nodeEntity, false, null);
    }

    /// <summary>
    /// Resolve the <see cref="POInfo"/> of a table name (Java's <c>POInfo.getPOInfo(ctx, tableName, trxName)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The table metadata.</returns>
    private static POInfo GetPOInfo(IDictionary<string, object?> ctx, string tableName, string? trxName)
        => POInfo.GetPOInfo(ctx, MTable.GetTableID(tableName), trxName);

    /// <summary>Write an element with its attributes.</summary>
    /// <param name="document">Output writer.</param>
    /// <param name="tagName">Element name.</param>
    /// <param name="atts">Attribute name/value pairs.</param>
    private static void WriteElement(XmlWriter document, string tagName, Dictionary<string, string> atts)
    {
        document.WriteStartElement(tagName);
        foreach (var attribute in atts)
        {
            document.WriteAttributeString(attribute.Key, attribute.Value);
        }

        document.WriteEndElement();
    }

    /// <summary>
    /// Read a list of generic POs (the port of <c>Query.list()</c> for an arbitrary table; see the type remarks).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">WHERE clause.</param>
    /// <param name="parameters">Parameters of the WHERE clause.</param>
    /// <returns>The rows.</returns>
    private static List<PO> ListPOs(IDictionary<string, object?> ctx, string tableName, string whereClause,
        object?[] parameters)
    {
        var list = new List<PO>();
        var sql = "SELECT * FROM " + tableName + " WHERE " + whereClause + " AND IsActive='Y'";
        using var statement = DB.PrepareStatement(sql, parameters, null);
        using var reader = statement.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new GenericPO(tableName, ctx, reader, null));
        }

        return list;
    }

    /// <summary>Get the <c>AD_Tree</c> row (the port of <c>MTree.get(ctx, treeId, trxName)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="treeId">Tree id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The tree row.</returns>
    private static GenericPO GetTree(IDictionary<string, object?> ctx, int treeId, string? trxName)
        => new("AD_Tree", ctx, treeId, trxName);

    /// <summary>The <c>AD_Table_ID</c> of a tree row.</summary>
    /// <param name="tree">Tree row.</param>
    /// <returns>The table id.</returns>
    private static int GetTreeAD_Table_ID(GenericPO tree)
        => tree.Get_ValueAsInt(tree.GetColumnIndex("AD_Table_ID"));

    /// <summary>The <c>TreeType</c> of a tree row.</summary>
    /// <param name="tree">Tree row.</param>
    /// <returns>The tree type, or <see langword="null"/>.</returns>
    private static string? GetTreeType(GenericPO tree) => tree.Get_ValueAsString("TreeType");

    /// <summary>
    /// The node table name of a tree row (port of <c>MTree.getNodeTableName()</c>; the Java fallback to the table-id
    /// mapping is reduced to the tree types it maps, see the type remarks).
    /// </summary>
    /// <param name="tree">Tree row.</param>
    /// <returns>The node table name.</returns>
    private static string GetNodeTableName(GenericPO tree)
    {
        var nodeTableName = "AD_TreeNode";
        var treeType = GetTreeType(tree);
        nodeTableName += treeType switch
        {
            "MM" => "MM",
            "BP" => "BP",
            "PR" => "PR",
            "CC" => "CMC",
            "CS" => "CMS",
            "CM" => "CMM",
            "CT" => "CMT",
            "U1" => "U1",
            "U2" => "U2",
            "U3" => "U3",
            "U4" => "U4",
            _ => "",
        };
        return nodeTableName;
    }

    /// <summary>Whether a table has a tree (port of <c>MTree.hasTree</c> over the tables MTree reads).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableId">Table id.</param>
    /// <returns>Whether a tree exists for the table.</returns>
    private static bool HasTree(IDictionary<string, object?> ctx, int tableId)
        => tableId > 0 && new Query(ctx, I_AD_Tree.Table_Name, "AD_Table_ID = ?", null)
            .SetParameters(tableId)
            .Match();

    /// <summary>
    /// Get the default tree id from a table id (port of
    /// <c>MTree.getDefaultTreeIdFromTableId(clientId, tableId, elementId)</c>).
    /// </summary>
    /// <param name="clientId">Client id.</param>
    /// <param name="tableId">Table id.</param>
    /// <param name="elementId">Optional <c>C_Element_ID</c> filter (0 for none).</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>The tree id, or -1.</returns>
    private static int GetDefaultTreeIdFromTableId(int clientId, int tableId, int elementId, string? trxName)
    {
        if (tableId <= 0)
        {
            return -1;
        }

        //
        var whereClause = "";
        //	Valid Element
        if (elementId != 0)
        {
            whereClause = " AND EXISTS (SELECT 1 FROM C_Element ae WHERE ae.C_Element_ID="
                          + elementId + " AND tr.AD_Tree_ID=ae.AD_Tree_ID) ";
        }

        var sql = "SELECT tr.AD_Tree_ID "
                  + "FROM AD_Tree tr "
                  + "WHERE tr.AD_Client_ID = ? "
                  + "AND tr.AD_Table_ID = ? "
                  + "AND tr.IsActive='Y' "
                  + "AND tr.IsAllNodes='Y' "
                  + whereClause
                  + "ORDER BY tr.IsDefault DESC";
        //	Get Tree
        return DB.GetSQLValue(trxName, sql, clientId, tableId);
    }
}
