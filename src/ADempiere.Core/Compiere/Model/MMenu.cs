using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Menu entry.
/// Port of <c>org.compiere.model.MMenu</c>.
/// </summary>
/// <remarks>
/// The action constants are declared here because the generator does not emit reference-list constants for
/// <c>AD_Menu.Action</c>; the values match Java's <c>X_AD_Menu</c>.
/// </remarks>
public class MMenu : X_AD_Menu
{
    /// <summary>Action: window.</summary>
    public const string ACTION_Window = "W";

    /// <summary>Action: form.</summary>
    public const string ACTION_Form = "X";

    /// <summary>Action: smart browse.</summary>
    public const string ACTION_SmartBrowse = "B";

    /// <summary>Action: workflow.</summary>
    public const string ACTION_WorkFlow = "F";

    /// <summary>Action: workbench.</summary>
    public const string ACTION_Workbench = "Y";

    /// <summary>Action: task.</summary>
    public const string ACTION_Task = "T";

    /// <summary>Action: process.</summary>
    public const string ACTION_Process = "P";

    /// <summary>Action: report.</summary>
    public const string ACTION_Report = "R";

    /// <summary>Entity type: user maintained.</summary>
    public const string ENTITYTYPE_UserMaintained = "U";

    private static readonly CCache<int, MMenu> cache = new(I_AD_Menu.Table_Name, 10);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MMenu));

    /// <summary>Returns the menus matching a where clause.</summary>
    public static MMenu[] Get(IDictionary<string, object?> ctx, string? whereClause)
        => Get(ctx, whereClause, null);

    /// <summary>Returns the menus matching a where clause.</summary>
    public static MMenu[] Get(IDictionary<string, object?> ctx, string? whereClause, string? trxName)
        => [.. new Query(ctx, I_AD_Menu.Table_Name, whereClause, trxName).List<MMenu>()];

    /// <summary>Loads a menu by ID.</summary>
    public MMenu(IDictionary<string, object?> ctx, int adMenuId, string? trxName = null)
        : base(ctx, adMenuId, trxName)
    {
        if (adMenuId == 0)
        {
            EntityType = ENTITYTYPE_UserMaintained; // U
            IsReadOnly = "N";
            IsSOTrx = "N";
            IsSummary = "N";
        }
    }

    /// <summary>Creates a menu from the current reader row.</summary>
    public MMenu(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Reset info.
        if (IsSummary == "Y")
        {
            if (Action is not null)
            {
                Set_ValueNoCheck("Action", null);
            }

            // For centrally maintained.
            IsCentrallyMaintained = "N";
        }

        var action = Action ?? "";

        // Clean up references.
        if (Get_ValueAsInt(GetColumnIndex("AD_Window_ID")) != 0 && action != ACTION_Window)
        {
            Set_ValueNoCheck("AD_Window_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Form_ID")) != 0 && action != ACTION_Form)
        {
            Set_ValueNoCheck("AD_Form_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Browse_ID")) != 0 && action != ACTION_SmartBrowse)
        {
            Set_ValueNoCheck("AD_Browse_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Workflow_ID")) != 0 && action != ACTION_WorkFlow)
        {
            Set_ValueNoCheck("AD_Workflow_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Workbench_ID")) != 0 && action != ACTION_Workbench)
        {
            Set_ValueNoCheck("AD_Workbench_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Task_ID")) != 0 && action != ACTION_Task)
        {
            Set_ValueNoCheck("AD_Task_ID", 0);
        }

        if (Get_ValueAsInt(GetColumnIndex("AD_Process_ID")) != 0
            && !(action == ACTION_Process || action == ACTION_Report))
        {
            Set_ValueNoCheck("AD_Process_ID", 0);
        }

        return true;
    }

    /// <summary>The menu id with the given name, or -1 on error.</summary>
    public static int GetMenu_ID(string? menuName)
    {
        const string Sql = "SELECT AD_Menu_ID FROM AD_Menu WHERE Name = ?";
        try
        {
            return DB.GetSQLValue(null, Sql, menuName);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, Sql, ex);
            return -1;
        }
    }

    /// <summary>Returns the cached menu by id, or <see langword="null"/>.</summary>
    public static MMenu? GetFromId(IDictionary<string, object?> ctx, int menuId)
    {
        var menuItem = cache.Get(menuId);
        if (menuItem is null)
        {
            menuItem = new Query(ctx, I_AD_Menu.Table_Name,
                    I_AD_Menu.COLUMNNAME_AD_Menu_ID + " = " + menuId, null)
                .First<MMenu>();

            // Validate.
            if (menuItem is null)
            {
                return null;
            }

            // Set on cache.
            cache.Put(menuId, menuItem);
        }

        return menuItem;
    }

    /// <summary>The referenced option id of the menu action, or 0.</summary>
    public int GetOptionId()
    {
        var action = Action;
        if (action is null)
        {
            return 0;
        }

        if (action == ACTION_Window)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Window_ID"));
        }

        if (action == ACTION_Process || action == ACTION_Report)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Process_ID"));
        }

        if (action == ACTION_Workbench)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Workbench_ID"));
        }

        if (action == ACTION_WorkFlow)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Workflow_ID"));
        }

        if (action == ACTION_Task)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Task_ID"));
        }

        if (action == ACTION_Form)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Form_ID"));
        }

        if (action == ACTION_SmartBrowse)
        {
            return Get_ValueAsInt(GetColumnIndex("AD_Browse_ID"));
        }

        return 0;
    }
}
