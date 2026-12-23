using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Window Model.
/// Port of <c>org.compiere.model.MWindow</c>.
/// </summary>
/// <remarks>
/// Substitutions for classes that are not ported yet:
/// <list type="bullet">
/// <item><c>MTab</c> is not ported; <see cref="GetTabs"/> and <see cref="GetASPTabs"/> read the <c>AD_Tab</c>
/// rows through <see cref="Query"/> and return the generated <see cref="X_AD_Tab"/> objects.</item>
/// <item><c>MWFNode</c> is not ported; <see cref="GetWFNodes"/> reads <c>AD_WF_Node</c> through <see cref="Query"/>
/// and returns the generated <see cref="X_AD_WF_Node"/> objects. <c>afterSave</c> writes the node columns through
/// those generated setters, which map to the same columns as Java's <c>MWFNode</c> setters.</item>
/// <item><c>MClient.isUseASP()</c> is not ported; the <c>AD_Client.IsUseASP</c> flag is read directly.</item>
/// <item>The generator does not emit reference-list constants for <c>AD_Window.WindowType</c>/<c>EntityType</c>;
/// <c>WINDOWTYPE_Maintain</c> and <c>ENTITYTYPE_UserMaintained</c> are declared here with the Java values.</item>
/// <item><c>java.awt.Dimension</c> is not ported, so <see cref="SetWindowSize"/> takes width and height.</item>
/// <item><c>MWindowAccess(MWindow, AD_Role_ID)</c> is not ported; the access record is created through the
/// <c>(ctx, id, trxName)</c> constructor and the key columns are written with <see cref="PO.Set_ValueOfColumn"/>,
/// which is the cross-instance equivalent of the Java constructor's setters.</item>
/// <item><c>clone()</c>/CloneNotSupportedException has no C# equivalent; <see cref="GetDuplicated"/> uses
/// <see cref="PO.ShallowClone"/> (the port's <c>clone()</c>).</item>
/// </list>
/// </remarks>
public class MWindow : X_AD_Window
{
    /// <summary>Window type: maintain.</summary>
    public const string WINDOWTYPE_Maintain = "M";

    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    /// <summary>Static logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MWindow));

    /// <summary>Cache for parameters.</summary>
    private static readonly CCache<string, List<X_AD_Tab>> CacheASPTabs = new(I_AD_Tab.Table_Name, 20);

    /// <summary>Cache.</summary>
    private static readonly CCache<int, MWindow> Cache = new(Table_Name, 20);

    /// <summary>Standard constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="adWindowId">AD_Window_ID</param>
    /// <param name="trxName">transaction</param>
    public MWindow(IDictionary<string, object?> ctx, int adWindowId, string? trxName = null)
        : base(ctx, adWindowId, trxName)
    {
        if (adWindowId == 0)
        {
            WindowType = WINDOWTYPE_Maintain; // M
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsBetaFunctionality = "N";
            IsDefault = "N";
            IsSOTrx = "Y"; // Y
        }
    }

