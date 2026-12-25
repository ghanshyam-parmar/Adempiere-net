using Component = org.adempiere.webui.component;
using Compiere.Util;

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
}
