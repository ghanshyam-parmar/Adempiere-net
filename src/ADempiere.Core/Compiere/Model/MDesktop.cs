using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Desktop Model.
/// Line-for-line port of <c>org.compiere.model.MDesktop</c> (252 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item><description><b>Context</b>: <c>java.util.Properties</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Env.isBaseLanguage(ctx, "AD_Desktop")</c> and
/// <c>Env.getAD_Language(ctx)</c> are the ported <see cref="Env.IsBaseLanguage(IDictionary{string, object?}?, string?)"/>
/// and <see cref="Env.GetAD_Language(IDictionary{string, object?}?)"/>.</description></item>
/// <item><description><b>SQL</b>: <c>DB.prepareStatement(sql, null)</c> plus <c>setInt(1, ...)</c> and
/// <c>executeQuery</c> is the ported <see cref="DB.PrepareStatement(string, string?)"/> overload with a positional
/// parameter list and <see cref="SqlStatement.ExecuteReader"/>; Java's 1-based <c>ResultSet</c> indexes become the
/// 0-based <see cref="DbDataReader"/> indexes and <c>getString</c> accesses are guarded by
/// <see cref="DbDataReader.IsDBNull(int)"/> so a SQL NULL stays <see langword="null"/> exactly like Java (the
/// description/help null-fallbacks are kept). The Java <c>SQLException</c> catch is the CLR
/// <see cref="Exception"/> catch used by the other ports.</description></item>
/// <item><description><b>Collections</b>: <c>ArrayList&lt;Integer&gt;</c> -&gt; <see cref="List{T}"/> of
/// <see cref="int"/>; <c>StringBuffer</c> is not used by this class.</description></item>
/// <item><description><b>Logger</b>: Java initializes the instance <c>log</c> with
/// <c>CLogger.getCLogger(getClass())</c>; the port uses the same per-type static <see cref="CLogger"/> (no instance
/// logger exists in the ported base types) - only the <see cref="LogLevel.Severe"/> records are emitted, exactly as in
/// Java.</description></item>
/// </list>
/// <para>No Java member was omitted (the constructor, <c>initDesktop</c>, <c>toString</c>, all seven accessors,
/// <c>initDesktopWorkbenches</c>, <c>getWindowCount</c> and <c>getAD_Workbench_ID</c> are ported);
/// <c>serialVersionUID</c> does not exist in C#.</para>
/// </remarks>
public class MDesktop
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDesktop));

    /// <summary>Properties.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>List of workbenches.</summary>
    private readonly List<int> m_workbenches = [];

    /// <summary>Desktop id.</summary>
    private int AD_Desktop_ID;

    /// <summary>Name.</summary>
    private string? Name;

    /// <summary>Description.</summary>
    private string? Description;

    /// <summary>Help.</summary>
    private string? Help;

    /// <summary>Column id.</summary>
    private int AD_Column_ID;

    /// <summary>Image id.</summary>
    private int AD_Image_ID;

    /// <summary>Color id.</summary>
    private int AD_Color_ID;

    /// <summary>Goal id.</summary>
    private int PA_Goal_ID;

    /// <summary>
    /// Desktop Model.
    /// </summary>
    /// <param name="ctx">context.</param>
    public MDesktop(IDictionary<string, object?> ctx)
    {
        m_ctx = ctx;
    }

    /// <summary>
    /// Init Desktop.
    /// </summary>
    /// <param name="ad_Desktop_ID">desktop.</param>
    /// <returns>true if initialized.</returns>
    public bool InitDesktop(int ad_Desktop_ID)
    {
        AD_Desktop_ID = ad_Desktop_ID;
        //	Get WB info
        string sql;
        if (Env.IsBaseLanguage(m_ctx, "AD_Desktop"))
        {
            sql = "SELECT Name,Description,Help,"                       //	1..3
                + " AD_Column_ID,AD_Image_ID,AD_Color_ID,PA_Goal_ID "    //	4..7
                + "FROM AD_Desktop "
                + "WHERE AD_Desktop_ID=? AND IsActive='Y'";
        }
        else
        {
            sql = "SELECT t.Name,t.Description,t.Help,"
                + " w.AD_Column_ID,w.AD_Image_ID,w.AD_Color_ID,w.PA_Goal_ID "
                + "FROM AD_Desktop w, AD_Desktop_Trl t "
                + "WHERE w.AD_Desktop_ID=? AND w.IsActive='Y'"
                + " AND w.AD_Desktop_ID=t.AD_Desktop_ID"
                + " AND t.AD_Language='" + Env.GetAD_Language(m_ctx) + "'";
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql, [AD_Desktop_ID], null);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                Name = rs.IsDBNull(0) ? null : rs.GetString(0);
                Description = rs.IsDBNull(1) ? null : rs.GetString(1);
                if (Description == null)
                {
                    Description = "";
                }

                Help = rs.IsDBNull(2) ? null : rs.GetString(2);
                if (Help == null)
                {
                    Help = "";
                }

                //
                AD_Column_ID = rs.GetInt32(3);
                AD_Image_ID = rs.GetInt32(4);
                AD_Color_ID = rs.GetInt32(5);
                PA_Goal_ID = rs.GetInt32(6);
            }
            else
            {
                AD_Desktop_ID = 0;
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }

        if (AD_Desktop_ID == 0)
        {
            return false;
        }

        return InitDesktopWorkbenches();
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "MDesktop ID=" + AD_Desktop_ID + " " + Name;
    }

    /// <summary>
    /// Get AD_Desktop_ID.
    /// </summary>
    /// <returns>desktop.</returns>
    public int GetAD_Desktop_ID()
    {
        return AD_Desktop_ID;
    }

    /// <summary>
    /// Get Name.
    /// </summary>
    /// <returns>name.</returns>
    public string? GetName()
    {
        return Name;
    }

    /// <summary>
    /// Get Description.
    /// </summary>
    /// <returns>description.</returns>
    public string? GetDescription()
    {
        return Description;
    }

    /// <summary>
    /// Get Help.
    /// </summary>
    /// <returns>help.</returns>
    public string? GetHelp()
    {
        return Help;
    }

    /// <summary>
    /// Get AD_Column_ID.
    /// </summary>
    /// <returns>column.</returns>
    public int GetAD_Column_ID()
    {
        return AD_Column_ID;
    }

    /// <summary>
    /// Get AD_Image_ID.
    /// </summary>
    /// <returns>image.</returns>
    public int GetAD_Image_ID()
    {
        return AD_Image_ID;
    }

    /// <summary>
    /// Get AD_Color_ID.
    /// </summary>
    /// <returns>color.</returns>
    public int GetAD_Color_ID()
    {
        return AD_Color_ID;
    }

    /// <summary>
    /// Get PA_Goal_ID.
    /// </summary>
    /// <returns>goal.</returns>
    public int GetPA_Goal_ID()
    {
        return PA_Goal_ID;
    }

    /// <summary>
    /// Init Workbench Windows.
    /// </summary>
    /// <returns>true if initialized.</returns>
    private bool InitDesktopWorkbenches()
    {
        var sql = "SELECT AD_Workbench_ID "
            + "FROM AD_DesktopWorkbench "
            + "WHERE AD_Desktop_ID=? AND IsActive='Y' "
            + "ORDER BY SeqNo";
        try
        {
            using var pstmt = DB.PrepareStatement(sql, [AD_Desktop_ID], null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var AD_Workbench_ID = rs.GetInt32(0);
                m_workbenches.Add(AD_Workbench_ID);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "MWorkbench.initDesktopWorkbenches", e);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Get Window Count.
    /// </summary>
    /// <returns>no of windows.</returns>
    public int GetWindowCount()
    {
        return m_workbenches.Count;
    }

    /// <summary>
    /// Get AD_Workbench_ID of index.
    /// </summary>
    /// <param name="index">index.</param>
    /// <returns>-1 if not valid.</returns>
    public int GetAD_Workbench_ID(int index)
    {
        if (index < 0 || index > m_workbenches.Count)
        {
            return -1;
        }

        return m_workbenches[index];
    }
}
