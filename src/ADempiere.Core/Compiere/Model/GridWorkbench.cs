using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Window Workbench Model.
/// Port of <c>org.compiere.model.GridWorkbench</c> (539 Java lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para>Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>ArrayList&lt;WBWindow&gt;</c> → <see cref="List{T}"/>; the
/// <c>java.io.Serializable</c> marker and <c>serialVersionUID</c> have no C# counterpart and are
/// omitted.</description></item>
/// <item><description><c>java.sql.PreparedStatement</c>/<c>ResultSet</c> →
/// <c>DB.PrepareStatement(sql, parameters, trxName)</c> with <see cref="DbDataReader"/> and the JDBC-semantics accessors
/// of <see cref="JdbcRead"/> (JDBC's 1-based column indexes become 0-based). Java's explicit <c>rs.close()</c> /
/// <c>pstmt.close()</c> are the <c>using</c> disposals of the port.</description></item>
/// <item><description><b>Swing/AWT types</b> (this is the whole Swing dependence of the class):
/// <c>javax.swing.Icon</c> and <c>java.awt.Image</c> do not exist in the port, and the ported
/// <see cref="GridWindow"/> exposes neither an icon nor an image accessor, so <see cref="GetIcon"/> and
/// <see cref="GetImage"/> keep the Java signatures (as <see cref="object"/>? results) and the Java index validation but
/// can only return <see langword="null"/> (documented GAP at the call site). <c>java.awt.Dimension</c> is unavailable for
/// the same reason; <see cref="GetWindowSize"/> returns <see cref="object"/>? and, like the Java body, always returns
/// <see langword="null"/>.</description></item>
/// <item><description><b>Port types</b>: <c>GridWindow</c> is the ported class of the same name
/// (<c>getAD_Color_ID()</c> → <see cref="GridWindow.GetColorId"/>, <c>dispose()</c> →
/// <see cref="GridWindow.Dispose"/>); <c>MQuery.getEqualQuery</c> → <see cref="MQuery.GetEqualQuery(string, object?)"/>.
/// <c>IllegalArgumentException</c> → <see cref="ArgumentException"/>.</description></item>
/// <item><description><b>Dispose</b>: Java nulls the window list after clearing it, which makes every later access throw an
/// NPE. The port keeps the (now empty) list instead of introducing a null state, so later calls return 0 / -1 exactly as
/// they would for an empty workbench.</description></item>
/// </list>
/// </remarks>
public class GridWorkbench
{
    /// <summary>Window.</summary>
    public const int TYPE_WINDOW = 1;

    /// <summary>Form.</summary>
    public const int TYPE_FORM = 2;

    /// <summary>Process.</summary>
    public const int TYPE_PROCESS = 3;

