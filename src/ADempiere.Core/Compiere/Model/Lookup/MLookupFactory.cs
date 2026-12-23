using System.Text;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Creates <c>MLookup</c> instances and the <see cref="MLookupInfo"/> SQL definitions they are built from.
/// Port of <c>org.compiere.model.MLookupFactory</c> (993 lines).
/// </summary>
/// <remarks>
/// Language-mapping substitutions from Java:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <c>IDictionary&lt;string, object?&gt;</c>, as everywhere in this port.</item>
/// <item><c>PreparedStatement</c> → <c>Compiere.Util.SqlStatement</c> created by
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c>; the Java <c>setInt(1, …)</c>/<c>setString(1, …)</c> binds become
/// the statement's positional parameter array. <c>ResultSet</c> → <c>DbDataReader</c>, and
/// <c>DB.close(rs, pstmt)</c> in the Java <c>finally</c> blocks becomes <c>using</c>.</item>
/// <item><c>ResultSet.getXxx(n)</c> (1-based) → the <c>JdbcRead</c> accessors with 0-based ordinals; they reproduce
/// JDBC's NULL coercion (<c>getInt</c> → 0, <c>getString</c> → <c>null</c>) and <c>"Y".equals(getString(…))</c> →
/// <c>JdbcRead.GetYesNo</c>.</item>
/// <item><c>SQLException</c> → <c>Exception</c>: the database layer does not surface a JDBC exception type.</item>
/// <item><c>StringBuffer</c> → <c>StringBuilder</c>, <c>ArrayList</c> → <c>List&lt;T&gt;</c>,
/// <c>String.lastIndexOf/indexOf/endsWith</c> → the <c>StringComparison.Ordinal</c> overloads (Java's
/// <c>String</c> methods are ordinal as well).</item>
/// </list>
/// <para>Gaps and further substitutions (no <c>javax.swing</c> or <c>java.awt</c> type is referenced anywhere):</para>
/// <list type="bullet">
/// <item><b><c>Env.parseContext</c> is not ported</b> (the port's <c>Env</c> is a partial port). Java resolves the
/// <c>@tag@</c> variables of the lookup query here (line 240) and of <c>AD_Ref_Table.WhereClause</c> (line 513) with
/// <c>Env.parseContext(ctx, windowNo, value, onlyWindow:false)</c>. The private <c>ParseContext</c> helper below is a
/// behaviour-verbatim copy of Java's
/// <c>Env.parseContext(Properties, int, String, boolean, boolean ignoreUnparsable=false)</c>, written on top of the
/// ported <c>Env.GetContext</c> overloads; it is a temporary substitute and should be deleted in favour of
/// <c>Env.ParseContext</c> as soon as that member is ported.</item>
/// <item><b><c>DB.TO_CHAR</c> is not exposed by the port's provider-neutral <c>DB</c>.</b> In Java the static
/// <c>DB.TO_CHAR(column, displayType, language)</c> delegates to the connection's database implementation
/// (<c>s_db</c>). The port keeps <c>DB</c> dialect-agnostic and its connection provider exposes no dialect handle, so
/// the private <c>ToChar</c> helper below resolves <c>Compiere.Db.Core.Database.GetDatabase(…)</c> from the configured
/// provider kind and delegates to that implementation's <c>TO_CHAR</c>; PostgreSQL (the port's primary runtime) is the
/// fallback when no ADempiere dialect is configured. This is the only dialect dependency of this class.</item>
/// <item><b><c>MLookup</c> is being ported in parallel.</b> This factory uses exactly the Java constructor
/// <c>MLookup(MLookupInfo info, int tabNo)</c> - the only constructor in <c>MLookup.java</c> - and no other member of
/// it. Java's <c>MLookup(MLookupInfo, int)</c> immediately dereferences <c>info</c> (via
/// <c>super(info.DisplayType, info.WindowNo)</c>), so a null info fails inside the constructor exactly as in Java.</item>
/// <item>The 5-argument <c>get(ctx, windowNo, tabNo, columnId, adReferenceId)</c> forwards the possibly null
/// <see cref="MLookupInfo"/> to that constructor without a null check, exactly as the Java method does; the
/// null-forgiving operator reproduces the unchecked call (Java would throw a <c>NullPointerException</c>).</item>
/// <item>Java reads <c>rt.DisplaySQL</c> in <c>getLookup_TableEmbed</c> into a local it then never uses; the read is kept
/// as a discard so the row is consumed identically. Java's commented-out code (local validation, <c>AD_Table_ID</c>,
/// <c>isSOTrx</c>, the <c>s_log.finest</c> calls) is kept as comments.</item>
/// <item>Java returns <c>null</c> where validation/security fails or a row is missing; those members return
/// <c>MLookupInfo?</c>/<c>string?</c> here. <c>getLookup_TableDirEmbed</c> returns <c>""</c> on failure, as in Java.</item>
/// <item>No specialised lookup class (<c>MLocatorLookup</c>, <c>MAccountLookup</c>, <c>MPAttributeLookup</c>,
/// <c>MProductLookup</c>, …) is referenced by this Java version of the factory - it only creates
/// <see cref="MLookup"/> and <see cref="MLookupInfo"/> objects - so no member had to be omitted.</item>
/// <item><c>ValidationCode</c> is annotated nullable although Java's <c>String</c> parameter is unannotated. Java's
/// null normalisation (<c>if (info.ValidationCode == null) info.ValidationCode = ""</c>) is kept, spelled as the
/// coalesce <c>validationCode ?? ""</c> because the ported <c>MLookupInfo.ValidationCode</c> field is non-nullable.</item>
/// </list>
/// </remarks>
public class MLookupFactory
{
    /// <summary>Logging.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLookupFactory));

    /// <summary>Table Reference Cache.</summary>
    private static readonly CCache<string, MLookupInfo> s_cacheRefTable = new("AD_Ref_Table", 30, 60); // 1h

    /// <summary>
    /// Creates a lookup for a column/process parameter, including its <see cref="MLookupInfo"/>.
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="columnId">AD_Column_ID or AD_Process_Para_ID.</param>
    /// <param name="adReferenceId">Display type (AD_Reference_ID).</param>
    /// <param name="language">Report language.</param>
    /// <param name="columnName">Key column name.</param>
    /// <param name="adReferenceValueId">AD_Reference (List, Table).</param>
    /// <param name="isParent">Parent flag (prevents the query from directly accessing the value).</param>
    /// <param name="validationCode">Optional SQL validation.</param>
    /// <returns>The lookup.</returns>
    /// <exception cref="Exception">When the lookup info could not be created.</exception>
    public static MLookup Get(IDictionary<string, object?> ctx, int windowNo, int columnId, int adReferenceId,
        Language language, string columnName, int adReferenceValueId, bool isParent, string? validationCode)
    {
        var info = GetLookupInfo(ctx, windowNo, columnId, adReferenceId, language, columnName, adReferenceValueId,
            isParent, validationCode);
        if (info is null)
        {
            throw new Exception("MLookup.create - no LookupInfo");
        }

        return new MLookup(info, 0);
    } //  create

