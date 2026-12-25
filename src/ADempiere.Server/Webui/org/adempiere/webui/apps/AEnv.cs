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

        /// <summary>Java <c>actionRefresh(Lookup, Object, boolean)</c>: refresh + fill the lookup combo box.</summary>
        public static void actionRefresh(Compiere.Model.Lookup.Lookup? lookup, object? value, bool mandatory)
        {
            if (lookup is null)
            {
                return;
            }

            lookup.Refresh();
            if (lookup.IsValidated())
            {
                lookup.FillComboBox(mandatory, false, false, false);
            }
            else
            {
                lookup.FillComboBox(mandatory, true, false, false);
            }
        }

        /// <summary>Java <c>isBrowserSupported()</c>: the Blazor web client runs in a supported browser (Edge/Chrome).</summary>
        public static bool isBrowserSupported() => true;

        /// <summary>Java <c>getLocale(Properties ctx)</c>: "#Locale" (language_COUNTRY) or the login language locale.</summary>
        public static System.Globalization.CultureInfo getLocale(IDictionary<string, object?>? ctx)
        {
            var value = Env.GetContext(ctx, AEnv.LOCALE);
            if (!string.IsNullOrEmpty(value))
            {
                var components = value.Split('_');
                var language = components.Length > 0 ? components[0] : "";
                var country = components.Length > 1 ? components[1] : "";
                var name = string.IsNullOrEmpty(country) ? language : language + "-" + country;
                try
                {
                    return System.Globalization.CultureInfo.GetCultureInfo(name);
                }
                catch (System.Globalization.CultureNotFoundException)
                {
                }
            }

            return Env.GetLanguage(ctx).GetLocale();
        }

        /// <summary>Java <c>getLanguage(Properties ctx)</c>.</summary>
        public static Compiere.Util.Language getLanguage(IDictionary<string, object?>? ctx) => Env.GetLanguage(ctx);

        /// <summary>Java <c>getDialogHeader(Properties ctx, int windowNo)</c>: window name + document no/value/name.</summary>
        public static string getDialogHeader(IDictionary<string, object?>? ctx, int windowNo)
            => getWindowHeader(ctx, windowNo);

        /// <summary>Java <c>getWindowHeader(Properties ctx, int WindowNo)</c>.</summary>
        public static string getWindowHeader(IDictionary<string, object?>? ctx, int windowNo)
        {
            var sb = new System.Text.StringBuilder();
            if (windowNo > 0)
            {
                sb.Append(Env.GetContext(ctx, windowNo, "WindowName", false)).Append("  ");
                var documentNo = Env.GetContext(ctx, windowNo, "DocumentNo", false);
                var value = Env.GetContext(ctx, windowNo, "Value", false);
                var name = Env.GetContext(ctx, windowNo, "Name", false);
                if (!string.IsNullOrEmpty(documentNo))
                {
                    sb.Append(documentNo).Append("  ");
                }

                if (!string.IsNullOrEmpty(value))
                {
                    sb.Append(value).Append("  ");
                }

                if (!string.IsNullOrEmpty(name))
                {
                    sb.Append(name).Append("  ");
                }
            }

            var header = sb.ToString().Trim();
            if (header.Length == 0)
            {
                header = org.adempiere.webui.theme.ThemeManager.getBrowserTitle();
            }

            return header;
        }

        /// <summary>Java <c>getDesktop()</c>.</summary>
        public static object? getDesktop() => SessionManager.getAppDesktop();
}