    /// <summary>Load constructor.</summary>
    /// <param name="ctx">context</param>
    /// <param name="reader">result set</param>
    /// <param name="trxName">transaction</param>
    public MWindow(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the window size.</summary>
    /// <param name="width">window width</param>
    /// <param name="height">window height</param>
    /// <remarks>
    /// Java takes a <c>java.awt.Dimension</c>; AWT is not ported, so the port takes the two dimensions directly.
    /// </remarks>
    public void SetWindowSize(int width, int height)
    {
        WinWidth = width;
        WinHeight = height;
    }

    /// <summary>The tabs.</summary>
    private X_AD_Tab[]? m_tabs;

    /// <summary>Returns the tabs of this window.</summary>
    /// <param name="reload">reload data</param>
    /// <param name="trxName">transaction</param>
    /// <returns>array of tabs</returns>
    /// <remarks>Java returns <c>MTab[]</c>; <c>MTab</c> is not ported, so the generated <see cref="X_AD_Tab"/> is returned.</remarks>
    public X_AD_Tab[] GetTabs(bool reload, string? trxName)
    {
        if (m_tabs is not null && !reload)
        {
            return m_tabs;
        }

        var whereClause = I_AD_Tab.COLUMNNAME_AD_Window_ID + "=?";
        var list = new Query(GetCtx(), I_AD_Tab.Table_Name, whereClause, trxName)
            .SetParameters(AD_Window_ID)
            .SetOrderBy(I_AD_Tab.COLUMNNAME_SeqNo)
            .List<X_AD_Tab>();
        //
        m_tabs = [.. list];
        return m_tabs;
    }

    /// <summary>Returns the tabs of this window, filtered by ASP subscriptions.</summary>
    /// <returns>the visible tabs</returns>
    /// <remarks>Java returns <c>List&lt;MTab&gt;</c>; <c>MTab</c> is not ported, so generated <see cref="X_AD_Tab"/> objects are returned.</remarks>
    public List<X_AD_Tab> GetASPTabs()
    {
        var client = MClient.Get(GetCtx());
        var key = AD_Window_ID + "|" + client.AD_Client_ID + "|" + Env.GetAD_Language(GetCtx());
        var retValue = CacheASPTabs.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }

        var whereClause = new StringBuilder(COLUMNNAME_AD_Window_ID + " = ?");
        if (client.IsUseASP == "Y")
        {
            var aspFilter =
                " AND ((   AD_Tab_ID IN ( "
                // Just ASP subscribed tabs for client "
                + "              SELECT t.AD_Tab_ID "
                + "                FROM ASP_Tab t, ASP_Window w, ASP_Level l, ASP_ClientLevel cl "
                + "               WHERE w.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND cl.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND cl.ASP_Level_ID = l.ASP_Level_ID "
                + "                 AND t.ASP_Window_ID = w.ASP_Window_ID "
                + "                 AND t.IsActive = 'Y' "
                + "                 AND w.IsActive = 'Y' "
                + "                 AND l.IsActive = 'Y' "
                + "                 AND cl.IsActive = 'Y' "
                + "                 AND t.ASP_Status = 'S') " // Show
                + "        OR AD_Tab_ID IN ( "
                // + show ASP exceptions for client
                + "              SELECT AD_Tab_ID "
                + "                FROM ASP_ClientException ce "
                + "               WHERE ce.AD_Client_ID = " + client.AD_Client_ID
                + "                 AND ce.IsActive = 'Y' "
                + "                 AND ce.AD_Tab_ID IS NOT NULL "
                + "                 AND ce.AD_Field_ID IS NULL "
                + "                 AND ce.ASP_Status = 'S') " // Show
                + "       ) "
                + "   AND AD_Tab_ID NOT IN ( "
                // minus hide ASP exceptions for client
                + "          SELECT AD_Tab_ID "
                + "            FROM ASP_ClientException ce "
                + "           WHERE ce.AD_Client_ID = " + client.AD_Client_ID
                + "             AND ce.IsActive = 'Y' "
                + "             AND ce.AD_Tab_ID IS NOT NULL "
                + "             AND ce.AD_Field_ID IS NULL "
                + "             AND ce.ASP_Status = 'H')"
                //	Just Customization
                + " OR EXISTS(SELECT 1 FROM ASP_Level l "
                + "					INNER JOIN ASP_ClientLevel cl ON(cl.ASP_Level_ID = l.ASP_Level_ID) "
                + "				WHERE cl.AD_Client_ID = " + client.AD_Client_ID
                + "				AND l.IsActive = 'Y' "
                + "				AND cl.IsActive = 'Y' "
                + "				AND l.Type = 'C') " //	Show
                + ")"; // Hide
            whereClause.Append(aspFilter);
        }

        //	Get from query
        retValue = new Query(GetCtx(), I_AD_Tab.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetParameters(AD_Window_ID)
            .SetOrderBy(I_AD_Tab.COLUMNNAME_SeqNo)
            .List<X_AD_Tab>();
        if (retValue is not null
            && retValue.Count > 0)
        {
            CacheASPTabs.Put(key, retValue);
        }

        //	Default Return
        return retValue!;
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">new</param>
    /// <param name="success">success</param>
    /// <returns>success</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord) //	Add to all automatic roles
        {
            var roles = MRole.GetOf(GetCtx(), "IsManual='N'");
            foreach (var role in roles)
            {
                // Java: new MWindowAccess(this, role.getAD_Role_ID()) sets client/org, window and role.
                var wa = new MWindowAccess(GetCtx(), 0, Get_TrxName());
                wa.SetClientOrg(this);
                wa.Set_ValueOfColumn(X_AD_Window_Access.COLUMNNAME_AD_Window_ID, AD_Window_ID);
                wa.Set_ValueOfColumn(X_AD_Window_Access.COLUMNNAME_AD_Role_ID, role.AD_Role_ID);
                wa.SaveEx();
            }
        }
        //	Menu/Workflow
        else if (Is_ValueChanged(COLUMNNAME_IsActive) || Is_ValueChanged(COLUMNNAME_Name)
            || Is_ValueChanged(COLUMNNAME_Description) || Is_ValueChanged(COLUMNNAME_Help))
        {
            var isActive = Get_ValueAsBoolean(COLUMNNAME_IsActive);
            var menues = MMenu.Get(GetCtx(), "AD_Window_ID=" + AD_Window_ID, Get_TrxName());
            foreach (var menu in menues)
            {
                menu.Name = Name;
                menu.Description = Description;
                menu.SetIsActive(isActive);
                menu.SaveEx();
            }
            //
            var nodes = GetWFNodes(GetCtx(), "AD_Window_ID=" + AD_Window_ID, Get_TrxName());
            foreach (var node in nodes)
            {
                var changed = false;
                if (node.Get_ValueAsBoolean(X_AD_WF_Node.COLUMNNAME_IsActive) != isActive)
                {
                    node.SetIsActive(isActive);
                    changed = true;
                }

                if (node.IsCentrallyMaintained == "Y")
                {
                    node.Name = Name;
                    node.Description = Description;
                    node.Help = Help;
                    changed = true;
                }

                if (changed)
                {
                    node.SaveEx();
                }
            }
        }

        return success;
    }

    /// <summary>Returns the window from the cache.</summary>
    /// <param name="ctx">context</param>
    /// <param name="windowId">id</param>
    /// <returns>the window</returns>
    public static MWindow Get(IDictionary<string, object?> ctx, int windowId)
    {
        var retValue = Cache.Get(windowId);
        if (retValue is not null)
        {
            return retValue;
        }

        retValue = new MWindow(ctx, windowId, null);
        if (retValue.GetID() != 0)
        {
            Cache.Put(windowId, retValue);
        }

        return retValue;
    }

    /// <summary>Returns the workflow nodes matching a where clause.</summary>
    /// <param name="ctx">context</param>
    /// <param name="whereClause">where clause w/o the actual WHERE</param>
    /// <param name="trxName">transaction</param>
    /// <returns>nodes</returns>
    /// <remarks>
    /// Java returns <c>MWFNode[]</c>. <c>MWFNode</c> is not ported, so the generic read returns the generated
    /// <see cref="X_AD_WF_Node"/> objects for the same table; the columns used by <c>afterSave</c> are identical.
    /// </remarks>
    public static X_AD_WF_Node[] GetWFNodes(IDictionary<string, object?> ctx, string? whereClause, string? trxName)
        => [.. new Query(ctx, I_AD_WF_Node.Table_Name, whereClause, trxName).List<X_AD_WF_Node>()];

    //vpj-cd begin e-evolution
    /// <summary>Returns the window id with the given name, or -1 on error.</summary>
    /// <param name="windowName">window name</param>
    /// <returns>window id</returns>
    public static int GetWindow_ID(string? windowName)
    {
        var retValue = 0;
        const string Sql = "SELECT AD_Window_ID FROM AD_Window WHERE Name = ?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { windowName }, null);
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                retValue = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
            retValue = -1;
        }

        return retValue;
    }
    //end vpj-cd e-evolution

    /// <summary>Duplicate Process.</summary>
    /// <returns>the duplicate, or <see langword="null"/>.</returns>
    public MWindow? GetDuplicated()
    {
        try
        {
            return (MWindow)ShallowClone();
        }
        catch (Exception e)
        {
            Log.Warning("Error " + e.Message);
        }

        //	Default
        return null;
    }
}
