using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Model Window Value Object: the window attributes of <c>AD_Window</c> plus its tab value objects.
/// Port of <c>org.compiere.model.GridWindowVO</c>.
/// </summary>
/// <remarks>
/// Placement: Java package <c>org.compiere.model</c> → namespace <see cref="Compiere.Model"/>; the file lives in
/// <c>Compiere\Model\Stage4</c> only because that folder is the batch staging area.
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>.</item>
/// <item><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over (no serialized form in the
/// port; same rule as <c>MLookupInfo</c>/<c>GridFieldVO</c>).</item>
/// <item><c>create</c>/<c>createTabs</c>/<c>setCtx</c>/<c>clone</c> → <see cref="Create(IDictionary{string,object?},int,int)"/>,
/// <see cref="Create(IDictionary{string,object?},int,int,int)"/>, <see cref="CreateTabs"/>, <see cref="SetCtx"/>,
/// <see cref="Clone"/> (Java names in PascalCase).</item>
/// <item><c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c> and
/// <see cref="System.Data.Common.DbDataReader"/>, released by <c>using</c> instead of the <c>finally</c> +
/// <c>DB.close</c> block; JDBC <c>getInt</c>/<c>getString</c> → the <see cref="JdbcRead"/> accessors.
/// <c>SQLException</c> → <see cref="Exception"/> (the port's DB layer exposes no JDBC exception type).</item>
/// <item><c>CLogger.get().config/log</c> → <see cref="CLogger.Get"/> with <see cref="CLogger.Config"/>/
/// <see cref="CLogger.Log(LogLevel,string,Exception?)"/>; <c>log(Level.SEVERE, …)</c> → <see cref="LogLevel.Severe"/>.</item>
/// <item><c>Env.setContext(ctx, WindowNo, key, value)</c> is not ported by the current <c>Env</c> slice, so the exact
/// Java overloads used here (string/int/boolean, window level, key <c>WindowNo|key</c>; empty string removes the key,
/// <c>boolean</c> is stored as <c>Y</c>/<c>N</c>) are reproduced by the private <see cref="SetContext"/> helpers.
/// Delete them once <c>Env</c> gains <c>SetContext</c>.</item>
/// <item><b>ASP substitution</b>: <c>org.spin.util.ASPUtil</c> is not ported, so
/// <c>ASPUtil.getInstance(ctx).getWindowTabs(windowId)</c> (the user/role/client ASP-filtered tab cache) is replaced by
/// the plain dictionary list through a generic <see cref="Query"/> over <c>AD_Tab</c>, ordered by <c>SeqNo</c> — the
/// same rows the ASP utility falls back to at "dictionary level base" (<see cref="GetWindowTabs"/>). The ASP
/// customisation filter itself is therefore not applied in this slice.</item>
/// <item><b>Peer assumption</b>: this file is part of the same Stage4 batch that also provides <c>GridTabVO.cs</c>.
/// This file calls the Java surface unchanged: <c>GridTabVO.create(wVO, tabNo, tab, isRO, onlyCurrentRows)</c> →
/// <c>GridTabVO.Create(...)</c>, <c>tab.setCtx(ctx)</c> → <c>tab.SetCtx(ctx)</c>, <c>tab.clone(ctx, windowNo)</c> →
/// <c>tab.Clone(ctx, windowNo)</c> (Java <c>protected</c> + same package ⇒ C# <c>internal</c>) and the public Java field
/// <c>IsReadOnly</c>. <c>Tabs</c> keeps the Java element type.</item>
/// <item>Null handling: Java assigns <c>vo = null</c> when the row is missing and keeps <c>IsReadWrite</c> null when the
/// role has no window access; the port keeps <c>GridWindowVO? vo</c> and <c>string? IsReadWrite</c> and tests with
/// <c>is null</c>/<c>is bool</c> instead of <c>.Value</c>. JDBC null on the NOT NULL window columns (<c>Name</c>,
/// <c>WindowType</c>) is normalized to <c>""</c>.</item>
/// </list>
/// </remarks>
public class GridWindowVO
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridWindowVO));

    /// <summary>Query window type.</summary>
    public const string WINDOWTYPE_QUERY = "Q";

    /// <summary>Transaction window type.</summary>
    public const string WINDOWTYPE_TRX = "T";

    /// <summary>Maintenance window type.</summary>
    public const string WINDOWTYPE_MMAINTAIN = "M";

    /// <summary>
    /// Creates the window value object.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number for the context.</param>
    /// <param name="AD_Window_ID">Window id.</param>
    /// <returns>The window value object, or <see langword="null"/>.</returns>
    public static GridWindowVO? Create(IDictionary<string, object?> ctx, int WindowNo, int AD_Window_ID)
    {
        return Create(ctx, WindowNo, AD_Window_ID, 0);
    }   //  create

    /// <summary>
    /// Creates the window value object.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window number for the context.</param>
    /// <param name="AD_Window_ID">Window id.</param>
    /// <param name="AD_Menu_ID">Menu id (used to resolve the window when the window id is 0).</param>
    /// <returns>The window value object, or <see langword="null"/>.</returns>
    public static GridWindowVO? Create(IDictionary<string, object?> ctx, int WindowNo, int AD_Window_ID,
        int AD_Menu_ID)
    {
        Log.Config("#" + WindowNo
            + " - AD_Window_ID=" + AD_Window_ID + "; AD_Menu_ID=" + AD_Menu_ID);
        GridWindowVO? vo = new GridWindowVO(ctx, WindowNo);
        vo.AD_Window_ID = AD_Window_ID;

        //  Get Window_ID if required	- (used by HTML UI)
        if (vo.AD_Window_ID == 0 && AD_Menu_ID != 0)
        {
            var sql = "SELECT AD_Window_ID, IsSOTrx, IsReadOnly FROM AD_Menu "
                + "WHERE AD_Menu_ID=? AND Action='W'";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, [AD_Menu_ID], null);
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    vo.AD_Window_ID = JdbcRead.GetInt(rs, 0);
                    var isSOTrx = JdbcRead.GetString(rs, 1);
                    SetContext(ctx, WindowNo, "IsSOTrx", isSOTrx is not null && isSOTrx == "Y");
                    //
                    var isReadOnly = JdbcRead.GetString(rs, 2);
                    if (isReadOnly is not null && isReadOnly == "Y")
                    {
                        vo.IsReadWrite = "Y";
                    }
                    else
                    {
                        vo.IsReadWrite = "N";
                    }
                }
            }
            catch (Exception e)
            {
                Log.Log(LogLevel.Severe, "Menu", e);
                return null;
            }

            Log.Config("AD_Window_ID=" + vo.AD_Window_ID);
        }

        //  --  Get Window
        var sqlBuilder = new System.Text.StringBuilder("SELECT Name,Description,Help,WindowType, "
            + "AD_Color_ID,AD_Image_ID,WinHeight,WinWidth, "
            + "IsSOTrx ");

        if (Env.IsBaseLanguage(vo.ctx, "AD_Window"))
        {
            sqlBuilder.Append("FROM AD_Window w WHERE w.AD_Window_ID=? AND w.IsActive='Y'");
        }
        else
        {
            sqlBuilder.Append("FROM AD_Window_vt w WHERE w.AD_Window_ID=?")
                .Append(" AND AD_Language='")
                .Append(Env.GetAD_Language(vo.ctx)).Append("'");
        }

        try
        {
            //	create statement
            using var pstmt = DB.PrepareStatement(sqlBuilder.ToString(), [vo.AD_Window_ID], null);
            // 	get data
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                vo.Name = JdbcRead.GetString(rs, 0) ?? "";
                vo.Description = JdbcRead.GetString(rs, 1) ?? "";
                vo.Help = JdbcRead.GetString(rs, 2) ?? "";
                vo.WindowType = JdbcRead.GetString(rs, 3) ?? "";
                //
                vo.AD_Color_ID = JdbcRead.GetInt(rs, 4);
                vo.AD_Image_ID = JdbcRead.GetInt(rs, 5);
                //
                vo.WinHeight = JdbcRead.GetInt(rs, 6);
                vo.WinWidth = JdbcRead.GetInt(rs, 7);
                //
                vo.IsSOTrx = "Y" == JdbcRead.GetString(rs, 8);
            }
            else
            {
                vo = null;
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, sqlBuilder.ToString(), ex);
            return null;
        }

        // Ensure ASP exceptions
        var role = MRole.GetDefault(ctx, false);
        bool? windowAccess = false;
        if (vo is not null)
        {
            windowAccess = role.GetWindowAccess(vo.AD_Window_ID);
        }

        if (vo is not null && windowAccess is null)
        {
            vo = null; //	Not found
        }

        if (vo is not null && windowAccess is bool access)
        {
            vo.IsReadWrite = access ? "Y" : "N";
        }

        if (vo is null)
        {
            Log.Log(LogLevel.Severe, "No Window - AD_Window_ID=" + AD_Window_ID
                                     + ", AD_Role_ID=" + role + " - " + sqlBuilder);
            Log.SaveError("AccessTableNoView", "(Not found)");
            return null;
        }

        //	Read Write
        if (vo.IsReadWrite is null)
        {
            Log.SaveError("AccessTableNoView", "(found)");
            return null;
        }

        //  Create Tabs
        CreateTabs(vo);
        var tabs = vo.Tabs;
        if (tabs is null || tabs.Count == 0)
        {
            return null;
        }

        return vo;
    }   //  create

    /// <summary>
    /// Creates the window tabs.
    /// </summary>
    /// <param name="mWindowVO">Window value object.</param>
    /// <returns><see langword="true"/> if tabs were created.</returns>
    private static bool CreateTabs(GridWindowVO mWindowVO)
    {
        var tabs = new List<GridTabVO>();
        mWindowVO.Tabs = tabs;
        var firstTab = true;
        var tabNo = 0;
        foreach (var tab in GetWindowTabs(mWindowVO.ctx, mWindowVO.AD_Window_ID))
        {
            if (tab.IsActive != "Y")
            {
                continue;
            }

            if (mWindowVO.AD_Table_ID == 0)
            {
                mWindowVO.AD_Table_ID = tab.AD_Table_ID;
            }

            //  Create TabVO
            var mTabVO = GridTabVO.Create(mWindowVO, tabNo, tab,
                mWindowVO.WindowType == WINDOWTYPE_QUERY, //  isRO
                mWindowVO.WindowType == WINDOWTYPE_TRX); //  onlyCurrentRows
            if (mTabVO is null && firstTab)
            {
                break; //	don't continue if first tab is null
            }

            if (mTabVO is not null)
            {
                if (!mTabVO.IsReadOnly && "N" == mWindowVO.IsReadWrite)
                {
                    mTabVO.IsReadOnly = true;
                }

                tabs.Add(mTabVO);
                tabNo++; //  must be same as mWindow.getTab(x)
                firstTab = false;
            }
        }

        //  No Tabs
        if (tabNo == 0 || tabs.Count == 0)
        {
            Log.Log(LogLevel.Severe, "No Tabs - AD_Window_ID = " + mWindowVO.AD_Window_ID);
            return false;
        }

        //	Put base table of window in ctx (for VDocAction)
        SetContext(mWindowVO.ctx, mWindowVO.WindowNo, "BaseTable_ID", mWindowVO.AD_Table_ID);
        return true;
    }   //  createTabs

    /// <summary>
    /// Returns the tabs of a window, ordered by sequence.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWindowId">AD_Window_ID.</param>
    /// <returns>The tabs (plain dictionary list; see the type remarks for the ASP substitution).</returns>
    private static List<MTab> GetWindowTabs(IDictionary<string, object?> ctx, int adWindowId)
        => new Query(ctx, MTab.Table_Name, MTab.COLUMNNAME_AD_Window_ID + "=?", null)
            .SetParameters(adWindowId)
            .SetOrderBy(MTab.COLUMNNAME_SeqNo)
            .List<MTab>();

    /**************************************************************************
     *  Private Constructor.
     *  @param Ctx context
     *  @param windowNo window no
     *************************************************************************/

    /// <summary>Creates the value object; use the static <c>Create</c> factory.</summary>
    private GridWindowVO(IDictionary<string, object?> Ctx, int windowNo)
    {
        ctx = Ctx;
        WindowNo = windowNo;
    }   //  MWindowVO

    /// <summary>Properties (context).</summary>
    public IDictionary<string, object?> ctx;

    /// <summary>Window number.</summary>
    public int WindowNo;

    /// <summary>Window.</summary>
    public int AD_Window_ID = 0;

    /// <summary>Name.</summary>
    public string Name = "";

    /// <summary>Description.</summary>
    public string Description = "";

    /// <summary>Help.</summary>
    public string Help = "";

    /// <summary>Window type.</summary>
    public string WindowType = "";

    /// <summary>Image.</summary>
    public int AD_Image_ID = 0;

    /// <summary>Color.</summary>
    public int AD_Color_ID = 0;

    /// <summary>Read-write access (<c>Y</c>/<c>N</c>), or <see langword="null"/> when unknown.</summary>
    public string? IsReadWrite = null;

    /// <summary>Window width.</summary>
    public int WinWidth = 0;

    /// <summary>Window height.</summary>
    public int WinHeight = 0;

    /// <summary>Sales-order transaction.</summary>
    public bool IsSOTrx = false;

    /// <summary>Tabs (contains <c>GridTabVO</c> elements).</summary>
    public List<GridTabVO>? Tabs = null;

    /// <summary>Base table.</summary>
    public int AD_Table_ID = 0;

    /// <summary>Sets the context, including the contained elements.</summary>
    /// <param name="newCtx">Context.</param>
    public void SetCtx(IDictionary<string, object?> newCtx)
    {
        ctx = newCtx;
        var tabs = Tabs!;
        for (var i = 0; i < tabs.Count; i++)
        {
            var tab = tabs[i];
            tab.SetCtx(newCtx);
        }
    }   //  setCtx

    /// <summary>Clones the window value object for another window number.</summary>
    /// <param name="windowNo">New window number.</param>
    /// <returns>The clone, or <see langword="null"/>.</returns>
    public GridWindowVO? Clone(int windowNo)
    {
        GridWindowVO? clone = null;
        try
        {
            clone = new GridWindowVO(ctx, windowNo);
            clone.AD_Window_ID = AD_Window_ID;
            clone.Name = Name;
            clone.Description = Description;
            clone.Help = Help;
            clone.WindowType = WindowType;
            clone.AD_Image_ID = AD_Image_ID;
            clone.AD_Color_ID = AD_Color_ID;
            clone.IsReadWrite = IsReadWrite;
            clone.WinWidth = WinWidth;
            clone.WinHeight = WinHeight;
            clone.IsSOTrx = IsSOTrx;
            SetContext(ctx, windowNo, "IsSOTrx", clone.IsSOTrx);
            clone.AD_Table_ID = AD_Table_ID;
            SetContext(ctx, windowNo, "BaseTable_ID", clone.AD_Table_ID);
            //
            var cloneTabs = new List<GridTabVO>();
            clone.Tabs = cloneTabs;
            var tabs = Tabs!;
            for (var i = 0; i < tabs.Count; i++)
            {
                var tab = tabs[i];
                var cloneTab = tab.Clone(clone.ctx, windowNo);
                if (cloneTab is null)
                {
                    return null;
                }

                cloneTabs.Add(cloneTab);
            }
        }
        catch (Exception)
        {
            clone = null;
        }

        return clone;
    }	//	clone

    /// <summary>Sets a window context value (Java <c>Env.setContext(Properties, int, String, String)</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value; empty removes the key.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, string? value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value))
        {
            ctx.Remove(windowNo + "|" + context);
        }
        else
        {
            ctx[windowNo + "|" + context] = value;
        }
    }   //	setContext

    /// <summary>Sets a window context value from an <see cref="int"/>.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, int value)
    {
        if (ctx is null || context is null)
        {
            return;
        }

        ctx[windowNo + "|" + context] = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }   //	setContext

    /// <summary>Sets a window context value from a <see cref="bool"/> (<c>Y</c>/<c>N</c>).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="context">Context key.</param>
    /// <param name="value">Value.</param>
    private static void SetContext(IDictionary<string, object?>? ctx, int windowNo, string? context, bool value)
        => SetContext(ctx, windowNo, context, value ? "Y" : "N");
}   //  MWindowVO
