using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Controller of the "Delete Entities" form: walks the foreign-key graph below a record, counts the rows that a cascade
/// delete would remove and deletes them in one transaction. Port of <c>org.compiere.apps.form.DeleteEntityControler</c>.
/// </summary>
/// <remarks>
/// <para>Java is abstract: the concrete view supplies <see cref="AddToNode"/>. There is no Swing code in the controller,
/// so the port is a straight transcription plus the two API substitutions below.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.Stack</c> → <see cref="Stack{T}"/> (same <c>push</c>/<c>pop</c>/<c>empty</c> contract, using
/// <see cref="Stack{T}.Count"/> for <c>empty()</c>).</item>
/// <item><c>Query.list()</c> → <c>Query.List&lt;MTable&gt;()</c> and <c>Query.firstId()</c> — which the ported
/// <see cref="Query"/> does not declare — → <c>Query.First&lt;MTable&gt;()?.AD_Table_ID ?? 0</c>; the two return the
/// same id.</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → the port's prepared statement with a positional parameter list and a
/// <see cref="System.Data.Common.DbDataReader"/>: the reader ordinals are 0-based, so Java's <c>rs.getInt("AD_Table_ID")</c>
/// and friends read the select-list positions instead, and <c>DB.close(rs, pstmt)</c> becomes the <c>using</c>
/// scopes.</item>
/// <item><c>rs.getString("IsMandatory")</c> is read by position (the fourth select-list column), since the port's reader
/// is used ordinally like the rest of the ported code.</item>
/// <item><c>Trx.get(Trx.createTrxName("delete"), true)</c> → <see cref="Trx.Get(string,bool)"/> with
/// <see cref="Trx.CreateTrxName(string?)"/>; the ported <see cref="Trx"/> exposes the name through
/// <see cref="Trx.TrxName"/> and the close/commit/rollback methods keep their Java signatures.</item>
/// <item><c>AdempiereException</c> is the ported <see cref="AdempiereException"/>; the Java <c>@see FR [ 880 ]</c> class
/// note ("accessible only for the System Administrator role") belongs to the view, not to this controller.</item>
/// <item>Java's fields have no prefix; the port uses the house-style <c>m_</c> prefix.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public abstract class DeleteEntityControler
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(DeleteEntityControler));

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int m_windowNo;

    /// <summary>Client (Java <c>clientId</c>).</summary>
    private int m_clientId;

    /// <summary>Table to delete from (Java <c>tableId</c>).</summary>
    private int m_tableId;

    /// <summary>Clean definition (Java <c>cleanDefinitionId</c>).</summary>
    private int m_cleanDefinitionId;

    /// <summary>Whether the deletion is only simulated (Java <c>isDryRun</c>).</summary>
    private bool m_isDryRun;

    /// <summary>Whether a clean definition drives the deletion (Java <c>isCleanDefinition</c>).</summary>
    private bool m_isCleanDefinition;

    /// <summary>Nodes collected for deletion (Java <c>stack</c>).</summary>
    private readonly Stack<DeleteEntitiesModel> m_stack = new();

    /// <summary>
    /// Initialises the controller with the window number (Java <c>init</c>).
    /// </summary>
    /// <param name="windowNo">the window number.</param>
    public void Init(int windowNo) => m_windowNo = windowNo;

    /// <summary>
    /// Loads the clients for the combo (Java <c>getClients</c>).
    /// </summary>
    /// <returns>the client id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetClients()
    {
        return DB.GetKeyNamePairs("SELECT AD_Client_ID, Name "
            + "FROM AD_Client "
            + "WHERE AD_Client_ID <> 0 "
            + "ORDER BY Name", true);
    }

    /// <summary>
    /// Loads the tables for the combo (Java <c>getTables</c>).
    /// </summary>
    /// <returns>the table id/"table_name"-name pairs, ordered by table name.</returns>
    public KeyNamePair[] GetTables()
    {
        return DB.GetKeyNamePairs("SELECT AD_Table_ID, (TableName || '_' || Name) AS Table "
            + "FROM AD_Table "
            + "WHERE IsView = 'N' "
            //	Not System Only
            + "AND AccessLevel <> '4' "
            + "ORDER BY TableName", true);
    }

    /// <summary>
    /// Loads the clean definitions for the combo (Java <c>getCleanDefinition</c>).
    /// </summary>
    /// <returns>the clean-definition id/name pairs, ordered by name.</returns>
    public KeyNamePair[] GetCleanDefinition()
    {
        return DB.GetKeyNamePairs("SELECT AD_CleanDefinition_ID, Name "
            + "FROM AD_CleanDefinition "
            + "ORDER BY Name", true);
    }

    /// <summary>
    /// Loads the child tables of a node into the view and, recursively through the view, into the delete stack
    /// (Java <c>loadChilds</c>).
    /// </summary>
    /// <param name="currentNode">the node whose children are loaded.</param>
    /// <param name="rootNode">the view node the children are added to.</param>
    /// <param name="isParent">whether the clean-definition tables are also loaded (only for the root node).</param>
    public void LoadChilds(DeleteEntitiesModel currentNode, object? rootNode, bool isParent)
    {
        HashSet<string> tablesIgnored = new(StringComparer.Ordinal)
        {
            "T_Report", "T_ReportStatement", "AD_Attribute_Value", "AD_PInstance_Log", "A_Valid_Asset_Combinations",
        };

        if (currentNode.GetTableName() is { } currentNodeTableName && tablesIgnored.Contains(currentNodeTableName))
        {
            return;
        }

        //
        if (m_cleanDefinitionId != 0 && isParent)
        {
            try
            {
                var tables = new Query(Env.GetCtx(), I_AD_Table.Table_Name,
                        "EXISTS(SELECT 1 FROM AD_CleanDefinitionTable cdt WHERE cdt.AD_Table_ID = AD_Table.AD_Table_ID AND cdt.AD_CleanDefinition_ID = ? "
                        + "AND cdt.AD_Table_ID <> ?)", null)
                    .SetParameters(m_cleanDefinitionId, currentNode.GetTableId())
                    .SetOrderBy(I_AD_Table.COLUMNNAME_LoadSeq + " DESC")
                    .SetOnlyActiveRecords(true)
                    .List<MTable>();
                foreach (var table in tables)
                {
                    var data = new DeleteEntitiesModel(currentNode.GetClientId(), table.GetID());
                    //	Get Count
                    var count = data.GetCount();
                    //
                    if (count > 0)
                    {
                        log.Log(LogLevel.Fine, "Adding node: " + data.GetTableName() + "." + data.GetJoinColumn());
                        AddToNode(data, rootNode);
                    }
                    else
                    {
                        log.Log(LogLevel.Fine, "No records:" + data.GetTableName());
                    }
                }
            }
            catch (Exception e)
            {
                throw new AdempiereException("Couldn't load child tables", e);
            }
        }

        var sql = "SELECT t.AD_Table_ID, t.TableName, c.ColumnName, c.IsMandatory "
                + "FROM AD_Table t "
                + "INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
                + "WHERE t.IsView = 'N' "
                + "AND c.ColumnName NOT IN ('CreatedBy', 'UpdatedBy') "
                + "AND t.AD_Table_ID <> ? "
                + "AND ("
                + "		(c.ColumnName = ? AND c.IsKey='N' AND c.ColumnSQL IS NULL) "
                + "		OR EXISTS(SELECT 1 "
                + "					FROM AD_Ref_Table r "
                + "					WHERE r.AD_Reference_ID = c.AD_Reference_Value_ID "
                + "					AND r.AD_Table_ID = ?)"
                + ") "
                + "ORDER BY t.LoadSeq DESC";
        //	Query to DB
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[]
            {
                currentNode.GetTableId(),
                currentNode.GetKeyColumnForTable(),
                currentNode.GetTableId(),
            });
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var isMandatory = rs.IsDBNull(3) ? null : rs.GetString(3);
                var data = new DeleteEntitiesModel(currentNode.GetClientId(),
                    rs.IsDBNull(0) ? 0 : rs.GetInt32(0),
                    rs.IsDBNull(1) ? null : rs.GetString(1),
                    rs.IsDBNull(2) ? null : rs.GetString(2),
                    isMandatory is not null && isMandatory.Equals("Y", StringComparison.Ordinal),
                    currentNode);
                //	Get Count
                var count = data.GetCount();
                //
                if (count > 0)
                {
                    log.Log(LogLevel.Fine, "Adding node: " + data.GetTableName() + "." + data.GetJoinColumn());
                    AddToNode(data, rootNode);
                }
                else
                {
                    log.Log(LogLevel.Fine, "No records:" + data.GetTableName());
                }
            }
        }
        catch (Exception e)
        {
            log.Info(sql);
            throw new AdempiereException("Couldn't load child tables", e);
        }
    }

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => m_windowNo;

    /// <summary>The client (Java <c>getClientId</c>).</summary>
    /// <returns>the client id.</returns>
    public int GetClientId() => m_clientId;

    /// <summary>
    /// The table to delete from: the selected one, or the first table of the clean definition (Java <c>getTableId</c>).
    /// </summary>
    /// <returns>the table id.</returns>
    public int GetTableId()
    {
        if (!IsCleanDefinition())
        {
            return m_tableId;
        }

        //	Java: Query.firstId(); the ported Query has no firstId, so the first row is read and its key returned.
        return new Query(Env.GetCtx(), I_AD_Table.Table_Name,
                "EXISTS(SELECT 1 FROM AD_CleanDefinitionTable cdt WHERE cdt.AD_Table_ID = AD_Table.AD_Table_ID AND AD_CleanDefinition_ID = ?)", null)
            .SetParameters(GetCleanDefinitionId())
            .SetOrderBy(I_AD_Table.COLUMNNAME_LoadSeq + " DESC")
            .SetOnlyActiveRecords(true)
            .First<MTable>()?.GetID() ?? 0;
    }

    /// <summary>Whether the deletion is only simulated (Java <c>isDryRun</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsDryRun() => m_isDryRun;

    /// <summary>Sets the client (Java <c>setClientId</c>).</summary>
    /// <param name="clientId">the client id.</param>
    public void SetClientId(int clientId) => m_clientId = clientId;

    /// <summary>Sets the table (Java <c>setTableId</c>).</summary>
    /// <param name="tableId">the table id.</param>
    public void SetTableId(int tableId) => m_tableId = tableId;

    /// <summary>Sets whether the deletion is only simulated (Java <c>setDryRun</c>).</summary>
    /// <param name="isDryRun">the flag.</param>
    public void SetDryRun(bool isDryRun) => m_isDryRun = isDryRun;

    /// <summary>The clean definition (Java <c>getCleanDefinitionId</c>).</summary>
    /// <returns>the clean-definition id.</returns>
    public int GetCleanDefinitionId() => m_cleanDefinitionId;

    /// <summary>Sets the clean definition (Java <c>setCleanDefinitionId</c>).</summary>
    /// <param name="cleanDefinitionId">the clean-definition id.</param>
    public void SetCleanDefinitionId(int cleanDefinitionId) => m_cleanDefinitionId = cleanDefinitionId;

    /// <summary>Whether a clean definition drives the deletion (Java <c>isCleanDefinition</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsCleanDefinition() => m_isCleanDefinition;

    /// <summary>Sets whether a clean definition drives the deletion (Java <c>setCleanDefinition</c>).</summary>
    /// <param name="isCleanDefinition">the flag.</param>
    public void SetCleanDefinition(bool isCleanDefinition) => m_isCleanDefinition = isCleanDefinition;

    /// <summary>
    /// Pushes a node onto the delete stack (Java <c>addToStackForDelete</c>).
    /// </summary>
    /// <param name="node">the node.</param>
    public void AddToStackForDelete(DeleteEntitiesModel node) => m_stack.Push(node);

    /// <summary>
    /// Deletes the collected nodes in one transaction, rolling back when a node fails or when this is a dry run
    /// (Java <c>deleteSelectedNodes</c>; Java has a stale <c>@param commit</c> that no longer exists).
    /// </summary>
    /// <returns>the number of deleted rows.</returns>
    /// <exception cref="AdempiereException">when the cascade delete fails.</exception>
    public int DeleteSelectedNodes()
    {
        var totalCount = 0;
        var trx = Trx.Get(Trx.CreateTrxName("delete"), true)
                  ?? throw new InvalidOperationException("Could not create the delete transaction.");
        string? errorMsg = null;
        try
        {
            //
            while (m_stack.Count > 0)
            {
                var tableData = m_stack.Pop();
                totalCount += tableData.Delete(trx);
            }

            //	Commit changes
            if (!IsDryRun())
            {
                trx.Commit(true);
            }
            else
            {
                trx.Rollback(true);
            }
        }
        catch (Exception ex)
        {
            errorMsg = ex.Message;
            log.Log(LogLevel.Warning, "Cascade delete failed.", ex);
            totalCount = 0;
            trx.Rollback();
        }
        finally
        {
            trx.Close();
        }

        //	Exception
        if (errorMsg is not null)
        {
            throw new AdempiereException(errorMsg);
        }

        //	Return
        return totalCount;
    }

    /// <summary>
    /// Adds a loaded node to the view (Java <c>addToNode</c>; abstract, implemented by the form).
    /// </summary>
    /// <param name="data">the node data.</param>
    /// <param name="rootNode">the view node to add to.</param>
    public abstract void AddToNode(DeleteEntitiesModel data, object? rootNode);
}
