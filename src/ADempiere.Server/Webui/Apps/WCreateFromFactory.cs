using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromFactory</c> (91 J, partial): the create-from registry.</summary>
    public static class WCreateFromFactory
    {
        private static readonly Dictionary<int, Type> RegisteredClasses = [];

        /// <summary>Java <c>registerClass(int ad_table_id, Class)</c>.</summary>
        public static void RegisterClass(int adTableId, Type type) => RegisteredClasses[adTableId] = type;

        /// <summary>The registered class for a table (Java getClass).</summary>
        public static Type? GetClass(int adTableId) => RegisteredClasses.TryGetValue(adTableId, out var type) ? type : null;
    }
