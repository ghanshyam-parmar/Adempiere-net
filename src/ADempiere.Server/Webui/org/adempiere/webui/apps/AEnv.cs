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
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                desktop.showWindow(window, "center");
            }
        }

        /// <summary>Java <c>positionCenterScreen(Window)</c>.</summary>
        public static void positionCenterScreen(object? window)
        {
            showCenterScreen(window);
        }

        /// <summary>Java <c>showScreen(Window, String)</c>.</summary>
        public static void showScreen(object? window, string? position)
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                desktop.showWindow(window, position);
            }
        }

        /// <summary>Java <c>getMnemonic(String)</c>.</summary>
        public static char getMnemonic(string? text)
        {
            if (text is null)
            {
                return '\0';
            }

            var pos = text.IndexOf('&');
            if (pos != -1 && pos + 1 < text.Length)  //  We have a mnemonic.
            {
                return text[pos + 1];
            }

            return '\0';
        }

        /// <summary>Java <c>zoom(int AD_Table_ID, int Record_ID)</c>.</summary>
        public static void zoom(int adTableId, int recordId)
        {
            string? tableName = null;
            var adWindowId = 0;
            var poWindowId = 0;
            var sql = "SELECT TableName, AD_Window_ID, PO_Window_ID FROM AD_Table WHERE AD_Table_ID=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, new object?[] { adTableId });
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    tableName = rs.IsDBNull(0) ? null : rs.GetString(0);
                    adWindowId = rs.IsDBNull(1) ? 0 : rs.GetInt32(1);
                    poWindowId = rs.IsDBNull(2) ? 0 : rs.GetInt32(2);
                }
            }
            catch (Exception e)
            {
                CLogger.GetCLogger(typeof(AEnv)).Log(Compiere.Util.LogLevel.Severe, sql, e);
            }

            //  Nothing to Zoom to.
            if (tableName is null || adWindowId == 0)
            {
                return;
            }

            //  PO Zoom ?
            var isSOTrx = true;
            if (poWindowId != 0)
            {
                var whereClause = tableName + "_ID=" + recordId;
                isSOTrx = DB.IsSOTrx(tableName, whereClause);
                if (!isSOTrx)
                {
                    adWindowId = poWindowId;
                }
            }

            CLogger.GetCLogger(typeof(AEnv)).Config(tableName + " - Record_ID=" + recordId + " (IsSOTrx=" + isSOTrx + ")");
            zoom(adWindowId, Compiere.Model.MQuery.GetEqualQuery(tableName + "_ID", recordId));
        }

        /// <summary>Java <c>exit(int status)</c>.</summary>
        public static void exit(int status)
        {
            endSession();
            _ = status;
        }

        /// <summary>Java <c>logout()</c>.</summary>
        public static void logout()
        {
            endSession();
        }

        /// <summary>The shared part of Java <c>Env.exitEnv</c>/<c>Env.logout</c>: ends the AD_Session and resets the
        /// caches (the ported <see cref="Env"/> has no <c>exitEnv</c>/<c>logout</c>/<c>reset</c>, so the session logout
        /// and the cache reset are called directly).</summary>
        private static void endSession()
        {
            Compiere.Model.MSession.Get(Env.GetCtx(), false)?.Logout();
            CacheMgt.Get().Reset();
        }
    
        /// <summary>Java <c>canAccessInfo(String infoWindowName)</c>: the role's AD_Role.ALLOW_INFO_&lt;name&gt; flag.
        /// The Java callers pass the AD_Role column suffix (PRODUCT, BPARTNER, CASHJOURNAL, ...); the web UI also
        /// passes the info-window name (InfoProduct, InfoCashLine, ...), so those names are mapped to the matching
        /// AD_Role.Allow_Info_* column token here (e.g. InfoCashLine -> CASHJOURNAL, InfoBPartner -> BPARTNER).</summary>
        public static bool canAccessInfo(string infoWindowName)
        {
            var token = InfoAccessToken(infoWindowName);
            var sql = "SELECT COUNT(AD_Role_ID) AS ROWCOUNT FROM AD_Role WHERE AD_Role_ID=" + Env.GetAD_Role_ID(Env.GetCtx())
                + " AND ALLOW_INFO_" + token + "='Y'";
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

        /// <summary>Maps an info-window name (InfoProduct/InfoBPartner/.../InfoCashLine/InfoAssignment) onto the
        /// AD_Role.Allow_Info_* column token used by <see cref="canAccessInfo"/>; a token is returned unchanged.</summary>
        public static string InfoAccessToken(string? infoWindowName)
        {
            var name = infoWindowName ?? string.Empty;
            return name switch
            {
                "InfoProduct" => "PRODUCT",
                "InfoBPartner" => "BPARTNER",
                "InfoAsset" => "ASSET",
                "InfoAccount" => "ACCOUNT",
                "InfoSchedule" => "SCHEDULE",
                "InfoOrder" => "ORDER",
                "InfoInvoice" => "INVOICE",
                "InfoInOut" => "INOUT",
                "InfoPayment" => "PAYMENT",
                "InfoCashLine" => "CASHJOURNAL",
                "InfoAssignment" => "RESOURCE",
                _ => name,
            };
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

        /// <summary>
        /// Java <c>zoom(MQuery)</c>: opens the window of the query's table, choosing the PO window when the record is
        /// not an SO transaction. The Java body is reproduced here now that the ported <see cref="Compiere.Model.MQuery"/>
        /// carries its table name (previously a private helper in <c>ZkReportViewer</c>).
        /// </summary>
        /// <param name="query">the query, or <see langword="null"/>.</param>
        public static void zoom(Compiere.Model.MQuery? query)
        {
            if (query is null || string.IsNullOrEmpty(query.GetTableName()))
            {
                return;
            }

            var tableName = query.GetTableName()!;
            var adWindowId = 0;
            var poWindowId = 0;
            var sql = "SELECT AD_Window_ID, PO_Window_ID FROM AD_Table WHERE TableName=?";
            try
            {
                using var pstmt = DB.PrepareStatement(sql, new object?[] { tableName });
                using var rs = pstmt.ExecuteReader();
                if (rs.Read())
                {
                    adWindowId = rs.IsDBNull(0) ? 0 : rs.GetInt32(0);
                    poWindowId = rs.IsDBNull(1) ? 0 : rs.GetInt32(1);
                }
            }
            catch (Exception e)
            {
                CLogger.GetCLogger(typeof(AEnv)).Log(Compiere.Util.LogLevel.Severe, sql, e);
            }

            if (adWindowId == 0)
            {
                return;
            }

            var isSOTrx = true;
            if (poWindowId != 0)
            {
                try
                {
                    var value = DB.GetSQLValueStringEx(null,
                        "SELECT IsSOTrx FROM " + tableName + " WHERE " + query.GetWhereClause(false));
                    isSOTrx = value == null || value == "Y";
                }
                catch (Exception e)
                {
                    CLogger.GetCLogger(typeof(AEnv)).Log(Compiere.Util.LogLevel.Severe, "zoom - isSOTrx", e);
                }

                if (!isSOTrx)
                {
                    adWindowId = poWindowId;
                }
            }

            zoom(adWindowId, query);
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

        /// <summary>Java s_workflow_Window_ID.</summary>
        private static int s_workflow_Window_ID;

        /// <summary>Java <c>cacheReset(String tableName, int Record_ID)</c>: resets the cached records (the port's
        /// CacheMgt has a global Reset).</summary>
        public static void cacheReset(string? tableName, int recordId)
        {
            CacheMgt.Get().Reset();
        }

        /// <summary>Java <c>contains(Component parent, Component child)</c>: true when parent == child or parent is an
        /// ancestor of child (the port components do not expose their parent chain).</summary>
        public static bool contains(object? parent, object? child) => ReferenceEquals(parent, child);

        /// <summary>Java <c>getImage(String fileNameInImageDir)</c>.</summary>
        public static Uri? getImage(string fileNameInImageDir) => getImage(fileNameInImageDir, false);

        /// <summary>Java <c>getImage(String fileNameInImageDir, boolean dark)</c>: the theme folder + file name URI.</summary>
        public static Uri? getImage(string fileNameInImageDir, bool dark)
        {
            var folder = dark ? org.adempiere.webui.theme.ITheme.IMAGE_FOLDER_DARK : org.adempiere.webui.theme.ITheme.IMAGE_FOLDER;
            return Uri.TryCreate(folder + fileNameInImageDir, UriKind.RelativeOrAbsolute, out var uri) ? uri : null;
        }

        /// <summary>Java <c>getMenuIconFile(String action)</c>: the menu image for the MMenu action type.</summary>
        public static string getMenuIconFile(string? action)
        {
            if (Compiere.Model.MMenu.ACTION_Report.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_REPORT_IMAGE;
            }

            if (Compiere.Model.MMenu.ACTION_Process.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_PROCESS_IMAGE;
            }

            if (Compiere.Model.MMenu.ACTION_WorkFlow.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_WORKFLOW_IMAGE;
            }

            if (Compiere.Model.MMenu.ACTION_Task.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_TASK_IMAGE;
            }

            if (Compiere.Model.MMenu.ACTION_Workbench.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_WORKBENCH_IMAGE;
            }

            if (Compiere.Model.MMenu.ACTION_SmartBrowse.Equals(action))
            {
                return org.adempiere.webui.theme.ITheme.MENU_BROWSER_IMAGE;
            }

            return org.adempiere.webui.theme.ITheme.MENU_WINDOW_IMAGE;
        }

        /// <summary>Java <c>isFirefox2()</c>: the HTTP user agent is not available in the port - false.</summary>
        public static bool isFirefox2() => false;

        /// <summary>Java <c>isInternetExplorer()</c>: the HTTP user agent is not available in the port - false.</summary>
        public static bool isInternetExplorer() => false;

        /// <summary>Java <c>showCenterWindow(Window parent, Window window)</c>: attaches the window to the parent and shows
        /// it centered (the port has no ZK appendChild).</summary>
        public static void showCenterWindow(object? parent, object? window)
        {
            if (parent is Component.Window parentWindow && window is not null)
            {
                parentWindow.appendChild(window);
            }

            showScreen(window, "parent,center");
        }

        /// <summary>Java <c>startWorkflowProcess(int AD_Table_ID, int Record_ID)</c>: zooms to the Workflow Process window
        /// restricted to the table + record.</summary>
        public static void startWorkflowProcess(int adTableId, int recordId)
        {
            if (s_workflow_Window_ID <= 0)
            {
                s_workflow_Window_ID = DB.GetSQLValue(null,
                    "SELECT AD_Window_ID FROM AD_Window WHERE Name = 'Workflow Process'");
            }

            if (s_workflow_Window_ID <= 0)
            {
                return;
            }

            var query = new Compiere.Model.MQuery();
            query.AddRestriction("AD_Table_ID", Compiere.Model.MQuery.EQUAL, adTableId);
            query.AddRestriction("Record_ID", Compiere.Model.MQuery.EQUAL, recordId);
            zoom(s_workflow_Window_ID, query);
        }

        /// <summary>Java windowCache: per language|role window VO cache.</summary>
        private static readonly Dictionary<string, CCache<int, Compiere.Model.GridWindowVO>> windowCache = [];

        /// <summary>Java <c>getMWindowVO(int WindowNo, int AD_Window_ID, int AD_Menu_ID)</c>: the window value object,
        /// taken from the (language|role) cache when caching is on, else created by GridWindowVO.create, cached and
        /// synced with the window context keys (WindowNo + "|").</summary>
        public static Compiere.Model.GridWindowVO? getMWindowVO(int WindowNo, int AD_Window_ID, int AD_Menu_ID)
        {
            var ctx = Env.GetCtx();
            Compiere.Model.GridWindowVO? mWindowVO = null;
            var windowKey = Env.GetLanguage(ctx).GetLocale() + "|" + Env.GetAD_Role_ID(ctx);
            if (AD_Window_ID != 0 && Ini.IsCacheWindow())
            {
                lock (windowCache)
                {
                    if (windowCache.TryGetValue(windowKey, out var cache))
                    {
                        mWindowVO = cache.Get(AD_Window_ID);
                        if (mWindowVO is not null)
                        {
                            mWindowVO = mWindowVO.Clone(WindowNo);
                        }
                    }
                }
            }

            //  Create Window Model on Client
            if (mWindowVO is null)
            {
                mWindowVO = Compiere.Model.GridWindowVO.Create(ctx, WindowNo, AD_Window_ID, AD_Menu_ID);
                if (mWindowVO is not null)
                {
                    lock (windowCache)
                    {
                        if (!windowCache.TryGetValue(windowKey, out var cache))
                        {
                            cache = new CCache<int, Compiere.Model.GridWindowVO>("AD_Window", 10);
                            windowCache[windowKey] = cache;
                        }

                        cache.Put(AD_Window_ID, mWindowVO);
                    }
                }
            }

            if (mWindowVO is null)
            {
                return null;
            }

            //  Check (remote) context
            if (!ReferenceEquals(mWindowVO.ctx, ctx))
            {
                foreach (var key in mWindowVO.ctx.Keys.ToArray())
                {
                    if (key.StartsWith(WindowNo + "|", StringComparison.Ordinal))
                    {
                        var value = mWindowVO.ctx[key];
                        Env.SetContext(ctx, key, value?.ToString());
                    }
                }

                mWindowVO.SetCtx(ctx);
            }

            return mWindowVO;
        }

        /// <summary>Java <c>postImmediate(int WindowNo, int AD_Client_ID, int AD_Table_ID, int Record_ID,
        /// boolean force)</c>: immediate accounting post with the client's accounting schemas; null on success else error.</summary>
        public static string? postImmediate(int WindowNo, int AD_Client_ID, int AD_Table_ID, int Record_ID, bool force)
        {
            var ass = Compiere.Model.Acct.Core.MAcctSchema.GetClientAcctSchema(Env.GetCtx(), AD_Client_ID);
            return Compiere.Acct.Doc.PostImmediate(ass, AD_Table_ID, Record_ID, force, null);
        }

        /// <summary>Java <c>mergePdf(List&lt;File&gt; pdfList, File outFile)</c>: merges the PDF files through IText7Document.</summary>
        public static void mergePdf(List<FileInfo> pdfList, FileInfo outFile)
            => Adempiere.Pdf.IText7Document.MergePdf(pdfList, outFile);

        /// <summary>Java <c>logout0()</c>: removes the window cache entry for the session and ends the AD_Session.</summary>
        public static void logout0()
        {
            var ctx = Env.GetCtx();
            var sessionID = Env.GetContext(ctx, "#AD_Session_ID");
            windowCache.Remove(sessionID ?? string.Empty);
            //  End Session
            Compiere.Model.MSession.Get(ctx, false)?.Logout();
        }
}
