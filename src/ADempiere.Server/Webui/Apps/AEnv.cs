using Component = org.adempiere.webui.component;
using Compiere.Util;
using org.adempiere.webui.session;

namespace org.adempiere.webui.apps;

    /// <summary>Port of <c>org.adempiere.webui.apps.AEnv</c> (793 J, partial): the static window/show/zoom/exit helpers.</summary>
    public static class AEnv
    {
        /// <summary>#Locale.</summary>
        public const string LOCALE = "#Locale";

        /// <summary>Java <c>showCenterScreen(Window)</c>.</summary>
        public static void showCenterScreen(object? window)
        {
        }

        /// <summary>Java <c>positionCenterScreen(Window)</c>.</summary>
        public static void positionCenterScreen(object? window)
        {
        }

        /// <summary>Java <c>showScreen(Window, String)</c>.</summary>
        public static void showScreen(object? window, string? position)
        {
        }

        /// <summary>Java <c>getMnemonic(String)</c>.</summary>
        public static char getMnemonic(string? text) => text is { Length: > 0 } ? text[0] : '\0';

        /// <summary>Java <c>zoom(int AD_Table_ID, int Record_ID)</c>.</summary>
        public static void zoom(int adTableId, int recordId)
        {
        }

        /// <summary>Java <c>exit(int status)</c>.</summary>
        public static void exit(int status)
        {
        }

        /// <summary>Java <c>logout()</c>.</summary>
        public static void logout()
        {
        }
    
        /// <summary>Java <c>canAccessInfo(String infoWindowName)</c>: the role's AD_Role.ALLOW_INFO_&lt;name&gt; flag.</summary>
        public static bool canAccessInfo(string infoWindowName)
        {
            var sql = "SELECT COUNT(AD_Role_ID) AS ROWCOUNT FROM AD_Role WHERE AD_Role_ID=" + Env.GetAD_Role_ID(Env.GetCtx())
                + " AND ALLOW_INFO_" + infoWindowName + "='Y'";
            try
            {
                return DB.GetSQLValue(null, sql) > 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("[AEnv] canAccessInfo: " + exception.Message);
                return false;
            }
        }

        /// <summary>Java <c>actionZoom(Lookup, Object)</c>: build the zoom query and zoom to the lookup's window.</summary>
        public static void actionZoom(Compiere.Model.Lookup.Lookup? lookup, object? value)
        {
            if (lookup is null)
            {
                return;
            }

            var zoomQuery = lookup.GetZoomQuery();
            if (zoomQuery is null || value is not null)
            {
                zoomQuery = new Compiere.Model.MQuery();
                var column = lookup.GetColumnName();
                if (column is not null && column.Contains('.'))
                {
                    var position = column.IndexOf('.');
                    zoomQuery.SetZoomTableName(column[..position]);
                    zoomQuery.SetZoomColumnName(column[(position + 1)..]);
                }
                else if (column is not null)
                {
                    zoomQuery.SetZoomColumnName(column);
                    //	remove _ID to get the table name
                    zoomQuery.SetZoomTableName(column.Length > 3 ? column[..^3] : column);
                }

                zoomQuery.SetZoomValue(value);
                zoomQuery.AddRestriction(column ?? string.Empty, Compiere.Model.MQuery.EQUAL, value);
                zoomQuery.SetRecordCount(1); //	guess
            }

            var windowId = lookup.GetZoom(zoomQuery);
            zoom(windowId, zoomQuery);
        }

        /// <summary>Java <c>zoom(int AD_Window_ID, MQuery query)</c>.</summary>
        public static void zoom(int adWindowId, Compiere.Model.MQuery? query)
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                desktop.showZoomWindow(adWindowId, query);
            }
        }

        /// <summary>Java <c>showWindow(Window win)</c>: the application desktop shows the window.</summary>
        public static void showWindow(object? win)
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                desktop.showWindow(win);
            }
        }
}