    /// <summary>Task.</summary>
    public const int TYPE_TASK = 4;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridWorkbench));

    /// <summary>Properties (Java <c>m_ctx</c>).</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>List of windows (Java <c>m_windows</c>).</summary>
    private List<WBWindow> m_windows = [];

    /// <summary>Workbench (Java <c>AD_Workbench_ID</c>).</summary>
    private int AD_Workbench_ID;

    /// <summary>Name (Java <c>Name</c>).</summary>
    private string Name = "";

    /// <summary>Description (Java <c>Description</c>).</summary>
    private string Description = "";

    /// <summary>Help (Java <c>Help</c>).</summary>
    private string Help = "";

    /// <summary>Link column (Java <c>AD_Column_ID</c>).</summary>
    private int AD_Column_ID;

    /// <summary>Image (Java <c>AD_Image_ID</c>).</summary>
    private int AD_Image_ID;

    /// <summary>Color (Java <c>AD_Color_ID</c>).</summary>
    private int AD_Color_ID;

    /// <summary>Goal (Java <c>PA_Goal_ID</c>).</summary>
    private int PA_Goal_ID;

    /// <summary>Link column name (Java <c>ColumnName</c>).</summary>
    private string ColumnName = "";

    /// <summary>Workbench Model Constructor.</summary>
    /// <param name="ctx">Context.</param>
    public GridWorkbench(IDictionary<string, object?> ctx)
    {
        m_ctx = ctx;
    } //  MWorkbench

    /// <summary>No Workbench - Just Frame for Window.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adWindowId">Window.</param>
    public GridWorkbench(IDictionary<string, object?> ctx, int adWindowId)
    {
        m_ctx = ctx;
        m_windows.Add(new WBWindow(TYPE_WINDOW, adWindowId));
    } //  MWorkbench

    /// <summary>Init Workbench.</summary>
    /// <param name="adWorkbenchId">Workbench.</param>
    /// <returns>Whether it was initialized.</returns>
    public bool InitWorkbench(int adWorkbenchId)
    {
        AD_Workbench_ID = adWorkbenchId;
        //  Get WB info
        string sql;
        if (Env.IsBaseLanguage(m_ctx, "AD_Workbench"))
        {
            sql = "SELECT w.Name,w.Description,w.Help,"                         //  1..3
                  + " w.AD_Column_ID,w.AD_Image_ID,w.AD_Color_ID,w.PA_Goal_ID,"   //  4..7
                  + " c.ColumnName "                                              //  8
                  + "FROM AD_Workbench w, AD_Column c "
                  + "WHERE w.AD_Workbench_ID=?"                   //  #1
                  + " AND w.IsActive='Y'"
                  + " AND w.AD_Column_ID=c.AD_Column_ID";
        }
        else
        {
            sql = "SELECT t.Name,t.Description,t.Help,"
                  + " w.AD_Column_ID,w.AD_Image_ID,w.AD_Color_ID,w.PA_Goal_ID,"
                  + " c.ColumnName "
                  + "FROM AD_Workbench w, AD_Workbench_Trl t, AD_Column c "
                  + "WHERE w.AD_Workbench_ID=?"                   //  #1
                  + " AND w.IsActive='Y'"
                  + " AND w.AD_Workbench_ID=t.AD_Workbench_ID"
                  + " AND t.AD_Language='" + Env.GetAD_Language(m_ctx) + "'"
                  + " AND w.AD_Column_ID=c.AD_Column_ID";
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [AD_Workbench_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                Name = JdbcRead.GetString(rs, 0) ?? "";
                Description = JdbcRead.GetString(rs, 1) ?? "";
                Help = JdbcRead.GetString(rs, 2) ?? "";
                //
                AD_Column_ID = JdbcRead.GetInt(rs, 3);
                AD_Image_ID = JdbcRead.GetInt(rs, 4);
                AD_Color_ID = JdbcRead.GetInt(rs, 5);
                PA_Goal_ID = JdbcRead.GetInt(rs, 6);
                ColumnName = JdbcRead.GetString(rs, 7) ?? "";
            }
            else
            {
                AD_Workbench_ID = 0;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        if (AD_Workbench_ID == 0)
        {
            return false;
        }

        return InitWorkbenchWindows();
    } //  initWorkbench

    /// <summary>String Representation.</summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        return "MWorkbench ID=" + AD_Workbench_ID + " " + Name
               + ", windows=" + m_windows.Count + ", LinkColumn=" + ColumnName;
    } //  toString

    /// <summary>Dispose.</summary>
    public void Dispose()
    {
        for (var i = 0; i < m_windows.Count; i++)
        {
            Dispose(i);
        }

        m_windows.Clear();
        //	Java also sets m_windows = null (any later access would throw an NPE); the port keeps the empty list.
    } //  dispose

    /// <summary>Get Workbench Query.</summary>
    /// <returns><c>ColumnName=@#ColumnName@</c>.</returns>
    public MQuery GetQuery()
    {
        return MQuery.GetEqualQuery(ColumnName, "@#" + ColumnName + "@");
    } //  getQuery

    /*************************************************************************/

    /// <summary>Get Workbench.</summary>
    /// <returns>Workbench id.</returns>
    public int GetAD_Workbench_ID()
    {
        return AD_Workbench_ID;
    }

    /// <summary>Get Name.</summary>
    /// <returns>Name.</returns>
    public string GetName()
    {
        return Name;
    }

    /// <summary>Get Description.</summary>
    /// <returns>Description.</returns>
    public string GetDescription()
    {
        return Description;
    }

    /// <summary>Get Help.</summary>
    /// <returns>Help.</returns>
    public string GetHelp()
    {
        return Help;
    }

    /// <summary>Get Link AD_Column_ID.</summary>
    /// <returns>Column.</returns>
    public int GetAD_Column_ID()
    {
        return AD_Column_ID;
    }

    /// <summary>Get AD_Image_ID.</summary>
    /// <returns>Image.</returns>
    public int GetAD_Image_ID()
    {
        return AD_Image_ID;
    }

    /// <summary>Get AD_Color_ID.</summary>
    /// <returns>Color.</returns>
    public int GetAD_Color_ID()
    {
        return AD_Color_ID;
    }

    /// <summary>Get PA_Goal_ID.</summary>
    /// <returns>Goal.</returns>
    public int GetPA_Goal_ID()
    {
        return PA_Goal_ID;
    }

    /*************************************************************************/

    /// <summary>Init Workbench Windows.</summary>
    /// <returns>Whether the init was ok.</returns>
    private bool InitWorkbenchWindows()
    {
        var sql = "SELECT AD_Window_ID, AD_Form_ID, AD_Process_ID, AD_Task_ID "
                  + "FROM AD_WorkbenchWindow "
                  + "WHERE AD_Workbench_ID=? AND IsActive='Y'"
                  + "ORDER BY SeqNo";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [AD_Workbench_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var adWindowId = JdbcRead.GetInt(rs, 0);
                var adFormId = JdbcRead.GetInt(rs, 1);
                var adProcessId = JdbcRead.GetInt(rs, 2);
                var adTaskId = JdbcRead.GetInt(rs, 3);
                //
                if (adWindowId > 0)
                {
                    m_windows.Add(new WBWindow(TYPE_WINDOW, adWindowId));
                }
                else if (adFormId > 0)
                {
                    m_windows.Add(new WBWindow(TYPE_FORM, adFormId));
                }
                else if (adProcessId > 0)
                {
                    m_windows.Add(new WBWindow(TYPE_PROCESS, adProcessId));
                }
                else if (adTaskId > 0)
                {
                    m_windows.Add(new WBWindow(TYPE_TASK, adTaskId));
                }
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
            return false;
        }

        return true;
    } //  initWorkbenchWindows

    /// <summary>Get Window Count.</summary>
    /// <returns>Window count.</returns>
    public int GetWindowCount()
    {
        return m_windows.Count;
    } //  getWindowCount

    /// <summary>Get Window Type of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>-1 if not valid.</returns>
    public int GetWindowType(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            return -1;
        }

        var win = m_windows[index];
        return win.Type;
    } //  getWindowType

    /// <summary>Get ID for Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>-1 if not valid.</returns>
    public int GetWindowID(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            return -1;
        }

        var win = m_windows[index];
        return win.ID;
    } //  getWindowID

    /**************************************************************************
     *  Set Window Model of Window
     *  @param index index in workbench
     *  @param mw model window
     */

    /// <summary>Set Window Model of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <param name="mw">Model window.</param>
    public void SetMWindow(int index, GridWindow mw)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.Type != TYPE_WINDOW)
        {
            throw new ArgumentException("Not a MWindow: " + index);
        }

        win.mWindow = mw;
    } //  setMWindow

    /// <summary>Get Window Model of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Model window.</returns>
    public GridWindow? GetMWindow(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.Type != TYPE_WINDOW)
        {
            throw new ArgumentException("Not a MWindow: " + index);
        }

        return win.mWindow;
    } //  getMWindow

    /// <summary>Get Name of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Name or <see langword="null"/> if not set.</returns>
    public string? GetName(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.mWindow is not null && win.Type == TYPE_WINDOW)
        {
            return win.mWindow.GetName();
        }

        return null;
    } //  getName

    /// <summary>Get Description of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Description or <see langword="null"/> if not set.</returns>
    public string? GetDescription(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.mWindow is not null && win.Type == TYPE_WINDOW)
        {
            return win.mWindow.GetDescription();
        }

        return null;
    } //  getDescription

    /// <summary>Get Help of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Help or <see langword="null"/> if not set.</returns>
    public string? GetHelp(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.mWindow is not null && win.Type == TYPE_WINDOW)
        {
            return win.mWindow.GetHelp();
        }

        return null;
    } //  getHelp

    /// <summary>Get Icon of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Icon or <see langword="null"/> if not set.</returns>
    /// <remarks>GAP: Java returns <c>win.mWindow.getIcon()</c>; the ported <see cref="GridWindow"/> has no icon accessor
    /// and the port has no <c>javax.swing.Icon</c> (this is why the result type is <see cref="object"/>?). The Java index
    /// validation is kept.</remarks>
    public object? GetIcon(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        return null;
    } //  getIcon

    /// <summary>Get Image Icon of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Image or <see langword="null"/> if not set.</returns>
    /// <remarks>GAP: Java returns <c>win.mWindow.getImage()</c>; see <see cref="GetIcon"/> (no <c>java.awt.Image</c>).</remarks>
    public object? GetImage(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        return null;
    } //  getImage

    /// <summary>Get AD_Color_ID of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>Window Color or Workbench color if not set.</returns>
    public int GetAD_Color_ID(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        //	Java: WBWindow win = (WBWindow)m_windows.get(index); - the entry is only read by the commented-out block
        //	below (Java's local has no reader either), so it is not materialized here.
        var retValue = -1;
        //	if (win.mWindow != null && win.Type == TYPE_WINDOW)
        //		return win.mWindow.getAD_Color_ID();
        if (retValue == -1)
        {
            return GetAD_Color_ID();
        }

        return retValue;
    } //  getAD_Color_ID

    /// <summary>Set WindowNo of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <param name="windowNo">Window no.</param>
    public void SetWindowNo(int index, int windowNo)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        win.WindowNo = windowNo;
    } //  getWindowNo

    /// <summary>Get WindowNo of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    /// <returns>WindowNo of Window if previously set, otherwise -1.</returns>
    public int GetWindowNo(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        return win.WindowNo;
    } //  getWindowNo

    /// <summary>Dispose of Window.</summary>
    /// <param name="index">Index in workbench.</param>
    public void Dispose(int index)
    {
        if (index < 0 || index > m_windows.Count)
        {
            throw new ArgumentException("Index invalid: " + index);
        }

        var win = m_windows[index];
        if (win.mWindow is not null)
        {
            win.mWindow.Dispose();
        }

        win.mWindow = null;
    } //  dispose

    /// <summary>Get Window Size.</summary>
    /// <returns>Window size or <see langword="null"/> if not set.</returns>
    /// <remarks>The Java return type is <c>java.awt.Dimension</c>, which the port does not have; the body returns
    /// <see langword="null"/> in Java as well.</remarks>
    public object? GetWindowSize()
    {
        return null;
    } //	getWindowSize

    /**************************************************************************
     *  Window Type
     */
    private sealed class WBWindow
    {
        /// <summary>Creates a workbench window entry.</summary>
        /// <param name="type">Type.</param>
        /// <param name="id">Id.</param>
        public WBWindow(int type, int id)
        {
            Type = type;
            ID = id;
        }

        /// <summary>Type.</summary>
        public int Type;

        /// <summary>ID.</summary>
        public int ID;

        /// <summary>Window No.</summary>
        public int WindowNo = -1;

        /// <summary>Window Model.</summary>
        public GridWindow? mWindow;
        //	public MFrame   mFrame = null;
        //	public MProcess mProcess = null;
    } //  WBWindow
}
