using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps.form;

    /// <summary>Port of <c>org.adempiere.webui.apps.form.WCreateFromFactory</c> (91 J, partial): the create-from registry.</summary>
    public static class WCreateFromFactory
    {
        private static readonly Dictionary<int, Type> RegisteredClasses = [];

        /// <summary>Java <c>registerClass(int ad_table_id, Class)</c>.</summary>
        public static void registerClass(int adTableId, Type type) => RegisteredClasses[adTableId] = type;

        /// <summary>The registered class for a table (Java getClass).</summary>
        public static Type? getClass(int adTableId) => RegisteredClasses.TryGetValue(adTableId, out var type) ? type : null;
    
    /// <summary>Java <c>create(GridTab mTab)</c>: instantiates the registered create-from class for the tab's table.</summary>
    public static object? create(object? mTab)
    {
        if (mTab is Compiere.Model.GridTab tab)
        {
            var type = getClass(tab.GetAD_Table_ID());
            if (type is not null)
            {
                return Activator.CreateInstance(type);
            }
        }

        return null;
    }
}
