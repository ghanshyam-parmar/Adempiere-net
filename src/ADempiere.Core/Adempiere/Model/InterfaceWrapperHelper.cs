using System.Reflection;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Helper to create, save, delete and query bean-interface models over POs.
/// Port of <c>org.adempiere.model.InterfaceWrapperHelper</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>Class&lt;T&gt;</c> → <see cref="Type"/> and the generic type parameter <c>T</c>; the Java
/// <c>Class&lt;T&gt;</c> arguments of the factory methods are the model interface types (<c>I_*</c>), which become the
/// generic argument. <c>Class&lt;?&gt;</c> (the reflection-based table-name lookup) → <see cref="Type"/>.</item>
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>.</item>
/// <item><b>Gap: <c>GridTabWrapper</c> is not ported</b> (a later file of the same package). Every
/// <c>GridTabWrapper.isHandled(...)</c> branch is therefore omitted and the method falls through to the following branch,
/// exactly as the Java code does for an unhandled model: <see cref="Create{T}(object?)"/>, <see cref="Refresh(object?)"/>,
/// <see cref="Save"/>, <see cref="GetCtx(object?,bool)"/>, <see cref="GetTrxName"/>, <see cref="GetId"/>,
/// <see cref="GetModelTableName"/>, <see cref="IsNull"/>, <see cref="GetValueByColumnId{T}"/> and <see cref="GetValue{T}"/>
/// keep only their <c>POWrapper</c> and "not supported" paths. <see cref="Delete"/> already had no GridTabWrapper path in
/// Java (it is commented out there).</item>
/// <item><c>java.lang.reflect.Field</c> (<c>clazz.getField("Table_Name")</c>) → <see cref="Type.GetField(string,BindingFlags)"/>
/// with <see cref="BindingFlags.Public"/>|<see cref="BindingFlags.Static"/>; <c>field.setAccessible(true)</c> has no CLR
/// counterpart (constant fields are readable).</item>
/// <item><b>The nested <see cref="MissingTableNameException"/> is declared here</b> (Java: <c>/* package */ static class
/// MissingTableNameException extends AdempiereException</c> with a private constructor taking a cause). Its visibility is
/// <see langword="internal"/> so that <see cref="POWrapper"/> can catch it, like Java's package-private scope. The Java
/// <c>serialVersionUID</c> is omitted.</item>
/// <item><c>AdempiereException</c>/<c>IllegalStateException</c> → <see cref="AdempiereException"/>/
/// <see cref="InvalidOperationException"/>; <c>Check.assumeNotNull</c>/<c>Check.assume</c> →
/// <see cref="Adempiere.Util.Check"/>.</item>
/// <item><c>PO.get_KeyColumns()/get_ID()/get_ValueOfColumn()/get_ColumnIndex()/get_Value()/get_TableName()</c> →
/// <see cref="PO.Get_KeyColumns"/> / <see cref="PO.GetID"/> / <see cref="PO.Get_ValueOfColumn(int)"/> /
/// <see cref="PO.GetColumnIndex"/> / <see cref="PO.Get_Value(int)"/> / <see cref="PO.Get_TableName"/>.</item>
/// <item>Java's unchecked <c>(T)</c> casts (arbitrary value to the requested generic type) are reproduced with
/// <c>(T?)</c> casts, which fail at run time exactly where the Java cast throws
/// <c>ClassCastException</c>.</item>
/// <item>The Java logger is a <c>CLogger</c> named after the class; <c>Enhance</c>-style <c>Level</c> values map to
/// <see cref="LogLevel"/>.</item>
/// </list>
/// </remarks>
public class InterfaceWrapperHelper
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(InterfaceWrapperHelper));

    /// <summary>
    /// Creates a new instance of the given object using the same context and transaction as
    /// <paramref name="contextProvider"/>.
    /// </summary>
    /// <typeparam name="T">Model interface.</typeparam>
    /// <param name="contextProvider">Any object that carries a context (e.g. a PO, a wrapped PO, a GridTab, ...).</param>
    /// <returns>New instance.</returns>
    public static T? NewInstance<T>(object? contextProvider) where T : class
    {
        Adempiere.Util.Check.AssumeNotNull(contextProvider, "contextProvider not null");
        var ctx = GetCtx(contextProvider);
        var trxName = GetTrxName(contextProvider);
        return Create<T>(ctx, trxName);
    }

    /// <summary>Wraps the given model into the given model interface.</summary>
    public static T? Create<T>(object? model) where T : class
    {
        if (model is null)
        {
            return null;
        }
        else if (POWrapper.IsHandled(model))
        {
            return POWrapper.Create<T>(model);
        }
        else
        {
            throw new AdempiereException("Model wrapping is not supported for " + model + " (class:" + model.GetType() + ")");
        }
    }

    /// <summary>Creates a new instance of the given model interface.</summary>
    public static T? Create<T>(IDictionary<string, object?> ctx, string? trxName) where T : class
    {
        var bean = POWrapper.Create<T>(ctx, trxName);
        return bean;
    }

    /// <summary>Creates a new instance of the given model interface.</summary>
    public static T? Create<T>(IDictionary<string, object?> ctx, int id, string? trxName) where T : class
    {
        var bean = POWrapper.Create<T>(ctx, id, trxName);
        return bean;
    }

    /// <summary>Creates a new instance of the given model interface over the named table.</summary>
    public static T? Create<T>(IDictionary<string, object?> ctx, string? tableName, int id, string? trxName) where T : class
    {
        var bean = POWrapper.Create<T>(ctx, tableName, id, trxName);
        return bean;
    }

    /// <summary>Reloads the model.</summary>
    public static void Refresh(object? model)
    {
        if (POWrapper.IsHandled(model))
        {
            POWrapper.Refresh(model);
        }
        else
        {
            throw new AdempiereException("Not supported model " + model + " (class:" + model?.GetType() + ")");
        }
    }

    /// <summary>Reloads the model using the given transaction.</summary>
    public static void Refresh(object? model, string? trxName)
    {
        if (POWrapper.IsHandled(model))
        {
            POWrapper.Refresh(model, trxName);
        }
        else
        {
            throw new AdempiereException("Not supported model " + model + " (class:" + model?.GetType() + ")");
        }
    }

    /// <summary>Saves the model (a null model is logged and ignored).</summary>
    public static void Save(object? model)
    {
        if (model is null)
        {
            logger.Log(LogLevel.Warning, "Saving null model ignored. Possible development issue. Ignored.", new AdempiereException());
        }
        else if (POWrapper.IsHandled(model))
        {
            POWrapper.Save(model);
        }
        else
        {
            logger.Log(LogLevel.Severe, "PO not handled: " + model + "(class=" + model.GetType() + "). Ignored.", new AdempiereException());
        }
    }

    /// <summary>Gets the context of the model.</summary>
    public static IDictionary<string, object?> GetCtx(object? model)
    {
        return GetCtx(model, false);
    }

    /// <summary>
    /// Gets the context of the model and, when <paramref name="useClientOrgFromModel"/> is set, sets the context
    /// <c>AD_Client_ID</c> and <c>AD_Org_ID</c> according to the model.
    /// </summary>
    public static IDictionary<string, object?> GetCtx(object? model, bool useClientOrgFromModel)
    {
        if (model is null)
        {
            return Env.GetCtx();
        }
        else if (POWrapper.IsHandled(model))
        {
            return POWrapper.GetCtx(model, useClientOrgFromModel);
        }
        else
        {
            logger.Log(LogLevel.Warning, "Cannot get context from object: " + model + ". Returning global context.", new AdempiereException());
            return Env.GetCtx();
        }
    }

    /// <summary>Gets the transaction name of the model.</summary>
    public static string? GetTrxName(object? model)
    {
        if (model is null)
        {
            return null;
        }
        else if (POWrapper.IsHandled(model))
        {
            return POWrapper.GetTrxName(model);
        }
        else
        {
            logger.Log(LogLevel.Warning, "Cannot get trxName from object: " + model + ". Returning null.", new AdempiereException());
            return null;
        }
    }

    /// <summary>Deletes the model.</summary>
    public static void Delete(object? model)
    {
        Adempiere.Util.Check.Assume(model is not null, "model is null");

        if (POWrapper.IsHandled(model))
        {
            POWrapper.Delete(model);
        }
        // else if (GridTabWrapper.isHandled(model))
        // GridTabWrapper.
        else
        {
            throw new InvalidOperationException("delete is not supported for " + model);
        }
    }

    /// <summary>Returns the underlying PO of the model, or <see langword="null"/>.</summary>
    public static PO? GetPO(object? model)
    {
        return POWrapper.GetPO(model);
    }

    /// <summary>Returns the record id of the model.</summary>
    public static int GetId(object? model)
    {
        if (model is null)
        {
            return -1;
        }
        else if (POWrapper.IsHandled(model))
        {
            var po = POWrapper.GetPO(model, false);
            if (po is null)
            {
                return -1;
            }

            var keyColumns = po.Get_KeyColumns();
            if (keyColumns is null || keyColumns.Length != 1)
            {
                return -1;
            }

            return po.GetID();
        }
        else
        {
            throw new AdempiereException("Not supported model " + model + " (class:" + model.GetType() + ")");
        }
    }

    /// <summary>
    /// Introduced to be thrown instead of <see cref="AdempiereException"/>: it is a pain to have a breakpoint on
    /// <c>AdempiereException</c> and stop every time <see cref="InterfaceWrapperHelper"/> throws.
    /// </summary>
    internal sealed class MissingTableNameException : AdempiereException
    {
        internal MissingTableNameException(Exception? cause)
            : base(cause)
        {
        }
    }

    /// <summary>
    /// Checks the static variable <c>Table_Name</c> of the given interface and returns its content.
    /// </summary>
    /// <param name="clazz">Model interface type.</param>
    /// <returns>Table name associated with the given interface.</returns>
    /// <exception cref="AdempiereException">If <c>Table_Name</c> is not defined or not accessible.</exception>
    public static string GetTableName(Type clazz)
    {
        try
        {
            var field = clazz.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static);
            if (field is null)
            {
                throw new MissingMemberException(clazz.FullName, "Table_Name");
            }
            return (string?)field.GetValue(null) ?? throw new MissingMemberException(clazz.FullName, "Table_Name");
        }
        catch (Exception e)
        {
            throw new MissingTableNameException(e);
        }
    }

    /// <summary>
    /// Checks the static variable <c>Table_Name</c> of the given interface and returns its content.
    /// </summary>
    /// <param name="clazz">Model interface type.</param>
    /// <returns>Table name associated with the given interface, or <see langword="null"/> if the interface has no
    /// <c>Table_Name</c>.</returns>
    public static string? GetTableNameOrNull(Type clazz)
    {
        try
        {
            var field = clazz.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static);
            return (string?)field?.GetValue(null);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Gets the table name of the wrapped model.</summary>
    /// <exception cref="AdempiereException">If the model is null or not supported.</exception>
    public static string? GetModelTableName(object? model)
    {
        if (model is null)
        {
            throw new AdempiereException("Cannot get TableName for a null model. Possible development issue.");
        }
        else if (POWrapper.IsHandled(model))
        {
            return POWrapper.GetPO(model)?.Get_TableName();
        }
        else
        {
            throw new AdempiereException("Cannot get TableName from model: " + model);
        }
    }

    /// <summary>Whether the given column of the model is null.</summary>
    public static bool IsNull(object? model, string columnName)
    {
        if (model is null)
        {
            return true;
        }
        else if (POWrapper.IsHandled(model))
        {
            return POWrapper.IsNull(model, columnName);
        }
        else
        {
            throw new AdempiereException("Model wrapping is not supported for " + model + " (class:" + model.GetType() + ")");
        }
    }

    /// <summary>Gets the value of a column by its <c>AD_Column_ID</c>.</summary>
    public static T? GetValueByColumnId<T>(object? model, int adColumnId)
    {
        Adempiere.Util.Check.AssumeNotNull(model, "model is not null");
        Adempiere.Util.Check.Assume(adColumnId > 0, "adColumnId > 0");

        if (POWrapper.IsHandled(model))
        {
            var po = POWrapper.GetPO(model, false);
            var value = (T?)po?.Get_ValueOfColumn(adColumnId);
            return value;
        }
        // else if (POJOWrapper.isHandled(model))
        // {
        // final POJOWrapper wrapper = POJOWrapper.getWrapper(model);
        // // MColumn.getColumnName(ctx, AD_Column_ID)
        // }
        else
        {
            throw new AdempiereException("Model wrapping is not supported for " + model + " (class:" + model?.GetType() + ")");
        }
    }

    /// <summary>Gets the value of the given column, or <see langword="null"/> when the column does not exist.</summary>
    public static T? GetValueOrNull<T>(object? model, string? columnName)
    {
        const bool throwExIfColumnNotFound = false;
        var value = getValue<T>(model, columnName, throwExIfColumnNotFound);
        return value;
    }

    /// <summary>Gets the value of the given column.</summary>
    public static T? GetValue<T>(object? model, string? columnName)
    {
        const bool throwExIfColumnNotFound = true;
        var value = getValue<T>(model, columnName, throwExIfColumnNotFound);
        return value;
    }

    private static T? getValue<T>(object? model, string? columnName, bool throwExIfColumnNotFound)
    {
        Adempiere.Util.Check.AssumeNotNull(model, "model is not null");
        Adempiere.Util.Check.AssumeNotNull(columnName, "columnName is not null");

        if (POWrapper.IsHandled(model))
        {
            var po = POWrapper.GetPO(model, false);
            var idx = po?.GetColumnIndex(columnName) ?? -1;
            if (idx < 0)
            {
                if (throwExIfColumnNotFound)
                {
                    throw new AdempiereException("No columnName " + columnName + " found for " + model);
                }
                else
                {
                    return default;
                }
            }
            var value = po!.Get_Value(idx);
            return (T?)value;
        }
        else
        {
            throw new AdempiereException("Model wrapping is not supported for " + model + " (class:" + model?.GetType() + ")");
        }
    }
}
