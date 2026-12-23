using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tab Model Value Object: the attributes of <c>AD_Tab</c> plus the tab's field value objects.
/// Port of <c>org.compiere.model.GridTabVO</c>.
/// </summary>
/// <remarks>
/// Placement: Java package <c>org.compiere.model</c> → namespace <see cref="Compiere.Model"/>; the file lives in
/// <c>Compiere\Model\Stage4</c> only because that folder is the batch staging area (the Java package name is what the
/// namespace reproduces). Written as part of the GridField/GridFieldVO/GridWindowVO batch: both <c>GridWindowVO</c> and
/// <c>GridTab</c> consume it.
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>ArrayList</c> → <see cref="List{T}"/>.</item>
/// <item><c>implements Serializable, Evaluatee</c>: <see cref="Evaluatee"/> is kept;
/// <c>serialVersionUID</c> is not carried over (no serialized form in the port).</item>
/// <item><c>create</c>/<c>loadTabDetails</c>/<c>createFields</c>/<c>setCtx</c>/<c>get_ValueAsString</c>/<c>clone</c>/
/// <c>getFields</c>/<c>isInitFields</c> → Java names in PascalCase. Java's <c>protected clone</c> (same package access)
/// becomes <see cref="Clone"/> <c>internal</c>.</item>
/// <item>The Java generated <c>X_AD_Tab</c> boolean helpers inherited by <c>MTab</c> (<c>isTranslationTab()</c>,
/// <c>isAdvancedTab()</c>, <c>isInfoTab()</c>, <c>isReadOnly()</c>, <c>isInsertRecord()</c>, <c>isSingleRow()</c>,
/// <c>isHasTree()</c>, <c>isSortTab()</c>) are <c>string</c> <c>Y</c>/<c>N</c> properties in the port's generated model,
/// so they are tested as <c>tab.IsXxx == "Y"</c> (the same comparison the Java generated getter performs).</item>
/// <item><c>MTable</c> in the port exposes only part of the Java getters: <c>getReplicationType()</c> and
/// <c>isHighVolume()</c> are read through the generic <see cref="PO"/> accessors (<c>Get_ValueAsString</c> with the same
/// column names), like <c>GridFieldVO</c> does for <c>MColumn</c>.</item>
/// <item><b>Env members not ported</b>, reproduced privately with the exact Java bodies:
/// <c>Env.setContext(ctx, WindowNo, TabNo, key, value)</c> (<see cref="SetContextTab"/>: key
/// <c>WindowNo|TabNo|key</c>, null value becomes <c>"0"</c> for <c>*_ID</c> keys and <c>""</c> otherwise),
/// <c>Env.isBaseTranslation(tableName)</c> (<see cref="IsBaseTranslation"/>: <c>AD*</c> or <c>C_Country_Trl</c>) and
/// <c>Env.isMultiLingualDocument(ctx)</c> (<see cref="IsMultiLingualDocument"/>:
/// <c>MClient.get(ctx).isMultiLingualDocument()</c> → the generated flag).</item>
/// <item><b>ASP substitution</b> in <see cref="CreateFields"/>: <c>org.spin.util.ASPUtil</c> is not ported, so
/// <c>ASPUtil.getInstance(ctx).getWindowFields(tabId)</c> is replaced by the ported <see cref="MTab.GetFields"/> of the
/// same tab (the plain dictionary list ordered by <c>SeqNo</c>, the ASP utility's "dictionary level base" fallback); the
/// ASP customisation filter itself is not applied in this slice. Java's null-checking <c>Optional</c> dance around the
/// (never-null) ASP singleton and the tab VO collapses to a plain loop with the same effect.</item>
/// <item><c>MTable.get</c> returns a nullable <c>MTable?</c> in the port; Java would throw on a missing table, so the
/// value is used with the null-forgiving operator where Java NPEs (no extra behaviour is added).</item>
/// <item><b>Java bug kept verbatim</b>: <c>loadTabDetails</c> calls <c>vo.WhereClause.replaceAll("=null", " IS NULL ")</c>
/// without assigning the result, so the replacement has no effect; the call is reproduced unchanged (comment only).</item>
/// <item><c>GridFieldVO.create</c> receives <c>gridTabValueObject.IsReadOnly</c> as the tab read-only flag, exactly as
/// Java passes <c>IsReadOnly</c>.</item>
/// </list>
/// </remarks>
public class GridTabVO : Evaluatee
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridTabVO));

    /**************************************************************************
     *	Create MTab VO
     *
     *  @param wVO value object
     *  @param tabNo tab no
     *  @param tab tab model object from AD_Tab
     *  @param isRO true if window is r/o
     *  @param onlyCurrentRows if true query is limited to not processed records
     *  @return TabVO
     *************************************************************************/

    /// <summary>Creates the tab value object.</summary>
    /// <param name="wVO">Window value object.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="tab">The <c>AD_Tab</c> row.</param>
    /// <param name="isRO"><see langword="true"/> if the window is read-only.</param>
    /// <param name="onlyCurrentRows"><see langword="true"/> if the query is limited to not-processed records.</param>
    /// <returns>The tab value object, or <see langword="null"/>.</returns>
    public static GridTabVO? Create(GridWindowVO wVO, int tabNo, MTab tab,
        bool isRO, bool onlyCurrentRows)
    {
        Log.Config("#" + tabNo);

        var vo = new GridTabVO(wVO.ctx, wVO.WindowNo);
        vo.AD_Window_ID = wVO.AD_Window_ID;
        vo.TabNo = tabNo;
        //
        if (!LoadTabDetails(vo, tab))
        {
            return null;
        }

        if (isRO)
        {
            Log.Fine("Tab is ReadOnly");
            vo.IsReadOnly = true;
        }

        vo.onlyCurrentRows = onlyCurrentRows;

        //  Create Fields
        if (vo.IsSortTab)
        {
            vo.Fields = new List<GridFieldVO>(); //	dummy
        }

        return vo;
    }	//	create

    /// <summary>Loads the tab details from the <c>AD_Tab</c> row into the value object.</summary>
    /// <param name="vo">Tab value object.</param>
    /// <param name="tab">Tab model object from <c>AD_Tab</c>.</param>
    /// <returns><see langword="true"/> if read ok.</returns>
    private static bool LoadTabDetails(GridTabVO vo, MTab tab)
    {
        var role = MRole.GetDefault(vo.ctx, false);
        var showTrl = "Y".Equals(Env.GetContext(vo.ctx, "#ShowTrl"));
        var showAcct = "Y".Equals(Env.GetContext(vo.ctx, "#ShowAcct"));
        var showAdvanced = "Y".Equals(Env.GetContext(vo.ctx, "#ShowAdvanced"));
        //	TODO: Translation
        vo.AD_Tab_ID = tab.AD_Tab_ID;
        SetContextTab(vo.ctx, vo.WindowNo, vo.TabNo, GridTab.CTX_AD_Tab_ID,
            vo.AD_Tab_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
        vo.Name = tab.Name ?? "";
        SetContextTab(vo.ctx, vo.WindowNo, vo.TabNo, GridTab.CTX_Name, vo.Name);
        var table = MTable.Get(vo.ctx, tab.AD_Table_ID)!;
        //	Translation Tab	**
        if (tab.IsTranslationTab == "Y")
        {
            //	Document Translation
            vo.TableName = table.GetTableName();
            if (!IsBaseTranslation(vo.TableName) //	C_UOM, ...
                && !IsMultiLingualDocument(vo.ctx))
            {
                showTrl = false;
            }

            if (!showTrl)
            {
                Log.Config("TrlTab Not displayed - AD_Tab_ID="
                           + vo.AD_Tab_ID + "=" + vo.Name + ", Table=" + vo.TableName
                           + ", BaseTrl=" + IsBaseTranslation(vo.TableName)
                           + ", MultiLingual=" + IsMultiLingualDocument(vo.ctx));
                return false;
            }
        }

        //	Advanced Tab	**
        if (!showAdvanced && tab.IsAdvancedTab == "Y")
        {
            Log.Config("AdvancedTab Not displayed - AD_Tab_ID="
                       + vo.AD_Tab_ID + " " + vo.Name);
            return false;
        }

        //	Accounting Info Tab	**
        if (!showAcct && tab.IsInfoTab == "Y")
        {
            Log.Fine("AcctTab Not displayed - AD_Tab_ID="
                     + vo.AD_Tab_ID + " " + vo.Name);
            return false;
        }

        //	DisplayLogic
        vo.DisplayLogic = tab.DisplayLogic;

        //	Access Level
        vo.AccessLevel = table.GetAccessLevel();
        if (!role.CanView(vo.ctx, vo.AccessLevel)) //	No Access
        {
            Log.Fine("No Role Access - AD_Tab_ID=" + vo.AD_Tab_ID + " " + vo.Name);
            return false;
        } //	Used by MField.getDefault

        SetContextTab(vo.ctx, vo.WindowNo, vo.TabNo, GridTab.CTX_AccessLevel, vo.AccessLevel);

        //	Table Access
        vo.AD_Table_ID = tab.AD_Table_ID;
        SetContextTab(vo.ctx, vo.WindowNo, vo.TabNo, GridTab.CTX_AD_Table_ID,
            vo.AD_Table_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!role.IsTableAccess(vo.AD_Table_ID, true))
        {
            Log.Config("No Table Access - AD_Tab_ID="
                       + vo.AD_Tab_ID + " " + vo.Name);
            return false;
        }

        if (tab.IsReadOnly == "Y")
        {
            vo.IsReadOnly = true;
        }

        vo.ReadOnlyLogic = tab.ReadOnlyLogic;
        var readOnlyLogic = vo.ReadOnlyLogic;
        //	BR [162]
        if (!vo.IsReadOnly && readOnlyLogic != null)
        {
            vo.IsReadOnly = Evaluator.EvaluateLogic(vo, readOnlyLogic);
        }

        if (tab.IsInsertRecord != "Y")
        {
            vo.IsInsertRecord = false;
        }

        //
        vo.Description = tab.Description ?? "";
        vo.Help = tab.Help ?? "";

        if (tab.IsSingleRow == "Y")
        {
            vo.IsSingleRow = true;
        }

        if (tab.HasTree == "Y")
        {
            vo.HasTree = true;
        }

        vo.AD_Table_ID = tab.AD_Table_ID;
        vo.TableName = table.GetTableName();
        if (table.IsView())
        {
            vo.IsView = true;
        }

        vo.AD_Column_ID = tab.AD_Column_ID; //  Primary Link Column
        vo.Parent_Column_ID = tab.Parent_Column_ID; // Parent tab link column

        // TODO: see it
        if (table.IsSecurityEnabled())
        {
            vo.IsSecurityEnabled = true;
        }

        if (table.IsDeleteable())
        {
            vo.IsDeleteable = true;
        }

        if (ColumnYesNo(table, "IsHighVolume"))
        {
            vo.IsHighVolume = true;
        }

        vo.CommitWarning = tab.CommitWarning ?? "";
        var whereClause = tab.WhereClause ?? "";
        //jz col=null not good for Derby
        if (whereClause.IndexOf("=null", StringComparison.Ordinal) > 0)
        {
            // Java calls replaceAll without assigning the result (line 195) - kept verbatim, no effect.
            _ = whereClause.Replace("=null", " IS NULL ");
        }

        // Where Clauses should be surrounded by parenthesis - teo_sarca, BF [ 1982327 ]
        if (whereClause.Trim().Length > 0)
        {
            whereClause = "(" + whereClause + ")";
        }

        vo.WhereClause = whereClause;

        vo.OrderByClause = tab.OrderByClause ?? "";

        vo.AD_Process_ID = tab.AD_Process_ID;
        vo.AD_Image_ID = tab.AD_Image_ID;
        vo.Included_Tab_ID = tab.Included_Tab_ID;
        //
        vo.TabLevel = tab.TabLevel;
        //
        vo.IsSortTab = tab.IsSortTab == "Y";
        if (vo.IsSortTab)
        {
            vo.AD_ColumnSortOrder_ID = tab.AD_ColumnSortOrder_ID;
            vo.AD_ColumnSortYesNo_ID = tab.AD_ColumnSortYesNo_ID;
        }

        //
        //	Replication Type - set R/O if Reference
        vo.ReplicationType = ColumnString(table, "ReplicationType") ?? "";
        if (!global::Compiere.Util.Util.IsEmpty(vo.ReplicationType)
            && "R".Equals(vo.ReplicationType))
        {
            vo.IsReadOnly = true;
        }

        return true;
    }	//	loadTabDetails

    /**************************************************************************
     *  Create Tab Fields
     *  @param gridTabVO tab value object
     *  @return true if fields were created
     *************************************************************************/

    /// <summary>Creates the tab fields.</summary>
    /// <param name="gridTabVO">Tab value object.</param>
    /// <returns><see langword="true"/> if fields were created.</returns>
    private static bool CreateFields(GridTabVO gridTabVO)
    {
        var gridFieldVOList = new List<GridFieldVO>();
        foreach (var field in MTab.Get(gridTabVO.ctx, gridTabVO.AD_Tab_ID)!.GetFields(true, null))
        {
            var gridFieldVO = GridFieldVO.Create(gridTabVO.ctx,
                gridTabVO.WindowNo, gridTabVO.TabNo,
                gridTabVO.AD_Window_ID, gridTabVO.AD_Tab_ID,
                gridTabVO.IsReadOnly, field);
            gridFieldVOList.Add(gridFieldVO);
        }

        gridTabVO.Fields = gridFieldVOList;
        gridTabVO.initFields = true;
        return gridFieldVOList.Count != 0;
    }   //  createFields

    /**************************************************************************
     *  Private constructor - must use Factory
     *  @param Ctx context
     *  @param windowNo window
     *************************************************************************/

    /// <summary>Creates the value object; use <see cref="Create"/>.</summary>
    private GridTabVO(IDictionary<string, object?> Ctx, int windowNo)
    {
        ctx = Ctx;
        WindowNo = windowNo;
    }   //  MTabVO

    /// <summary>Context (replicated).</summary>
    public IDictionary<string, object?> ctx;

    /// <summary>Window No (replicated).</summary>
    public int WindowNo;

    /// <summary>AD Window (replicated).</summary>
    public int AD_Window_ID;

    /// <summary>Tab No (not AD_Tab_ID) 0..</summary>
    public int TabNo;

    /// <summary>Tab ID.</summary>
    public int AD_Tab_ID;

    /// <summary>Name.</summary>
    public string Name = "";

    /// <summary>Description.</summary>
    public string Description = "";

    /// <summary>Help.</summary>
    public string Help = "";

    /// <summary>Single row.</summary>
    public bool IsSingleRow = false;

    /// <summary>Read only.</summary>
    public bool IsReadOnly = false;

    /// <summary>Insert record.</summary>
    public bool IsInsertRecord = true;

    /// <summary>Tree.</summary>
    public bool HasTree = false;

    /// <summary>Table.</summary>
    public int AD_Table_ID;

    /// <summary>Primary link column.</summary>
    public int AD_Column_ID = 0;

    /// <summary>Parent tab link column.</summary>
    public int Parent_Column_ID = 0;

    /// <summary>Table name.</summary>
    public string? TableName;

    /// <summary>Table is a view.</summary>
    public bool IsView = false;

    /// <summary>Table access level.</summary>
    public string? AccessLevel;

    /// <summary>Security.</summary>
    public bool IsSecurityEnabled = false;

    /// <summary>Table deleteable.</summary>
    public bool IsDeleteable = false;

    /// <summary>Table high volume.</summary>
    public bool IsHighVolume = false;

    /// <summary>Process.</summary>
    public int AD_Process_ID = 0;

    /// <summary>Commit warning.</summary>
    public string? CommitWarning;

    /// <summary>Where clause.</summary>
    public string? WhereClause;

    /// <summary>Order by clause.</summary>
    public string? OrderByClause;

    /// <summary>Tab read-only logic.</summary>
    public string? ReadOnlyLogic;

    /// <summary>Tab display logic.</summary>
    public string? DisplayLogic;

    /// <summary>Level.</summary>
    public int TabLevel = 0;

    /// <summary>Image.</summary>
    public int AD_Image_ID = 0;

    /// <summary>Included tab.</summary>
    public int Included_Tab_ID = 0;

    /// <summary>Replication type.</summary>
    public string ReplicationType = "L";

    /// <summary>Sort tab.</summary>
    public bool IsSortTab = false;

    /// <summary>Column sort.</summary>
    public int AD_ColumnSortOrder_ID = 0;

    /// <summary>Column displayed.</summary>
    public int AD_ColumnSortYesNo_ID = 0;

    /// <summary>Only current rows (derived).</summary>
    public bool onlyCurrentRows = true;

    /// <summary>Only current days (derived).</summary>
    public int onlyCurrentDays = 0;

    /// <summary>Fields (contains <c>GridFieldVO</c> entities).</summary>
    private List<GridFieldVO>? Fields = null;

    /// <summary>Whether the fields have been initialized.</summary>
    private bool initFields = false;

    /// <summary>Returns the fields, creating them on first use.</summary>
    /// <returns>The fields, or <see langword="null"/>.</returns>
    public List<GridFieldVO>? GetFields()
    {
        if (!initFields)
        {
            CreateFields(this);
        }

        return Fields;
    }

    /// <summary>Sets the context, including the contained elements.</summary>
    /// <param name="newCtx">New context.</param>
    public void SetCtx(IDictionary<string, object?> newCtx)
    {
        ctx = newCtx;
        var fields = Fields;
        if (fields != null)
        {
            for (var i = 0; i < fields.Count; i++)
            {
                var field = fields[i];
                field.SetCtx(newCtx);
            }
        }
    }   //  setCtx

    /// <summary>Returns the variable value (Evaluatee).</summary>
    /// <param name="variableName">Variable name.</param>
    /// <returns>The value.</returns>
    public string? Get_ValueAsString(string? variableName)
    {
        return Env.GetContext(ctx, WindowNo, variableName, false); // not just window
    }	//	get_ValueAsString

    /// <summary>Clones the tab value object for another window number.</summary>
    /// <param name="Ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <returns>The clone, or <see langword="null"/>.</returns>
    internal GridTabVO? Clone(IDictionary<string, object?> Ctx, int windowNo)
    {
        var clone = new GridTabVO(Ctx, windowNo);
        clone.AD_Window_ID = AD_Window_ID;
        clone.TabNo = TabNo;
        SetContextTab(Ctx, windowNo, clone.TabNo, GridTab.CTX_AD_Tab_ID,
            clone.AD_Tab_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));
        //
        clone.AD_Tab_ID = AD_Tab_ID;
        clone.Name = Name;
        SetContextTab(Ctx, windowNo, clone.TabNo, GridTab.CTX_Name, clone.Name);
        clone.Description = Description;
        clone.Help = Help;
        clone.IsSingleRow = IsSingleRow;
        clone.IsReadOnly = IsReadOnly;
        clone.IsInsertRecord = IsInsertRecord;
        clone.HasTree = HasTree;
        clone.AD_Table_ID = AD_Table_ID;
        clone.AD_Column_ID = AD_Column_ID;
        clone.Parent_Column_ID = Parent_Column_ID;
        clone.TableName = TableName;
        clone.IsView = IsView;
        clone.AccessLevel = AccessLevel;
        clone.IsSecurityEnabled = IsSecurityEnabled;
        clone.IsDeleteable = IsDeleteable;
        clone.IsHighVolume = IsHighVolume;
        clone.AD_Process_ID = AD_Process_ID;
        clone.CommitWarning = CommitWarning;
        clone.WhereClause = WhereClause;
        clone.OrderByClause = OrderByClause;
        clone.ReadOnlyLogic = ReadOnlyLogic;
        clone.DisplayLogic = DisplayLogic;
        clone.TabLevel = TabLevel;
        clone.AD_Image_ID = AD_Image_ID;
        clone.Included_Tab_ID = Included_Tab_ID;
        clone.ReplicationType = ReplicationType;
        SetContextTab(Ctx, windowNo, clone.TabNo, GridTab.CTX_AccessLevel, clone.AccessLevel);
        SetContextTab(Ctx, windowNo, clone.TabNo, GridTab.CTX_AD_Table_ID,
            clone.AD_Table_ID.ToString(System.Globalization.CultureInfo.InvariantCulture));

        //
        clone.IsSortTab = IsSortTab;
        clone.AD_ColumnSortOrder_ID = AD_ColumnSortOrder_ID;
        clone.AD_ColumnSortYesNo_ID = AD_ColumnSortYesNo_ID;
        //  Derived
        clone.onlyCurrentRows = true;
        clone.onlyCurrentDays = 0;

        var cloneFields = new List<GridFieldVO>();
        clone.Fields = cloneFields;
        var fields = Fields!;
        for (var i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            var cloneField = field.Clone(Ctx, windowNo, TabNo,
                AD_Window_ID, AD_Tab_ID, IsReadOnly);
            if (cloneField == null)
            {
                return null;
            }

            cloneFields.Add(cloneField);
        }

        return clone;
    }	//	clone

    /// <summary>Returns whether the fields have been initialized.</summary>
    /// <returns><see langword="true"/> if initialized.</returns>
    public bool IsInitFields()
    {
        return initFields;
    }

    /**************************************************************************
     *  Helpers reproducing the unported Env / MTable / MClient members
     *************************************************************************/

    /// <summary>Sets a window/tab context value (Java <c>Env.setContext(Properties, int, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="tabNo">Tab number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; null becomes <c>"0"</c> for <c>*_ID</c> keys and <c>""</c> otherwise.</param>
    private static void SetContextTab(IDictionary<string, object?>? ctx, int windowNo, int tabNo, string? context,
        string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (value is null)
        {
            value = context.EndsWith("_ID", StringComparison.Ordinal) ? "0" : "";
        }

        ctx[windowNo + "|" + tabNo + "|" + context] = value;
    }	//	setContext

    /// <summary>Java <c>Env.isBaseTranslation(String)</c>: the table is in base translation.</summary>
    /// <param name="tableName">Table name.</param>
    /// <returns><see langword="true"/> if the table is an <c>AD</c> table or <c>C_Country_Trl</c>.</returns>
    private static bool IsBaseTranslation(string? tableName)
    {
        if (tableName is null)
        {
            return false;
        }

        if (tableName.StartsWith("AD", StringComparison.Ordinal)
            || tableName.Equals("C_Country_Trl"))
        {
            return true;
        }

        return false;
    }

    /// <summary>Java <c>Env.isMultiLingualDocument(Properties)</c>.</summary>
    /// <param name="ctx">Context.</param>
    /// <returns><see langword="true"/> if the client uses multi-lingual documents.</returns>
    private static bool IsMultiLingualDocument(IDictionary<string, object?> ctx)
        => MClient.Get(ctx).IsMultiLingualDocument == "Y";

    /// <summary>Reads a text column of <paramref name="table"/> through the generic PO accessor.</summary>
    /// <param name="table">Table model.</param>
    /// <param name="columnName">Column name (see the type remarks).</param>
    /// <returns>The column value, or <see langword="null"/>.</returns>
    private static string? ColumnString(MTable table, string columnName)
        => table.Get_ValueAsString(table.GetColumnIndex(columnName));

    /// <summary>Reads a <c>Y</c>/<c>N</c> column of <paramref name="table"/> through the generic PO accessor.</summary>
    /// <param name="table">Table model.</param>
    /// <param name="columnName">Column name (see the type remarks).</param>
    /// <returns><see langword="true"/> when the column is <c>Y</c>.</returns>
    private static bool ColumnYesNo(MTable table, string columnName)
        => ColumnString(table, columnName) == "Y";
}   //  MTabVO
