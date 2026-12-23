using Adempiere.Core.Domains.Models;
using Adempiere.Pipo;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Singleton registry of the import element handlers: maps an element value (tag or table name) to the handler that
/// processes it, with the default handler set (data, workflow, table, generic PO, code snippet, distributed file,
/// SQL statement, entity type and print format).
/// Port of <c>org.adempiere.pipo.handler.PackinCustomHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.HashMap</c> → <see cref="Dictionary{TKey,TValue}"/> of string/ElementHandler.</item>
/// <item>Java starts with a <see langword="null"/> map and assigns it in <c>createDefaultHandlers</c>; the port
/// initializes the field with an empty map so it can stay non-nullable and replaces it when the defaults are built.</item>
/// <item><c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c> (the fully qualified form this port uses).</item>
/// </list>
/// Pending ports: the concrete handlers this registry instantiates are the 29 classes of
/// <c>org.adempiere.pipo.handler</c> being ported separately (<c>DataElementHandler</c>,
/// <c>WorkflowElementHandler</c>, <c>TableElementHandler</c>, <c>CodeSnipitElementHandler</c>,
/// <c>DistFileElementHandler</c>, <c>SQLStatementElementHandler</c>, <c>EntityTypeElementHandler</c>,
/// <c>PrintFormatElementHandler</c> and the <c>GenericPOHandler</c> in <see cref="Adempiere.Pipo"/>).
/// </remarks>
public class PackinCustomHandler
{
    /// <summary>Custom handler instance.</summary>
    private static PackinCustomHandler? instance;

    /// <summary>Handlers.</summary>
    private Dictionary<string, ElementHandler> handlers = new(StringComparer.Ordinal);

    /// <summary>Default constructor.</summary>
    private PackinCustomHandler()
    {
        CreateDefaultHandlers();
    }

    /// <summary>Create the default handlers.</summary>
    private void CreateDefaultHandlers()
    {
        var dataHandler = new DataElementHandler();
        handlers = new Dictionary<string, ElementHandler>(StringComparer.Ordinal);
        handlers["adempieredata"] = dataHandler;
        handlers[GenericPOHandler.TAG_Name + "_" + I_AD_Workflow.Table_Name] = new WorkflowElementHandler();
        handlers["data"] = dataHandler;
        handlers["dtable"] = dataHandler;
        handlers["drow"] = dataHandler;
        handlers["dcolumn"] = dataHandler;
        handlers[GenericPOHandler.Column_TAG_Name] = new TableElementHandler();
        handlers[GenericPOHandler.TAG_Name] = new GenericPOHandler();
        handlers["codesnipit"] = new CodeSnipitElementHandler();
        handlers["distfile"] = new DistFileElementHandler();
        handlers["SQLStatement"] = new SQLStatementElementHandler();
        handlers[EntityTypeElementHandler.TAG_Name] = new EntityTypeElementHandler();
        handlers[GenericPOHandler.TAG_Name + "_" + I_AD_PrintFormat.Table_Name] = new PrintFormatElementHandler();
    }

    /// <summary>Get the instance, creating it on first use.</summary>
    /// <returns>The singleton.</returns>
    public static PackinCustomHandler GetInstance()
    {
        instance ??= new PackinCustomHandler();
        //	Default
        return instance;
    }

    /// <summary>Add or overwrite the handler of a table.</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="tableHandler">Table handler.</param>
    public void AddTableHandler(string? tableName, ElementHandler tableHandler)
    {
        if (global::Compiere.Util.Util.IsEmpty(tableName))
        {
            return;
        }

        //	Put it
        handlers[GenericPOHandler.TAG_Name + "_" + tableName!.Trim()] = tableHandler;
    }

    /// <summary>Add or overwrite a custom handler for a key.</summary>
    /// <param name="keyHandler">Handler key (element value).</param>
    /// <param name="tableHandler">Handler.</param>
    public void AddCustomHandler(string? keyHandler, ElementHandler tableHandler)
    {
        if (global::Compiere.Util.Util.IsEmpty(keyHandler))
        {
            return;
        }

        //	Put it
        handlers[keyHandler!.Trim()] = tableHandler;
    }

    /// <summary>Get the handler of a key.</summary>
    /// <param name="key">Handler key (element value).</param>
    /// <returns>The handler, or <see langword="null"/>.</returns>
    public ElementHandler? GetHandler(string? key)
    {
        if (global::Compiere.Util.Util.IsEmpty(key))
        {
            return null;
        }

        return handlers.TryGetValue(key!, out var handler) ? handler : null;
    }

    /// <summary>Get the handler of a table name.</summary>
    /// <param name="tableName">Table name.</param>
    /// <returns>The handler, or <see langword="null"/>.</returns>
    public ElementHandler? GetHandlerFromTableName(string? tableName)
    {
        if (global::Compiere.Util.Util.IsEmpty(tableName))
        {
            return null;
        }

        return GetHandler(GenericPOHandler.TAG_Name + "_" + tableName!.Trim());
    }
}
