using System.Data.Common;
using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Recent Item model.
/// Port of <c>org.compiere.model.MRecentItem</c> (484 lines), Java package <c>org.compiere.model</c>
/// â†’ C# namespace <see cref="Compiere.Model"/>. Extends the generated <see cref="X_AD_RecentItem"/> row.
/// </summary>
/// <remarks>
/// <para><b>Covered Java members</b>: the two constructors (56-74), <c>get</c> (76-95),
/// <c>getFromMenuOption</c> (97-125), <c>getFromWindowChange</c> (127-157), <c>getMaxRecentItemsToSave</c>
/// (159-178), <c>getMaxRecentItemsToShown</c> (180-199), <c>addChange</c> (201-253), the two <c>addWindowChange</c>
/// helpers (255-283), the two <c>addMenuOption</c> helpers (285-314), <c>touchUpdatedRecord</c> (316-328),
/// <c>delete(boolean)</c> (330-335), the two <c>getFromUserAndRole</c> overloads (337-378), <c>isOptionMenu</c>
/// (380-387), <c>getLabel</c> (389-436) and the two <c>deleteExtraItems</c> overloads (438-482).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Properties â†’ <see cref="IDictionary{TKey,TValue}"/></b>: <c>java.util.Properties ctx</c> â†’
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> â†’ <see cref="DbDataReader"/> (the generated ctor takes the reader).</description></item>
/// <item><description><b>Caches</b>: <see cref="CCache{K,V}"/> is the ported cache. Java declares
/// <c>CCache&lt;String, MRecentItem&gt;</c> and keys it with an <c>Integer</c> as well as with its
/// <c>"OptionMenu|â€¦"</c>/<c>"WindowChange|â€¦"</c> strings (Java's <c>CCache.get(Object)</c> is not typed); the port
/// keys the id as invariant text, so one <c>string</c>-keyed cache holds both. The window cache is
/// <c>CCache&lt;int,int&gt;</c>; Java's <c>windowcache.get(windowId)</c> unboxes an <c>Integer</c> and NPEs when the
/// window was never cached â€” the ported <c>CCache.Get</c> returns <c>0</c> for a value type instead.</description></item>
/// <item><description><b>Query</b>: <c>setClient_ID</c>/<c>setOnlyActiveRecords</c>/<c>setParameters</c>/
/// <c>setOrderBy</c>/<c>first</c>/<c>list</c> â†’ the same ported <see cref="Query"/> methods and
/// <see cref="Query.First{T}"/>/<see cref="Query.List{T}"/>; <c>Table_Name</c> is the inherited generated constant
/// (Java also uses <c>I_AD_RecentItem.Table_Name</c> in one method â€” same value).
/// <c>Collectors.toList()</c> on a limited stream â†’ <see cref="Enumerable.ToList{T}"/> over
/// <see cref="Enumerable.Take{T}"/>.</description></item>
/// <item><description><b>Record_ID</b>: the C# generator emits the <c>AD_RecentItem.Record_ID</c> column as
/// <see cref="string"/> (Java: <c>int</c>), so reads go through <see cref="GetRecordID"/> and the write through the
/// property with an invariant-text value (the same bridge <c>MMigrationStep</c> uses).</description></item>
/// <item><description><b>MTable/MColumn accessors</b>: <c>MColumn.getSeqNo()</c>/<c>isIdentifier()</c> are not methods
/// of the ported <see cref="MColumn"/>, so the generated <c>SeqNo</c>/<c>IsIdentifier</c> columns are read directly.
/// <c>PO.get_DisplayValue(column, true)</c> is not part of the ported <see cref="PO"/> slice (documented gap, see
/// <c>MRequestAction</c>), so <see cref="GetDisplayValue"/> renders the raw column value; the ordering/filtering and
/// the identifier assembly are line for line.</description></item>
/// <item><description><b>Strings</b>: <c>StringBuffer</c> â†’ <see cref="StringBuilder"/>. Java's
/// <c>List.toString()</c> in <see cref="DeleteExtraItems(IDictionary{string,object?},int,int)"/> is reproduced with
/// <c>string.Join</c> so the <c>[</c>/<c>]</c> replacement produces the same <c>(â€¦)</c> list.</description></item>
/// <item><description><b>delete(boolean)</b>: <see cref="PO.Delete(bool)"/> is not virtual in the port, so the Java
/// override is a <c>new</c> member that clears the cache entry and then calls the base delete; it applies to calls
/// made through a <see cref="MRecentItem"/> reference (the Java polymorphic dispatch cannot be reproduced without
/// changing the base class).</description></item>
/// <item><description><b>DB helpers</b>: <c>DB.executeUpdate(sql, param, trxName)</c> â†’
/// <c>DB.ExecuteUpdate(sql, [param], trxName)</c>; <c>DB.executeUpdate(sql, null)</c> â†’
/// <c>DB.ExecuteUpdate(sql, null, null)</c> (the ported overload takes the parameter list second).
/// <c>e.getLocalizedMessage()</c> â†’ <see cref="Exception.Message"/> (Java's default).</description></item>
/// <item><description><b>Translations</b>: Java's <c>PO.get_Translation(String)</c> is
/// <c>get_Translation(columnName, Env.getAD_Language(getCtx()))</c>; the ported <see cref="PO"/> exposes only the
/// two-argument form, so the language is read explicitly. Java's string concatenation renders a null
/// <c>optionName</c> as <c>"null"</c> where C# renders it as <c>""</c> (only reachable for a null translation).</description></item>
/// <item><description><b>serialVersionUID</b> has no .NET counterpart and is omitted.</description></item>
/// </list>
/// </remarks>
public class MRecentItem : X_AD_RecentItem
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRecentItem));

    /// <summary>Recent Item Cache (Java <c>cache</c>).</summary>
    private static readonly CCache<string, MRecentItem> cache = new("AD_RecentItem", 10);

    /// <summary>Window Cache (Java <c>windowcache</c>).</summary>
    private static readonly CCache<int, int> windowcache = new("AD_Window", 10);

    /**************************************************************************
     * 	Standard Constructor
     *	@param ctx context
     *	@param adRecentItemId id
     *	@param trxName transaction
     *************************************************************************/

    /// <summary>
    /// Standard Constructor (Java <c>MRecentItem(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adRecentItemId">AD_RecentItem id.</param>
    /// <param name="trxName">Transaction.</param>
    public MRecentItem(IDictionary<string, object?> ctx, int adRecentItemId, string? trxName)
        : base(ctx, adRecentItemId, trxName)
    {
    }	//	MRecentItem

    /**************************************************************************
     * 	Standard Constructor
     *	@param ctx context
     *	@param rs result set
     *	@param trxName transaction
     *************************************************************************/

    /// <summary>
    /// Standard Constructor (Java <c>MRecentItem(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MRecentItem(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Get from Cache using ID (Java <c>get</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adRecentItemId">AD_RecentItem id.</param>
    /// <returns>Recent item.</returns>
    public static MRecentItem Get(IDictionary<string, object?> ctx, int adRecentItemId)
    {
        var ii = adRecentItemId.ToString(CultureInfo.InvariantCulture);
        var recentItem = cache.Get(ii);
        if (recentItem is null)
        {
            recentItem = new MRecentItem(ctx, adRecentItemId, null);
        }

        //	Add it to window cache
        if (recentItem.AD_RecentItem_ID > 0
            && recentItem.AD_Window_ID != 0
            && recentItem.AD_Menu_ID != 0)
        {
            windowcache.Put(recentItem.AD_Window_ID, recentItem.AD_Menu_ID);
        }

        return recentItem;
    }	//	get

    /// <summary>
    /// Get From Recent Item from menu option (It instances a new record it it not exist) (Java
    /// <c>getFromMenuOption</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="menuId">Menu.</param>
    /// <returns>Recent item.</returns>
    public static MRecentItem GetFromMenuOption(IDictionary<string, object?> ctx, int userId, int roleId, int menuId)
    {
        var key = "OptionMenu|" + userId + "|" + roleId + "|" + menuId;
        var item = cache.Get(key);
        if (item is null)
        {
            item = new Query(ctx, Table_Name,
                    "AD_User_ID = " + userId
                    + " AND AD_Role_ID = " + roleId
                    + " AND AD_Menu_ID = " + menuId, null)
                .SetClient_ID()
                .SetOrderBy(COLUMNNAME_Updated + " DESC")
                .First<MRecentItem>();
            //	Validate
            if (item is null)
            {
                return new MRecentItem(ctx, 0, null);
            }

            //	set on cache
            cache.Put(key, item);
        }

        //
        return item;
    }

    /// <summary>
    /// Get Recent Item from Window Change (It instances a new record it it not exist) (Java
    /// <c>getFromWindowChange</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="tableId">Table.</param>
    /// <param name="recordId">Record.</param>
    /// <param name="windowId">Window.</param>
    /// <returns>Recent item.</returns>
    public static MRecentItem GetFromWindowChange(IDictionary<string, object?> ctx, int userId, int roleId,
        int tableId, int recordId, int windowId)
    {
        var key = "WindowChange|" + userId + "|" + roleId + "|" + tableId + "|" + recordId + "|" + windowId;
        var item = cache.Get(key);
        if (item is null)
        {
            item = new Query(ctx, Table_Name,
                    "AD_User_ID = " + userId
                    + " AND AD_Role_ID = " + roleId
                    + " AND AD_Window_ID = " + windowId
                    + " AND (AD_Table_ID = " + tableId + " OR AD_Table_ID IS NULL)"
                    + " AND (Record_ID = " + recordId + " OR Record_ID IS NULL)", null)
                .First<MRecentItem>();
            //	Validate
            if (item is null)
            {
                return new MRecentItem(ctx, 0, null);
            }

            //	set on cache
            cache.Put(key, item);
        }

        //
        return item;
    }

    /// <summary>
    /// Get Max Recent Items by User to save (Java <c>getMaxRecentItemsToSave</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <returns>Maximum number to save.</returns>
    public static int GetMaxRecentItemsToSave(IDictionary<string, object?> ctx, int userId)
    {
        var user = MUser.Get(ctx, userId);
        //	For null value it is not valid
        var maxRecentItems = 0;
        if (user is not null)
        {
            maxRecentItems = user.RecentItemsMaxSaved;
        }

        //	Get from system
        if (maxRecentItems <= 0)
        {
            maxRecentItems = MSysConfig.GetIntValue("RecentItems_MaxSaved", 50, Env.GetAD_Client_ID(ctx));
        }

        //	Default Return
        return maxRecentItems;
    }

    /// <summary>
    /// Get Max Recent Items by User to shown (Java <c>getMaxRecentItemsToShown</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <returns>Maximum number to show.</returns>
    public static int GetMaxRecentItemsToShown(IDictionary<string, object?> ctx, int userId)
    {
        var user = MUser.Get(ctx, userId);
        //	For null value it is not valid
        var maxRecentItems = 0;
        if (user is not null)
        {
            maxRecentItems = user.RecentItemsMaxShown;
        }

        //	Get from system
        if (maxRecentItems <= 0)
        {
            maxRecentItems = MSysConfig.GetIntValue("RecentItems_MaxShown", 50, Env.GetAD_Client_ID(ctx));
        }

        //	Default Return
        return maxRecentItems;
    }

    /// <summary>
    /// addModifiedField / method to be called when first field is modified on a window; it adds a record in recent
    /// item, or touches the record if it was added before (Java <c>addChange</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="tableId">Table.</param>
    /// <param name="recordId">Record.</param>
    /// <param name="windowId">Window.</param>
    /// <param name="tabId">Tab.</param>
    /// <param name="menuId">Menu.</param>
    public static void AddChange(IDictionary<string, object?> ctx, int userId,
        int roleId, int tableId, int recordId, int windowId, int tabId, int menuId)
    {
        //	Validate user (Mandatory)
        if (userId < 0)
        {
            return;
        }

        MRecentItem recentItem;
        string key;
        //	For menu
        if (menuId != 0)
        {
            recentItem = GetFromMenuOption(ctx, userId, roleId, menuId);
            key = "OptionMenu|" + userId + "|" + roleId + "|" + menuId;
        }
        else
        {
            recentItem = GetFromWindowChange(ctx, userId, roleId, tableId, recordId, windowId);
            key = "WindowChange|" + userId + "|" + roleId + "|" + tableId + "|" + recordId + "|" + windowId;
        }

        //	Set Values
        recentItem.AD_User_ID = userId;
        recentItem.AD_Role_ID = roleId;
        if (menuId != 0)
        {
            recentItem.AD_Menu_ID = menuId;
            recentItem.AD_Window_ID = windowId;
            windowcache.Put(windowId, menuId);
        }
        else
        {
            //	Get Last menu for it window
            if (menuId == 0)
            {
                menuId = windowcache.Get(windowId);
            }

            recentItem.AD_Table_ID = tableId;
            //	Java setRecord_ID(int); the port's generated Record_ID column is text (display type 28).
        //	Java setRecord_ID(int) — the generated column is an int as in Java (the database column is numeric).
        recentItem.Record_ID = recordId;
            recentItem.AD_Tab_ID = tabId;
            //	PostgreSQL enforces the admenu_adrecentitem foreign key, so a "no menu" entry must be NULL, not 0 (Java's Oracle schema
            //	tolerated the 0 that MRecentItem's window-change branch wrote when the window had no cached menu).
            recentItem.Set_ValueNoCheck("AD_Menu_ID", menuId == 0 ? null : menuId);
        }

        //	Only update
        if (!recentItem.IsNewRecord()
            && !recentItem.Is_Changed())
        {
            TouchUpdatedRecord(recentItem.AD_RecentItem_ID);
        }
        else if (recentItem.Save())
        {
            cache.Put(key, recentItem);
        }
    }

    /// <summary>
    /// Helper method for add a record to items when a field has been changed (Java <c>addWindowChange</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="tableId">Table.</param>
    /// <param name="recordId">Record.</param>
    /// <param name="windowId">Window.</param>
    /// <param name="tabId">Tab.</param>
    public static void AddWindowChange(IDictionary<string, object?> ctx, int userId, int roleId, int tableId,
        int recordId, int windowId, int tabId)
    {
        AddChange(ctx, userId, roleId, tableId, recordId, windowId, tabId, 0);
    }

    /// <summary>
    /// Helper method for add window change (Java <c>addWindowChange(Properties, int, int, int, int)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableId">Table.</param>
    /// <param name="recordId">Record.</param>
    /// <param name="windowId">Window.</param>
    /// <param name="tabId">Tab.</param>
    public static void AddWindowChange(IDictionary<string, object?> ctx, int tableId, int recordId, int windowId,
        int tabId)
    {
        try
        {
            AddWindowChange(ctx, Env.GetAD_User_ID(ctx), Env.GetAD_Role_ID(ctx), tableId, recordId, windowId, tabId);
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
        }
    }

    /// <summary>
    /// Helper method for add an option opened for user on a menu (Java <c>addMenuOption</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="menuId">Menu.</param>
    /// <param name="windowId">Window.</param>
    public static void AddMenuOption(IDictionary<string, object?> ctx, int userId, int roleId, int menuId,
        int windowId)
    {
        try
        {
            AddChange(ctx, userId, roleId, 0, 0, windowId, 0, menuId);
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
        }
    }

    /// <summary>
    /// Helper method for add menu option choice (Java <c>addMenuOption(Properties, int, int)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="menuId">Menu.</param>
    /// <param name="windowId">Window.</param>
    public static void AddMenuOption(IDictionary<string, object?> ctx, int menuId, int windowId)
    {
        //	AD_RecentItem.AD_Window_ID has a foreign key to AD_Window, so a menu entry that does not open a window (process, form,
        //	report, summary node) cannot be recorded: Java only ever records window menu entries, and inserting 0 fails with
        //	23503 (adwindow_adrecentitem) â€” the error was filling the client log.
        if (windowId <= 0)
        {
            return;
        }

        try
        {
            AddMenuOption(ctx, Env.GetAD_User_ID(ctx), Env.GetAD_Role_ID(ctx), menuId, windowId);
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
        }
    }

    /// <summary>
    /// touchUpdatedRecord / method to be called when a record is saved or updated in database; it touches the record
    /// added before (Java <c>touchUpdatedRecord</c>).
    /// </summary>
    /// <param name="recentItemId">AD_RecentItem id.</param>
    public static void TouchUpdatedRecord(int recentItemId)
    {
        if (recentItemId != 0)
        {
            DB.ExecuteUpdate("UPDATE AD_RecentItem "
                             + "SET Updated=SYSDATE "
                             + "WHERE AD_RecentItem_ID=?", [recentItemId], null);
        }
    }

    /// <summary>
    /// Delete the record and its cache entry (Java <c>delete(boolean)</c>).
    /// </summary>
    /// <param name="force">Force.</param>
    /// <returns><see langword="true"/> when deleted.</returns>
    public new bool Delete(bool force)
    {
        var ii = GetID().ToString(CultureInfo.InvariantCulture);
        cache.Remove(ii);
        return base.Delete(force);
    }

    /// <summary>
    /// Get Recent Item for user (Java <c>getFromUserAndRole(Properties, int, int, boolean)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <param name="isForShow">Whether the list is limited to the number of items to show.</param>
    /// <returns>Recent items.</returns>
    public static List<MRecentItem> GetFromUserAndRole(IDictionary<string, object?> ctx, int userId, int roleId,
        bool isForShow)
    {
        var recentItems = new Query(ctx, Table_Name, "AD_User_ID = ? AND AD_Role_ID = ?", null)
            .SetOnlyActiveRecords(true)
            .SetClient_ID()
            .SetParameters(userId, roleId)
            .SetOrderBy(COLUMNNAME_Updated + " DESC")
            .List<MRecentItem>();
        //	Is for show?
        if (isForShow)
        {
            var limit = GetMaxRecentItemsToShown(ctx, userId);
            if (limit > 0)
            {
                return recentItems
                    .Take(limit)
                    .ToList();
            }
        }

        //	Recent Items
        return recentItems;
    }

    /// <summary>
    /// Get Recent Items for User And Role from the context (Java <c>getFromUserAndRole(Properties)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Recent items, or <see langword="null"/> when the user/role could not be read.</returns>
    public static List<MRecentItem>? GetFromUserAndRole(IDictionary<string, object?> ctx)
    {
        try
        {
            return GetFromUserAndRole(ctx, Env.GetAD_User_ID(ctx), Env.GetAD_Role_ID(ctx), true);
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
        }

        //	Default return
        return null;
    }

    /// <summary>
    /// Verify if is a option menu (Java <c>isOptionMenu</c>).
    /// </summary>
    /// <returns><see langword="true"/> for a menu option.</returns>
    public bool IsOptionMenu()
        => AD_Menu_ID != 0
           && GetRecordID() == 0;

    /// <summary>
    /// Get Label for record (Java <c>getLabel</c>).
    /// </summary>
    /// <returns>The label, or <see langword="null"/> when the record is not found.</returns>
    public string? GetLabel()
    {
        //	Option Name
        string? optionName;
        //	Use for record changed
        var identifier = new StringBuilder();
        if (IsOptionMenu())
        {
            var menu = MMenu.GetFromId(GetCtx(), AD_Menu_ID);
            optionName = menu!.Get_Translation("Name", Env.GetAD_Language(GetCtx()));
        }
        else
        {
            //	View Window
            var win = new MWindow(GetCtx(), AD_Window_ID, null);
            optionName = win.Get_Translation("Name", Env.GetAD_Language(GetCtx()));
            //	Get info from PO
            var table = MTable.Get(GetCtx(), AD_Table_ID)!;
            var po = table.GetPO(GetRecordID(), null);
            //	Validate PO
            if (po is null)
            {
                return null;
            }

            identifier.Append(": ");
            //	Java: getColumnsAsList().stream().sorted(comparing(MColumn::getSeqNo)).filter(â€¦).forEach(â€¦)
            var columns = table.GetColumnsAsList()
                .OrderBy(entry => entry.Get_ValueAsInt(entry.GetColumnIndex(X_AD_Column.COLUMNNAME_SeqNo)));
            foreach (var column in columns)
            {
                //	Filter: an identifier column with a value and a display value
                if (column.Get_ValueAsString(X_AD_Column.COLUMNNAME_IsIdentifier) != "Y"
                    || po.Get_Value(column.GetColumnName()) is null
                    || global::Compiere.Util.Util.IsEmpty(GetDisplayValue(po, column.GetColumnName())))
                {
                    continue;
                }

                //	Validate value
                var displayColumn = GetDisplayValue(po, column.GetColumnName());
                //	Add separator
                if (identifier.Length > 0)
                {
                    identifier.Append('_');
                }

                //	Add Value
                identifier.Append(displayColumn);
            }

            //	Add default
            if (identifier.Length == 0)
            {
                identifier.Append('<').Append(po.GetID()).Append('>');
            }
        }

        //	Return Identifier
        return optionName + identifier;
    }

    /// <summary>
    /// Delete Extra Items (Java <c>deleteExtraItems(Properties, int, int)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="userId">User.</param>
    /// <param name="roleId">Role.</param>
    /// <returns>Number of deleted items.</returns>
    public static int DeleteExtraItems(IDictionary<string, object?> ctx, int userId, int roleId)
    {
        //	Recent Items
        var recentItemId = new List<int>();
        var maxRecentItems = GetMaxRecentItemsToSave(ctx, userId);
        if (maxRecentItems <= 0)
        {
            return 0;
        }

        //
        var items = GetFromUserAndRole(ctx, userId, roleId, false);
        if (items is not null
            && items.Count > maxRecentItems)
            //	Delete Extra
        {
            for (var i = maxRecentItems - 1; i < items.Count; i++)
            {
                recentItemId.Add(items[i].AD_RecentItem_ID);
            }
        }

        //
        if (recentItemId.Count == 0)
        {
            return 0;
        }

        //
        //	Java renders List.toString() as "[a, b, c]" and then replaces the brackets with parentheses.
        var ids = "[" + string.Join(", ", recentItemId) + "]";
        var deleted = DB.ExecuteUpdate("DELETE FROM "
                                       + "AD_RecentItem "
                                       + "WHERE AD_RecentItem_ID IN"
                                       + ids.Replace('[', '(').Replace(']', ')'), null, null);
        return deleted;
    }

    /// <summary>
    /// Delete Extra Item from context (Java <c>deleteExtraItems(Properties)</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <returns>Number of deleted items.</returns>
    public static int DeleteExtraItems(IDictionary<string, object?> ctx)
    {
        try
        {
            return DeleteExtraItems(ctx, Env.GetAD_User_ID(ctx), Env.GetAD_Role_ID(ctx));
        }
        catch (Exception e)
        {
            Log.Warning(e.Message);
        }

        //	Default return
        return 0;
    }

    /**************************************************************************
     *  Helpers
     *************************************************************************/

    /// <summary>Java <c>getRecord_ID()</c> — the generated column is an int as in Java.</summary>
    /// <returns>The record id, or 0 when unset.</returns>
    private int GetRecordID() => Record_ID;

    /// <summary>
    /// Java <c>PO.get_DisplayValue(columnName, true)</c>, which is not part of the ported <see cref="PO"/> slice
    /// (documented gap, as in <c>MRequestAction</c>): the raw column value is rendered instead.
    /// </summary>
    /// <param name="po">Record.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The value as text.</returns>
    private static string? GetDisplayValue(PO po, string? columnName)
        => po.Get_ValueAsString(columnName);
}