    /// <summary>
    /// Creates the lookup info of a column/process parameter by reading the column definition first.
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="columnId">AD_Column_ID or AD_Process_Para_ID.</param>
    /// <param name="adReferenceId">Display type (AD_Reference_ID).</param>
    /// <returns>The lookup info, or <see langword="null"/> when it could not be created.</returns>
    /// <remarks>
    /// The Java <c>ResultSet</c>/<c>PreparedStatement</c> close in the <c>finally</c> block becomes <c>using</c>; the JDBC
    /// reads are the <c>JdbcRead</c> accessors. The two text columns fall back to <c>""</c> instead of a JDBC
    /// <c>null</c> (both <c>AD_Column</c> columns are NOT NULL in the dictionary, and Java would fail on a null column
    /// name further down).
    /// </remarks>
    public static MLookupInfo? GetLookupInfo(IDictionary<string, object?> ctx, int windowNo, int columnId,
        int adReferenceId)
    {
        var columnName = "";
        var adReferenceValueId = 0;
        var isParent = false;
        var validationCode = "";
        //
        var sql = "SELECT c.ColumnName, c.AD_Reference_Value_ID, c.IsParent, vr.Code "
            + "FROM AD_Column c"
            + " LEFT OUTER JOIN AD_Val_Rule vr ON (c.AD_Val_Rule_ID=vr.AD_Val_Rule_ID) "
            + "WHERE c.AD_Column_ID=?";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [columnId], null);
            //
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                columnName = JdbcRead.GetString(rs, 0) ?? "";
                adReferenceValueId = JdbcRead.GetInt(rs, 1);
                isParent = JdbcRead.GetYesNo(rs, 2);
                validationCode = JdbcRead.GetString(rs, 3) ?? "";
            }
            else
            {
                s_log.Severe("Column Not Found - AD_Column_ID=" + columnId);
            }
        }
        catch (Exception ex)
        {
            s_log.Log(LogLevel.Severe, "create", ex);
        }

        //
        var info = GetLookupInfo(ctx, windowNo, columnId, adReferenceId,
            Env.GetLanguage(ctx), columnName, adReferenceValueId, isParent, validationCode);

        return info;
    }

    /// <summary>
    /// Creates a lookup for a tab column by reading the column definition first.
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="columnId">AD_Column_ID or AD_Process_Para_ID.</param>
    /// <param name="adReferenceId">Display type (AD_Reference_ID).</param>
    /// <returns>The lookup.</returns>
    /// <remarks>Java does not null-check the info returned by <c>getLookupInfo</c> here; the null-forgiving operator
    /// reproduces that unchecked call (the constructor dereferences it).</remarks>
    public static MLookup Get(IDictionary<string, object?> ctx, int windowNo, int tabNo, int columnId, int adReferenceId)
    {
        //
        var info = GetLookupInfo(ctx, windowNo, columnId, adReferenceId);
        return new MLookup(info!, tabNo);
    } //  get

    /**************************************************************************
     *  Get Information for Lookups based on Column_ID for Table Columns or Process Parameters.
     *
     *	The SQL returns three columns:
     *  <pre>
     *		Key, Value, Name, IsActive	(where either key or value is null)
     *  </pre>
     *  @param ctx context for access
     *  @param language report language
     *  @param WindowNo window no
     *  @param Column_ID AD_Column_ID or AD_Process_Para_ID
     * 	@param ColumnName key column name
     * 	@param AD_Reference_ID display type
     * 	@param AD_Reference_Value_ID AD_Reference (List, Table)
     * 	@param IsParent parent (prevents query to directly access value)
     * 	@param ValidationCode optional SQL validation
     *  @return lookup info structure
     */

    /// <summary>
    /// Gets the lookup info of a column/process parameter (with security).
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="columnId">AD_Column_ID or AD_Process_Para_ID.</param>
    /// <param name="adReferenceId">Display type (AD_Reference_ID).</param>
    /// <param name="language">Report language.</param>
    /// <param name="columnName">Key column name.</param>
    /// <param name="adReferenceValueId">AD_Reference (List, Table).</param>
    /// <param name="isParent">Parent (prevents the query from directly accessing the value).</param>
    /// <param name="validationCode">Optional SQL validation.</param>
    /// <returns>The lookup info structure, or <see langword="null"/>.</returns>
    public static MLookupInfo? GetLookupInfo(IDictionary<string, object?> ctx, int windowNo,
        int columnId, int adReferenceId,
        Language language, string columnName, int adReferenceValueId,
        bool isParent, string? validationCode)
    {
        return GetLookupInfo(ctx, windowNo, columnId, adReferenceId, language, columnName, adReferenceValueId,
            isParent, validationCode, needToAddSecurity: true);
    }

    /**************************************************************************
     *  Get Information for Lookups based on Column_ID for Table Columns or Process Parameters.
     *
     *	The SQL returns three columns:
     *  <pre>
     *		Key, Value, Name, IsActive	(where either key or value is null)
     *  </pre>
     *  @param ctx context for access
     *  @param language report language
     *  @param WindowNo window no
     *  @param Column_ID AD_Column_ID or AD_Process_Para_ID
     * 	@param ColumnName key column name
     * 	@param AD_Reference_ID display type
     * 	@param AD_Reference_Value_ID AD_Reference (List, Table)
     * 	@param IsParent parent (prevents query to directly access value)
     * 	@param ValidationCode optional SQL validation
     * 	@param needToAddSecurity optional for add security
     *  @return lookup info structure
     */

    /// <summary>
    /// Gets the lookup info of a column/process parameter.
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="columnId">AD_Column_ID or AD_Process_Para_ID.</param>
    /// <param name="adReferenceId">Display type (AD_Reference_ID).</param>
    /// <param name="language">Report language.</param>
    /// <param name="columnName">Key column name.</param>
    /// <param name="adReferenceValueId">AD_Reference (List, Table).</param>
    /// <param name="isParent">Parent (prevents the query from directly accessing the value).</param>
    /// <param name="validationCode">Optional SQL validation.</param>
    /// <param name="needToAddSecurity">Whether the role's access SQL is added.</param>
    /// <returns>The lookup info structure, or <see langword="null"/>.</returns>
    /// <remarks>
    /// Substitutions: <c>Env.parseContext</c> → the private <c>ParseContext</c> helper (see the type remarks) and
    /// <c>DB.TO_CHAR</c> → the private <c>ToChar</c> helper in <c>getLookup_TableDir</c>/<c>getLookup_TableDirEmbed</c>.
    /// </remarks>
    public static MLookupInfo? GetLookupInfo(IDictionary<string, object?> ctx, int windowNo,
        int columnId, int adReferenceId,
        Language language, string columnName, int adReferenceValueId,
        bool isParent, string? validationCode, bool needToAddSecurity)
    {
        MLookupInfo? info;
        //	List
        if (adReferenceId == DisplayType.List) //	17
        {
            info = GetLookup_List(language, adReferenceValueId);
            needToAddSecurity = false;
        }
        //	Table or Search with Reference_Value
        else if ((adReferenceId == DisplayType.Table || adReferenceId == DisplayType.Search)
                 && adReferenceValueId != 0)
        {
            info = GetLookup_Table(ctx, language, windowNo, adReferenceValueId);
        }
        //	TableDir, Search, ID, ...
        else
        {
            info = GetLookup_TableDir(ctx, language, windowNo, columnName);
        }

        //  do we have basic info?
        if (info is null)
        {
            s_log.Severe("No SQL - " + columnName);
            return null;
        }

        //	remaining values
        info.ctx = ctx;
        info.WindowNo = windowNo;
        info.Column_ID = columnId;
        info.DisplayType = adReferenceId;
        info.AD_Reference_Value_ID = adReferenceValueId;
        info.IsParent = isParent;
        // Java: info.ValidationCode = ValidationCode; then "if (info.ValidationCode == null) … = """.
        // The field is non-nullable here, so the normalisation is the coalesce.
        info.ValidationCode = validationCode ?? "";

        //	Variables in SQL WHERE
        if (info.Query.IndexOf('@') != -1)
        {
            //	String newSQL = Env.parseContext(ctx, WindowNo, info.Query, false);
            var newSql = ParseContext(ctx, 0, info.Query, false); //	only global
            if (newSql.Length == 0)
            {
                s_log.Severe("SQL parse error: " + info.Query);
                return null;
            }

            info.Query = newSql;
            s_log.Fine("getLookupInfo, newSQL =" + newSql); //jz
        }

        //	Direct Query - NO Validation/Security
        var posOrder = info.Query.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
        var hasWhere = info.Query.LastIndexOf(" WHERE ", StringComparison.Ordinal) != -1;
        if (hasWhere) //	might be for a select sub-query
        {
            //	SELECT (SELECT .. FROM .. WHERE ..) FROM ..
            //	SELECT .. FROM .. WHERE EXISTS (SELECT .. FROM .. WHERE ..)
            var asp = new AccessSqlParser(info.Query);
            var mainQuery = asp.GetMainSql();
            hasWhere = mainQuery!.IndexOf(" WHERE ", StringComparison.Ordinal) != -1;
        }

        if (posOrder == -1)
        {
            info.QueryDirect = info.Query
                + (hasWhere ? " AND " : " WHERE ") + info.KeyColumn + "=?";
        }
        else
        {
            info.QueryDirect = info.Query[..posOrder]
                + (hasWhere ? " AND " : " WHERE ") + info.KeyColumn + "=?";
        }

        //	Validation
        //String local_validationCode = "";
        if (info.ValidationCode.Length == 0)
        {
            info.IsValidated = true;
        }
        else
        {
            /*
            local_validationCode = Env.parseContext (ctx, WindowNo, info.ValidationCode, true);
            if (local_validationCode.length() == 0)   //  returns "" if not all variables were parsed
                info.IsValidated = false;
            else
                info.IsValidated = true;
            */
            info.IsValidated = false;
        }

        /*
        //	Add Local Validation
        if (local_validationCode.length() != 0)
        {
            //jz handle no posOrder case
            if (posOrder > 0)
                info.Query = info.Query.substring(0, posOrder)
                    + (hasWhere ? " AND " : " WHERE ") + local_validationCode
                    + info.Query.substring(posOrder);
            else
                info.Query = info.Query
                + (hasWhere ? " AND " : " WHERE ") + local_validationCode;
        }*/

        //	Add Security
        if (needToAddSecurity)
        {
            info.Query = MRole.GetDefault(ctx, false).AddAccessSQL(info.Query,
                info.TableName!, MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        }

        //
        //	s_log.finest("Query:  " + info.Query);
        //	s_log.finest("Direct: " + info.QueryDirect);
        return info;
    } //	createLookupInfo

    /**************************************************************************
     *	Get Lookup SQL for Lists
     *  @param language report language
     *  @param AD_Reference_Value_ID reference value
     *	@return SELECT NULL, Value, Name, IsActive FROM AD_Ref_List
     */

    /// <summary>
    /// Gets the lookup SQL for lists.
    /// </summary>
    /// <param name="language">Report language.</param>
    /// <param name="adReferenceValueId">Reference value.</param>
    /// <returns><c>SELECT NULL, Value, Name, IsActive FROM AD_Ref_List</c>, wrapped in a lookup info.</returns>
    public static MLookupInfo GetLookup_List(Language language, int adReferenceValueId)
    {
        var byValue = DB.GetSQLValueStringEx(null,
            "SELECT IsOrderByValue FROM AD_Reference WHERE AD_Reference_ID = ? ", adReferenceValueId);
        var realSql = new StringBuilder("SELECT NULL, AD_Ref_List.Value,");
        if (Env.IsBaseLanguage(language, "AD_Ref_List"))
        {
            realSql.Append("AD_Ref_List.Name,AD_Ref_List.IsActive FROM AD_Ref_List");
        }
        else
        {
            realSql.Append("trl.Name, AD_Ref_List.IsActive "
                    + "FROM AD_Ref_List INNER JOIN AD_Ref_List_Trl trl "
                    + " ON (AD_Ref_List.AD_Ref_List_ID=trl.AD_Ref_List_ID AND trl.AD_Language='")
                .Append(language.GetAD_Language()).Append("')");
        }

        realSql.Append(" WHERE AD_Ref_List.AD_Reference_ID=").Append(adReferenceValueId);
        if (byValue == "Y")
        {
            realSql.Append(" ORDER BY 2");
        }
        else
        {
            realSql.Append(" ORDER BY 3"); // sort by name/translated name - teo_sarca, [ 1672820 ]
        }

        //
        var info = new MLookupInfo(realSql.ToString(), "AD_Ref_List", "AD_Ref_List.Value",
            101, 101, MQuery.GetEqualQuery("AD_Reference_ID", adReferenceValueId), false); //	Zoom Window+Query
        info.DisplayColumn = "Name";
        return info;
    } //	getLookup_List

    /// <summary>
    /// Gets the embedded lookup SQL for a list.
    /// </summary>
    /// <param name="language">Report language.</param>
    /// <param name="adReferenceValueId">Reference value.</param>
    /// <param name="linkColumnName">Link column name.</param>
    /// <returns><c>SELECT Name FROM AD_Ref_List WHERE AD_Reference_ID=x AND Value=linkColumn</c>.</returns>
    public static string GetLookup_ListEmbed(Language language,
        int adReferenceValueId, string linkColumnName)
    {
        var realSql = new StringBuilder("SELECT ");
        if (Env.IsBaseLanguage(language, "AD_Ref_List"))
        {
            realSql.Append("AD_Ref_List.Name FROM AD_Ref_List");
        }
        else
        {
            realSql.Append("trl.Name "
                    + "FROM AD_Ref_List INNER JOIN AD_Ref_List_Trl trl "
                    + " ON (AD_Ref_List.AD_Ref_List_ID=trl.AD_Ref_List_ID AND trl.AD_Language='")
                .Append(language.GetAD_Language()).Append("')");
        }

        realSql.Append(" WHERE AD_Ref_List.AD_Reference_ID=").Append(adReferenceValueId)
            .Append(" AND AD_Ref_List.Value=").Append(linkColumnName);

        //
        return realSql.ToString();
    } //	getLookup_ListEmbed

    /***************************************************************************
     *	Get Lookup SQL for Table Lookup
     *  @param ctx context for access and dynamic access
     *  @param language report language
     *  @param WindowNo window no
     *  @param AD_Reference_Value_ID reference value
     *	@return	SELECT Key, NULL, Name, IsActive FROM Table - if KeyColumn end with _ID
     *	  otherwise	SELECT NULL, Key, Name, IsActive FROM Table
     */

    /// <summary>
    /// Gets the lookup SQL for a table reference (first identifier/display column of the referenced table).
    /// </summary>
    /// <param name="ctx">Context for access and dynamic access.</param>
    /// <param name="language">Report language.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="adReferenceValueId">Reference value.</param>
    /// <returns>The lookup info, or <see langword="null"/> when the reference table is missing/incomplete.</returns>
    /// <remarks>The result is cached in <c>s_cacheRefTable</c> keyed by client and AD_Reference_ID, as in Java.</remarks>
    private static MLookupInfo? GetLookup_Table(IDictionary<string, object?> ctx, Language language,
        int windowNo, int adReferenceValueId)
    {
        //	Try cache - assume no language change
        var key = Env.GetAD_Client_ID(ctx) + "|" + adReferenceValueId;
        var retValue = s_cacheRefTable.Get(key);
        if (retValue != null)
        {
            s_log.Finest("Cache: " + retValue);
            return retValue.CloneIt();
        }

        //
        var sql0 = "SELECT t.TableName,ck.ColumnName AS KeyColumn," //	1..2
            + "cd.ColumnName AS DisplayColumn,rt.IsValueDisplayed,cd.IsTranslated," //	3..5
            + "rt.WhereClause,rt.OrderByClause,t.AD_Window_ID,t.PO_Window_ID, " //	6..9
            + "t.AD_Table_ID, cd.ColumnSQL as DisplayColumnSQL, " //	10..11
            + "rt.AD_Window_ID as RT_AD_Window_ID, rt.IsAlert, rt.DisplaySQL, rt.IsDisplayIdentifier " // 12..15
            + "FROM AD_Ref_Table rt"
            + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID)"
            + " INNER JOIN AD_Column ck ON (rt.AD_Key=ck.AD_Column_ID)"
            + " INNER JOIN AD_Column cd ON (rt.AD_Display=cd.AD_Column_ID) "
            + "WHERE rt.AD_Reference_ID=?"
            + " AND rt.IsActive='Y' AND t.IsActive='Y'";
        //
        string? keyColumn = null, displayColumn = null, tableName = null, whereClause = null, orderByClause = null;
        string? displayColumnSql = null, displaySql = null;
        var isTranslated = false;
        var isValueDisplayed = false;
        var isAlert = false;
        var isDisplayIdentifier = false;
        //var isSOTrx = !"N".equals(Env.getContext(ctx, WindowNo, "IsSOTrx"));
        var zoomWindow = 0;
        var zoomWindowPO = 0;
        var overrideZoomWindow = 0;
        //int AD_Table_ID = 0;
        var loaded = false;

        try
        {
            using var pstmt = DB.PrepareStatement(sql0, [adReferenceValueId], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                tableName = JdbcRead.GetString(rs, 0);
                keyColumn = JdbcRead.GetString(rs, 1);
                displayColumn = JdbcRead.GetString(rs, 2);
                isValueDisplayed = JdbcRead.GetYesNo(rs, 3);
                isTranslated = JdbcRead.GetYesNo(rs, 4);
                whereClause = JdbcRead.GetString(rs, 5);
                orderByClause = JdbcRead.GetString(rs, 6);
                zoomWindow = JdbcRead.GetInt(rs, 7);
                zoomWindowPO = JdbcRead.GetInt(rs, 8);
                //AD_Table_ID = rs.getInt(10);
                displayColumnSql = JdbcRead.GetString(rs, 10);
                overrideZoomWindow = JdbcRead.GetInt(rs, 11);
                isAlert = JdbcRead.GetYesNo(rs, 12);
                displaySql = JdbcRead.GetString(rs, 13);
                isDisplayIdentifier = JdbcRead.GetYesNo(rs, 14);
                loaded = true;
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql0, e);
            return null;
        }

        if (!loaded)
        {
            s_log.Log(LogLevel.Severe, "No Table Reference Table ID=" + adReferenceValueId);
            return null;
        }

        if (isDisplayIdentifier)
        {
            return GetLookup_TableDir(ctx, language, windowNo, keyColumn!);
        }

        var realSql = new StringBuilder("SELECT ");
        if (!keyColumn!.EndsWith("_ID", StringComparison.Ordinal))
        {
            realSql.Append("NULL,");
        }

        //	Translated
        if (isTranslated && !Env.IsBaseLanguage(language, tableName))
        {
            realSql.Append(tableName).Append('.').Append(keyColumn).Append(',');
            if (keyColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                realSql.Append("NULL,");
            }

            if (!global::Compiere.Util.Util.IsEmpty(displaySql))
            {
                realSql.Append("NVL(").Append(displaySql).Append(",'-1')");
            }
            else
            {
                if (isValueDisplayed)
                {
                    realSql.Append("NVL(").Append(tableName).Append(".Value,'-1') || '-' || ");
                }

                if (displayColumnSql != null && displayColumnSql.Trim().Length > 0)
                {
                    realSql.Append("NVL(").Append(displayColumnSql).Append(",'-1')");
                }
                else
                {
                    realSql.Append("NVL(").Append(tableName).Append("_Trl.").Append(displayColumn).Append(",'-1')");
                }
            }

            realSql.Append(',').Append(tableName).Append(".IsActive");
            realSql.Append(" FROM ").Append(tableName)
                .Append(" INNER JOIN ").Append(tableName).Append("_TRL ON (")
                .Append(tableName).Append('.').Append(keyColumn)
                .Append('=').Append(tableName).Append("_Trl.").Append(keyColumn)
                .Append(" AND ").Append(tableName).Append("_Trl.AD_Language='")
                .Append(language.GetAD_Language()).Append("')");
        }
        //	Not Translated
        else
        {
            realSql.Append(tableName).Append('.').Append(keyColumn).Append(',');
            if (keyColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                realSql.Append("NULL,");
            }

            if (!global::Compiere.Util.Util.IsEmpty(displaySql))
            {
                realSql.Append("NVL(").Append(displaySql).Append(",'-1')");
            }
            else
            {
                if (isValueDisplayed)
                {
                    realSql.Append("NVL(").Append(tableName).Append(".Value,'-1') || '-' || ");
                }

                if (displayColumnSql != null && displayColumnSql.Trim().Length > 0)
                {
                    realSql.Append("NVL(").Append(displayColumnSql).Append(",'-1')");
                }
                else
                {
                    realSql.Append("NVL(").Append(tableName).Append('.').Append(displayColumn).Append(",'-1')");
                }
            }

            realSql.Append(',').Append(tableName).Append(".IsActive");
            realSql.Append(" FROM ").Append(tableName);
        }

        //	add WHERE clause
        MQuery? zoomQuery = null;
        if (whereClause != null && whereClause.Length > 0)
        {
            var where = whereClause;
            if (where.IndexOf('@') != -1)
            {
                where = ParseContext(ctx, windowNo, where, false);
            }

            if (where.Length == 0 && whereClause.Length != 0)
            {
                s_log.Severe("Could not resolve: " + whereClause);
            }

            //	We have no context
            if (where.Length != 0)
            {
                realSql.Append(" WHERE ").Append(where);
                if (where.IndexOf('.') == -1)
                {
                    s_log.Log(LogLevel.Severe, "getLookup_Table - " + tableName
                        + ": WHERE should be fully qualified: " + whereClause);
                }

                zoomQuery = new MQuery(tableName);
                zoomQuery.AddRestriction(where);
            }
        }

        //	Order By qualified term or by Name
        if (orderByClause != null && orderByClause.Length > 0)
        {
            realSql.Append(" ORDER BY ").Append(orderByClause);
            if (orderByClause.IndexOf('.') == -1)
            {
                s_log.Log(LogLevel.Severe, "getLookup_Table - " + tableName
                    + ": ORDER BY must fully qualified: " + orderByClause);
            }
        }
        else
        {
            realSql.Append(" ORDER BY 3");
        }

        s_log.Finest("AD_Reference_Value_ID=" + adReferenceValueId + " - " + realSql);

        if (overrideZoomWindow > 0)
        {
            zoomWindow = overrideZoomWindow;
            zoomWindowPO = 0;
        }

        retValue = new MLookupInfo(realSql.ToString(), tableName,
            tableName + "." + keyColumn, zoomWindow, zoomWindowPO, zoomQuery, isAlert);
        retValue.DisplayColumn = displayColumn;
        s_cacheRefTable.Put(key, retValue.CloneIt()!);
        return retValue;
    } //	getLookup_Table

    /// <summary>
    /// Gets the embedded lookup SQL for a table reference.
    /// </summary>
    /// <param name="language">Report language.</param>
    /// <param name="baseColumn">Base column name.</param>
    /// <param name="baseTable">Base table name.</param>
    /// <param name="adReferenceValueId">Reference value.</param>
    /// <returns><c>SELECT Name FROM Table</c>, or <see langword="null"/> when the reference cannot be resolved.</returns>
    /// <remarks>
    /// Java reads <c>rt.DisplaySQL</c> here and never uses it; the read is kept as a discard so the row is consumed
    /// identically. Self-referencing references are aliased (<c>&lt;Table&gt;1</c>) as in Java.
    /// </remarks>
    public static string? GetLookup_TableEmbed(Language language,
        string? baseColumn, string? baseTable, int adReferenceValueId)
    {
        var sql = "SELECT t.TableName,ck.ColumnName AS KeyColumn,"
            + "cd.ColumnName AS DisplayColumn,rt.isValueDisplayed,cd.IsTranslated,"
            + "rt.DisplaySQL "
            + "FROM AD_Ref_Table rt"
            + " INNER JOIN AD_Table t ON (rt.AD_Table_ID=t.AD_Table_ID)"
            + " INNER JOIN AD_Column ck ON (rt.AD_Key=ck.AD_Column_ID)"
            + " INNER JOIN AD_Column cd ON (rt.AD_Display=cd.AD_Column_ID) "
            + "WHERE rt.AD_Reference_ID=?"
            + " AND rt.IsActive='Y' AND t.IsActive='Y'";
        //
        string? tableName = null, keyColumn = null, displayColumn = null;
        var isTranslated = false;
        var isValueDisplayed = false;

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [adReferenceValueId], null);
            using var rs = pstmt.ExecuteReader();
            if (!rs.Read())
            {
                s_log.Log(LogLevel.Severe, "Cannot find Reference Table, ID=" + adReferenceValueId
                    + ", Base=" + baseTable + "." + baseColumn);
                return null;
            }

            tableName = JdbcRead.GetString(rs, 0);
            keyColumn = JdbcRead.GetString(rs, 1);
            displayColumn = JdbcRead.GetString(rs, 2);
            isValueDisplayed = JdbcRead.GetYesNo(rs, 3);
            isTranslated = JdbcRead.GetYesNo(rs, 4);
            // Java reads rt.DisplaySQL (column 6) into `displaySQL` and never uses it - kept as a discard.
            _ = JdbcRead.GetString(rs, 5);
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
            return null;
        }

        // If it's self referencing then use other alias - teo_sarca [ 1739544 ]
        string? tableNameAlias;
        if (tableName!.Equals(baseTable, StringComparison.Ordinal))
        {
            tableNameAlias = tableName + "1";
        }
        else
        {
            tableNameAlias = tableName;
        }

        var embedSql = new StringBuilder("SELECT ");

        //	Translated
        if (isTranslated && !Env.IsBaseLanguage(language, tableName))
        {
            if (isValueDisplayed)
            {
                embedSql.Append(tableNameAlias).Append(".Value||'-'||");
            }

            embedSql.Append(tableName).Append("_Trl.").Append(displayColumn);
            //
            embedSql.Append(" FROM ").Append(tableName).Append(' ').Append(tableNameAlias)
                .Append(" INNER JOIN ").Append(tableName).Append("_TRL ON (")
                .Append(tableNameAlias).Append('.').Append(keyColumn)
                .Append('=').Append(tableName).Append("_Trl.").Append(keyColumn)
                .Append(" AND ").Append(tableName).Append("_Trl.AD_Language='")
                .Append(language.GetAD_Language()).Append("')");
        }
        //	Not Translated
        else
        {
            if (isValueDisplayed)
            {
                embedSql.Append(tableNameAlias).Append(".Value||'-'||");
            }

            embedSql.Append(tableNameAlias).Append('.').Append(displayColumn);
            //
            embedSql.Append(" FROM ").Append(tableName).Append(' ').Append(tableNameAlias);
        }

        embedSql.Append(" WHERE ");
        // If is not virtual column - teo_sarca [ 1739530 ]
        if (!baseColumn!.Trim().StartsWith("(", StringComparison.Ordinal))
        {
            embedSql.Append(baseTable).Append('.').Append(baseColumn);
        }
        else
        {
            embedSql.Append(baseColumn);
        }

        embedSql.Append('=').Append(tableNameAlias).Append('.').Append(keyColumn);

        return embedSql.ToString();
    } //	getLookup_TableEmbed

    /**************************************************************************
     * Get Lookup SQL for direct Table Lookup
     * @param ctx context for access
     * @param language report language
     * @param ColumnName column name
     * @param WindowNo Window (for SOTrx)
     * @return SELECT Key, NULL, Name, IsActive from Table (fully qualified)
     */

    /// <summary>
    /// Gets the lookup SQL of a direct table lookup (the identifier columns of the table behind <c>&lt;name&gt;_ID</c>).
    /// </summary>
    /// <param name="ctx">Context for access.</param>
    /// <param name="language">Report language.</param>
    /// <param name="windowNo">Window number (for SOTrx).</param>
    /// <param name="columnName">Column name; must end with <c>_ID</c>.</param>
    /// <returns>The lookup info, or <see langword="null"/> when the table has no identifier column.</returns>
    /// <remarks>
    /// The display column is assembled from the table's identifier columns exactly as in Java, using the
    /// <c>ToChar</c> helper for date/number columns (Java: <c>DB.TO_CHAR</c>) and the embedded table/table-direct SQL
    /// for reference and <c>*_ID</c> columns. The result is cached in <c>s_cacheRefTable</c>.
    /// </remarks>
    private static MLookupInfo? GetLookup_TableDir(IDictionary<string, object?> ctx, Language language,
        int windowNo, string columnName)
    {
        if (!columnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            s_log.Log(LogLevel.Severe, "Key does not end with '_ID': " + columnName);
            return null;
        }

        var keyColumn = MQuery.GetZoomColumnName(columnName);
        var tableName = MQuery.GetZoomTableName(columnName);
        //var isSOTrx = !"N".equals(Env.getContext(ctx, WindowNo, "IsSOTrx"));
        var zoomWindow = 0;
        var zoomWindowPO = 0;

        //try cache
        var cacheKey = Env.GetAD_Client_ID(ctx) + "|" + tableName + "." + keyColumn;
        if (s_cacheRefTable.ContainsKey(cacheKey))
        {
            return s_cacheRefTable.Get(cacheKey)!.CloneIt();
        }

        //	get display column names
        var sql0 = "SELECT c.ColumnName,c.IsTranslated,c.AD_Reference_ID,"
            + "c.AD_Reference_Value_ID,t.AD_Window_ID,t.PO_Window_ID "
            + ", c.ColumnSQL " // 7
            + "FROM AD_Table t"
            + " INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
            + "WHERE TableName=?"
            + " AND c.IsIdentifier='Y' "
            + "ORDER BY c.SeqNo";
        //
        var list = new List<LookupDisplayColumn>();
        var isTranslated = false;
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql0, [tableName], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var ldc = new LookupDisplayColumn(JdbcRead.GetString(rs, 0),
                    JdbcRead.GetString(rs, 6), // ColumnSQL
                    JdbcRead.GetYesNo(rs, 1), JdbcRead.GetInt(rs, 2), JdbcRead.GetInt(rs, 3));
                list.Add(ldc);
                //	s_log.fine("getLookup_TableDir: " + ColumnName + " - " + ldc);
                //
                if (!isTranslated && ldc.IsTranslated)
                {
                    isTranslated = true;
                }

                zoomWindow = JdbcRead.GetInt(rs, 4);
                zoomWindowPO = JdbcRead.GetInt(rs, 5);
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql0, e);
            return null;
        }

        //  Do we have columns ?
        if (list.Count == 0)
        {
            s_log.Log(LogLevel.Severe, "No Identifier records found: " + columnName);
            return null;
        }

        var realSql = new StringBuilder("SELECT ");
        realSql.Append(tableName).Append('.').Append(keyColumn).Append(",NULL,");

        var displayColumn = new StringBuilder();
        var size = list.Count;
        //  Get Display Column
        for (var i = 0; i < size; i++)
        {
            if (i > 0)
            {
                displayColumn.Append(" ||'_'|| ");
            }

            var ldc = list[i];
            var columnSql = ldc.IsVirtual ? ldc.ColumnSQL : tableName + "." + ldc.ColumnName;

            displayColumn.Append("NVL(");

            //  translated
            if (ldc.IsTranslated && !Env.IsBaseLanguage(language, tableName) && !ldc.IsVirtual)
            {
                displayColumn.Append(tableName).Append("_Trl.").Append(ldc.ColumnName);
            }
            //  date
            else if (DisplayType.IsDate(ldc.DisplayType))
            {
                displayColumn.Append(ToChar(columnSql, ldc.DisplayType, language.GetAD_Language()));
            }
            //  TableDir
            else if ((ldc.DisplayType == DisplayType.TableDir || ldc.DisplayType == DisplayType.Search)
                     && ldc.ColumnName!.EndsWith("_ID", StringComparison.Ordinal))
            {
                string? embeddedSql;
                if (ldc.IsVirtual)
                {
                    embeddedSql = GetLookup_TableDirEmbed(language, ldc.ColumnName, tableName, ldc.ColumnSQL);
                }
                else
                {
                    embeddedSql = GetLookup_TableDirEmbed(language, ldc.ColumnName, tableName);
                }

                if (embeddedSql != null)
                {
                    displayColumn.Append('(').Append(embeddedSql).Append(')');
                }
            }
            //	Table
            else if (ldc.DisplayType == DisplayType.Table && ldc.AD_Reference_ID != 0)
            {
                string? embeddedSql;
                if (ldc.IsVirtual)
                {
                    embeddedSql = GetLookup_TableEmbed(language, ldc.ColumnSQL, tableName, ldc.AD_Reference_ID);
                }
                else
                {
                    embeddedSql = GetLookup_TableEmbed(language, ldc.ColumnName, tableName, ldc.AD_Reference_ID);
                }

                if (embeddedSql != null)
                {
                    displayColumn.Append('(').Append(embeddedSql).Append(')');
                }
            }
            //  number
            else if (DisplayType.IsNumeric(ldc.DisplayType))
            {
                displayColumn.Append(ToChar(columnSql, ldc.DisplayType, language.GetAD_Language()));
            }
            //  String
            else
            {
                displayColumn.Append(columnSql);
            }

            displayColumn.Append(",'-1')");
        }

        realSql.Append(displayColumn.ToString());
        realSql.Append(',').Append(tableName).Append(".IsActive");

        //  Translation
        if (isTranslated && !Env.IsBaseLanguage(language, tableName))
        {
            realSql.Append(" FROM ").Append(tableName)
                .Append(" INNER JOIN ").Append(tableName).Append("_TRL ON (")
                .Append(tableName).Append('.').Append(keyColumn)
                .Append('=').Append(tableName).Append("_Trl.").Append(keyColumn)
                .Append(" AND ").Append(tableName).Append("_Trl.AD_Language='")
                .Append(language.GetAD_Language()).Append("')");
        }
        else //	no translation
        {
            realSql.Append(" FROM ").Append(tableName);
        }

        //	Order by Display
        realSql.Append(" ORDER BY 3");
        MQuery? zoomQuery = null; //	corrected in VLookup

        if (CLogMgt.IsLevelFinest())
        {
            s_log.Fine("ColumnName=" + columnName + " - " + realSql);
        }

        var lInfo = new MLookupInfo(realSql.ToString(), tableName,
            tableName + "." + keyColumn, zoomWindow, zoomWindowPO, zoomQuery, false);
        s_cacheRefTable.Put(cacheKey, lInfo.CloneIt()!);
        return lInfo;
    } //	getLookup_TableDir

    /// <summary>
    /// Gets the embedded SQL for a table-direct lookup.
    /// </summary>
    /// <param name="language">Report language.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="baseTable">Base table.</param>
    /// <returns><c>SELECT Column FROM TableName WHERE BaseTable.ColumnName=TableName.ColumnName</c>.</returns>

    public static string GetLookup_TableDirEmbed(Language language, string? columnName, string? baseTable)
    {
        return GetLookup_TableDirEmbed(language, columnName, baseTable, columnName);
    } //  getLookup_TableDirEmbed

    /// <summary>
    /// Gets the embedded SQL for a table-direct lookup.
    /// </summary>
    /// <param name="language">Report language.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="baseTable">Base table.</param>
    /// <param name="baseColumn">Base column.</param>
    /// <returns><c>SELECT Column FROM TableName WHERE BaseTable.BaseColumn=TableName.ColumnName</c>, or <c>""</c>
    /// when the table has no identifier column.</returns>
    /// <remarks>Date/number/ID columns are quoted with the <c>ToChar</c> helper (Java: <c>DB.TO_CHAR</c>); the language
    /// literal uses <c>DB.To_String</c> (Java: <c>DB.TO_STRING</c>).</remarks>
    /// <summary>
    /// Nesting depth of the TableDir identifier chain being resolved (see the guard in
    /// <see cref="GetLookup_TableDirEmbed(Language, string?, string?, string?)"/>).
    /// </summary>
    private static int s_embedDepth;

    /// <summary>
    /// Maximum identifier-chain nesting. Java's <c>getLookup_TableDirEmbed</c> recurses through identifier columns that
    /// are themselves TableDir; a dictionary whose identifier points back at its own table would recurse forever and hang
    /// the client (each step runs a query, so it never even reaches a stack overflow). Java has no guard because its
    /// dictionary data is acyclic; this bound keeps a defective or customised dictionary from freezing the UI, and the
    /// column that hit the bound is logged so the data can be fixed.
    /// </summary>
    private const int MaxEmbedDepth = 8;

    public static string GetLookup_TableDirEmbed(Language language,
        string? columnName, string? baseTable, string? baseColumn)
    {
        //	Guard against a dictionary whose identifier chain is cyclic: Java assumes an acyclic dictionary and would
        //	recurse forever (each level runs a query, so the client freezes instead of overflowing the stack).
        if (s_embedDepth >= MaxEmbedDepth)
        {
            s_log.Log(LogLevel.Warning, "TableDir identifier chain deeper than " + MaxEmbedDepth + " at " + columnName
                + " - cyclic dictionary column? Returning empty SQL.");
            return "";
        }

        var keyColumn = MQuery.GetZoomColumnName(columnName);
        var tableName = MQuery.GetZoomTableName(columnName);

        //	get display column name (first identifier column)
        var sql = "SELECT c.ColumnName,c.IsTranslated,c.AD_Reference_ID,c.AD_Reference_Value_ID "
            + ", c.ColumnSQL " // 5
            + "FROM AD_Table t INNER JOIN AD_Column c ON (t.AD_Table_ID=c.AD_Table_ID) "
            + "WHERE TableName=?"
            + " AND c.IsIdentifier='Y' "
            + "ORDER BY c.SeqNo";
        //
        var list = new List<LookupDisplayColumn>();
        var isTranslated = false;
        //
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [tableName], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var ldc = new LookupDisplayColumn(JdbcRead.GetString(rs, 0),
                    JdbcRead.GetString(rs, 4),
                    JdbcRead.GetYesNo(rs, 1), JdbcRead.GetInt(rs, 2), JdbcRead.GetInt(rs, 3));
                list.Add(ldc);
                //	s_log.fine("getLookup_TableDirEmbed: " + ColumnName + " - " + ldc);
                //
                if (!isTranslated && ldc.IsTranslated)
                {
                    isTranslated = true;
                }
            }
        }
        catch (Exception e)
        {
            s_log.Log(LogLevel.Severe, sql, e);
            return "";
        }

        //  Do we have columns ?
        if (list.Count == 0)
        {
            s_log.Log(LogLevel.Severe, "No Identifier records found: " + columnName);
            return "";
        }

        //
        var embedSql = new StringBuilder("SELECT ");

        var size = list.Count;
        for (var i = 0; i < size; i++)
        {
            if (i > 0)
            {
                embedSql.Append("||' - '||");
            }

            var ldc = list[i];
            var columnSql = ldc.IsVirtual ? ldc.ColumnSQL : tableName + "." + ldc.ColumnName;

            //  translated
            if (ldc.IsTranslated && !Env.IsBaseLanguage(language, tableName) && !ldc.IsVirtual)
            {
                embedSql.Append(tableName).Append("_Trl.").Append(ldc.ColumnName);
            }
            //  date, number
            else if (DisplayType.IsDate(ldc.DisplayType) || DisplayType.IsNumeric(ldc.DisplayType))
            {
                embedSql.Append("NVL(" + ToChar(columnSql, ldc.DisplayType, language.GetAD_Language()) + ",'')");
            }
            //  TableDir
            else if ((ldc.DisplayType == DisplayType.TableDir || ldc.DisplayType == DisplayType.Search)
                     && ldc.ColumnName!.EndsWith("_ID", StringComparison.Ordinal))
            {
                string? embeddedSql;
                if (ldc.IsVirtual)
                {
                    s_embedDepth++;
                    try
                    {
                        embeddedSql = GetLookup_TableDirEmbed(language, ldc.ColumnName, tableName, ldc.ColumnSQL);
                    }
                    finally
                    {
                        s_embedDepth--;
                    }
                }
                else
                {
                    s_embedDepth++;
                    try
                    {
                        embeddedSql = GetLookup_TableDirEmbed(language, ldc.ColumnName, tableName);
                    }
                    finally
                    {
                        s_embedDepth--;
                    }
                }

                embedSql.Append("NVL((").Append(embeddedSql).Append("),'')");
            }
            //	Table - teo_sarca [ 1714261 ]
            else if (ldc.DisplayType == DisplayType.Table && ldc.AD_Reference_ID != 0)
            {
                string? embeddedSql;
                if (ldc.IsVirtual)
                {
                    embeddedSql = GetLookup_TableEmbed(language, ldc.ColumnSQL, tableName, ldc.AD_Reference_ID);
                }
                else
                {
                    embeddedSql = GetLookup_TableEmbed(language, ldc.ColumnName, tableName, ldc.AD_Reference_ID);
                }

                if (embeddedSql != null)
                {
                    embedSql.Append('(').Append(embeddedSql).Append(')');
                }
            }
            //	ID
            else if (DisplayType.IsID(ldc.DisplayType))
            {
                embedSql.Append("NVL(" + ToChar(columnSql, ldc.DisplayType, language.GetAD_Language()) + ",'')");
            }
            //  String
            else
            {
                embedSql.Append("NVL(").Append(columnSql).Append(",'')");
            }
        }

        embedSql.Append(" FROM ").Append(tableName);
        //  Translation
        if (isTranslated && !Env.IsBaseLanguage(language, tableName))
        {
            embedSql.Append(" INNER JOIN ").Append(tableName).Append("_TRL ON (")
                .Append(tableName).Append('.').Append(keyColumn)
                .Append('=').Append(tableName).Append("_Trl.").Append(keyColumn)
                .Append(" AND ").Append(tableName).Append("_Trl.AD_Language=")
                .Append(DB.To_String(language.GetAD_Language())).Append(')');
        }

        embedSql.Append(" WHERE ");
        // If is not virtual column - teo_sarca [ 1739530 ]
        if (!baseColumn!.Trim().StartsWith("(", StringComparison.Ordinal))
        {
            embedSql.Append(baseTable).Append('.').Append(baseColumn);
        }
        else
        {
            embedSql.Append(baseColumn);
        }

        embedSql.Append('=').Append(tableName).Append('.').Append(columnName);
        //
        return embedSql.ToString();
    } //  getLookup_TableDirEmbed

    /// <summary>
    /// Replaces global or window <c>@tag@</c> context variables in <paramref name="value"/>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    /// <remarks>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>: a
    /// behaviour-verbatim copy of Java's overload with <c>ignoreUnparsable = false</c> (the only variant this class
    /// uses), built on the ported <c>Env.GetContext</c> overloads. Delete it once <c>Env.ParseContext</c> is ported.
    /// </remarks>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        { //odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                s_log.Severe("No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                s_log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; //	token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    } //	parseContext

    /// <summary>
    /// Builds a <c>TO_CHAR</c> expression for a column and display type.
    /// </summary>
    /// <param name="columnName">Column (or column SQL) to convert.</param>
    /// <param name="displayType">Display type of the column.</param>
    /// <param name="adLanguage">AD_Language.</param>
    /// <returns>The database-specific <c>TO_CHAR</c> expression.</returns>
    /// <remarks>
    /// Substitute for Java's <c>DB.TO_CHAR</c>, which delegates to the connection's database implementation; the port's
    /// provider-neutral <c>DB</c> exposes no dialect, so the dialect is resolved here (see <c>ResolveDatabase</c>).
    /// </remarks>
    private static string ToChar(string? columnName, int displayType, string? adLanguage)
        => ResolveDatabase().TO_CHAR(columnName!, displayType, adLanguage);

    /// <summary>Resolves the database dialect used for <c>TO_CHAR</c> expressions.</summary>
    /// <returns>The ADempiere database implementation matching the configured provider kind.</returns>
    /// <remarks>
    /// Java keeps the dialect in <c>DB</c>'s static <c>s_db</c>; the port's <c>DB</c> is provider-neutral, so the kind
    /// is derived from the <c>DB.IsOracle/IsPostgreSQL</c> flags. PostgreSQL is the fallback because it is the port's
    /// primary runtime; the factory only needs the SQL text, nothing is executed here. MySQL/MariaDB were dropped at the
    /// user's request (Java supports them), so their branches are absent.
    /// </remarks>
    private static Compiere.Db.Core.AdempiereDatabase ResolveDatabase()
    {
        var type = DB.IsOracle() ? Compiere.Db.Core.Database.DB_ORACLE
            : Compiere.Db.Core.Database.DB_POSTGRESQL;
        return Compiere.Db.Core.Database.GetDatabase(type)
               ?? throw new InvalidOperationException("No database dialect for " + type);
    } //	resolveDatabase
} //  MLookupFactory
