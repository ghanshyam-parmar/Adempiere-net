using System.Linq;
using System.Reflection;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Wraps a PO object to a given bean interface. Example:
/// <code>
/// I_C_Invoice_Customized invoiceCustomized = POWrapper.Create&lt;I_C_Invoice_Customized&gt;(invoice);
/// invoiceCustomized.CustomValue1 = 12345;
/// invoice.saveEx();
/// </code>
/// Port of <c>org.adempiere.model.POWrapper</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>java.lang.reflect.InvocationHandler</c> + <c>Proxy.newProxyInstance</c> → <see cref="DispatchProxy"/>: the
/// class derives from it, <see cref="Create{T}(object?,bool,string?)"/> builds the proxy with
/// <c>DispatchProxy.Create&lt;T, POWrapper&gt;()</c> and the handler state is assigned on the returned proxy (the generated
/// proxy type derives from <see cref="POWrapper"/>). The C# runtime requires the wrapped type to be an <b>interface</b>, so
/// the Java overloads that take a <c>Class&lt;T&gt;</c> become generic methods whose type argument is that interface (the
/// generated <c>I_*</c> model interfaces).</item>
/// <item><c>Class&lt;?&gt;</c> → <see cref="Type"/>; <c>cl.isInstance(obj)</c> → <c>obj is T</c>;
/// <c>cl.getClassLoader()</c> has no CLR counterpart and is not needed by <see cref="DispatchProxy"/>.</item>
/// <item><c>Method.invoke(po, args)</c> (the fall-through branch) → reflection on the PO type: the method with the same
/// name and argument types is looked up on <c>po.GetType()</c> and invoked. This covers the <c>Object</c> methods and the
/// non-getter/setter PO methods; an unsupported name throws <see cref="ArgumentException"/> like Java's
/// <c>IllegalArgumentException</c>.</item>
/// <item><b>Gap: <c>GridTabWrapper</c> is not ported</b> (it is a later file of the same package). The
/// <c>instanceof GridTabWrapper</c> branches of <c>getPO(Object)</c> (which reload the PO from the wrapper's current
/// <c>GridTab</c> row) are therefore omitted; every other branch behaves as in Java. <c>Proxy.isProxyClass</c> +
/// <c>Proxy.getInvocationHandler</c> become a single <c>is POWrapper</c> pattern match, because the proxy instance *is* the
/// <see cref="POWrapper"/> in the CLR model.</item>
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>new Properties(po.getCtx())</c> (copy) →
/// <see cref="Dictionary{TKey,TValue}"/> copy. The ported <see cref="Env"/> has no <c>setContext</c>, so the
/// <c>#AD_Client_ID</c>/<c>#AD_Org_ID</c> entries are written directly into the copied dictionary.</item>
/// <item><c>BigDecimal.ZERO</c> → <c>0m</c>; <c>int.class</c>/<c>BigDecimal.class</c> comparisons → comparisons against
/// <see cref="int"/> / <see cref="decimal"/> (and their nullable forms, since the generated interfaces expose
/// <c>decimal?</c>).</item>
/// <item><c>PO.get_TableName()/get_ID()/get_ColumnIndex()/get_Value()/get_ValueAsInt()/get_ValueOld()</c> →
/// <see cref="PO.Get_TableName"/> / <see cref="PO.GetID"/> / <see cref="PO.GetColumnIndex"/> /
/// <see cref="PO.Get_Value(string?)"/> / <see cref="PO.Get_ValueAsInt(int)"/> / <see cref="PO.Get_ValueOld(int)"/>;
/// <c>po.load(trxName)</c> → <see cref="PO.Load"/>; <c>po.saveEx()/deleteEx(false)</c> →
/// <see cref="PO.SaveEx()"/>/<see cref="PO.DeleteEx(bool,string?)"/>.</item>
/// <item><c>MTable.get(ctx, tableName).getPO(id, trxName)</c> → <see cref="MTable.Get"/> plus
/// <see cref="MTable.GetPO(int,string?)"/>, which returns <see langword="null"/> exactly where Java's does.
/// <c>Check.assumeNotNull</c> → <see cref="Adempiere.Util.Check.AssumeNotNull"/>.</item>
/// <item>The Java <c>serialVersionUID</c> is omitted; Java's checked <c>Throwable</c> declarations have no C# counterpart.
/// The protected members <see cref="getValue"/>, <see cref="checkZeroIdValue"/> and <see cref="invokeParent"/> are kept
/// even though no class in the port calls them (they are the extension points of the Java class, and
/// <see cref="getValue"/> carries the <c>useOldValues</c>/<c>trlAdLanguage</c> semantics used by
/// <see cref="Create{T}(object?,bool,string?)"/>).</item>
/// </list>
/// </remarks>
public class POWrapper : DispatchProxy
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(POWrapper));

    private Type? interfaceClass;
    private PO? po;
    private bool useOldValues;
    private string? trlAdLanguage;

    // ---------------------------------------------------------------- static factory methods

    /// <summary>Creates a wrapper of <paramref name="po"/> for the given model interface.</summary>
    public static T? Create<T>(object? po) where T : class
    {
        return Create<T>(po, false);
    }

    /// <summary>Creates a wrapper of <paramref name="po"/> for the given model interface.</summary>
    public static T? Create<T>(object? po, bool useOldValues) where T : class
    {
        return Create<T>(po, useOldValues, null);
    }

    /// <summary>Creates a wrapper of <paramref name="obj"/> for the given model interface.</summary>
    public static T? Create<T>(object? obj, bool useOldValues, string? trlAdLanguage) where T : class
    {
        if (obj is null)
        {
            return null;
        }
        if (obj is T instance && !useOldValues && trlAdLanguage is null)
        {
            return instance;
        }
        PO? target = obj as PO;
        target ??= GetPO(obj);
        if (target is null)
        {
            throw new AdempiereException("Not a PO object - " + obj);
        }

        //
        // Check TableName
        var classTableName = InterfaceWrapperHelper.GetTableNameOrNull(typeof(T));
        if (classTableName is not null)
        {
            var poTableName = target.Get_TableName();
            if (!classTableName.Equals(poTableName))
            {
                throw new ArgumentException("PO " + target + " (TableName:" + poTableName + ") and class " + typeof(T) + " (TableName:" + classTableName + ") are not compatible");
            }
        }

        var proxy = DispatchProxy.Create<T, POWrapper>();
        var wrapper = (POWrapper)(object)proxy;
        wrapper.interfaceClass = typeof(T);
        wrapper.po = target;
        wrapper.useOldValues = useOldValues;
        wrapper.trlAdLanguage = trlAdLanguage;
        return proxy;
    }

    /// <summary>Creates a new instance of the given model interface.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="id">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>New instance, or <see langword="null"/> if not found.</returns>
    public static T? Create<T>(IDictionary<string, object?> ctx, int id, string? trxName = null) where T : class
    {
        if (id < 0)
        {
            return null;
        }

        var tableName = getTableName(typeof(T));
        return Create<T>(ctx, tableName, id, trxName);
    }

    /// <summary>Creates a new instance of the given model interface over the named table.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="tableName">Table name to be queried.</param>
    /// <param name="id">Record id.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <returns>New instance, or <see langword="null"/> if not found.</returns>
    public static T? Create<T>(IDictionary<string, object?> ctx, string? tableName, int id, string? trxName = null) where T : class
    {
        if (id < 0)
        {
            return null;
        }

        Adempiere.Util.Check.AssumeNotNull(tableName, "tableName not null");
        var table = MTable.Get(ctx, tableName);
        var po = table?.GetPO(id, trxName);

        if (po is null || po.GetID() != id)
        {
            // throw new AdempiereException("@PONotFound@ @" + tableName + "@ (ID=" + record_id + ")");
            return null;
        }
        return Create<T>(po);
    }

    /// <summary>Creates a new instance of the given model interface.</summary>
    public static T? Create<T>(IDictionary<string, object?> ctx, string? trxName = null) where T : class
    {
        var tableName = getTableName(typeof(T));
        var table = MTable.Get(ctx, tableName);
        var po = table?.GetPO(0, trxName);
        if (po is null)
        {
            // throw new AdempiereException("@PONotFound@ @" + tableName + "@ (ID=" + record_id + ")");
            return null;
        }
        return Create<T>(po);
    }

    /// <summary>Translates the model to the current (or the given) language.</summary>
    public static T? Translate<T>(T model) where T : class
    {
        return Translate(model, null); // trlAdLanguage=null(autodetect from context)
    }

    /// <summary>Translates the model to the given language.</summary>
    public static T? Translate<T>(T model, string? trlAdLanguage) where T : class
    {
        var po = GetPO(model);
        if (po is null)
        {
            throw new AdempiereException("Not a PO object - " + model);
        }

        if (trlAdLanguage is null)
        {
            var ctx = GetCtx(model);
            trlAdLanguage = Env.GetAD_Language(ctx);
        }
        if (Env.IsBaseLanguage(trlAdLanguage, po.Get_TableName()))
        {
            // no need to translate because context language is same as base language
            trlAdLanguage = null;
        }

        const bool useOldValues = false;
        return Create<T>(po, useOldValues, trlAdLanguage);
    }

    // ---------------------------------------------------------------- invocation handler

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod is null || po is null)
        {
            throw new InvalidOperationException("POWrapper has no target method or PO");
        }
        var methodName = targetMethod.Name;
        if (methodName.StartsWith("set", StringComparison.Ordinal) && args is { Length: 1 })
        {
            var propertyName = methodName[3..];
            po.Set_ValueOfColumn(propertyName, args[0]);
            return null;
        }
        else if (methodName.StartsWith("get", StringComparison.Ordinal) && (args is null || args.Length == 0))
        {
            var propertyName = methodName[3..];
            object? value = null;
            var idx = po.GetColumnIndex(propertyName);
            if (idx >= 0)
            {
                value = po.Get_Value(propertyName);
            }
            if (value is not null)
            {
                return value;
            }
            //
            var returnType = targetMethod.ReturnType;
            if (returnType == typeof(int) || returnType == typeof(int?))
            {
                value = 0;
            }
            else if (returnType == typeof(decimal) || returnType == typeof(decimal?))
            {
                value = 0m;
            }
            else if (isModelInterface(returnType))
            {
                value = getReferencedObject(propertyName, targetMethod);
            }
            else if (typeof(PO).IsAssignableFrom(returnType))
            {
                throw new ArgumentException("Method not supported - " + methodName);
            }
            return value;
        }
        else if (methodName.StartsWith("is", StringComparison.Ordinal) && (args is null || args.Length == 0))
        {
            var propertyName = methodName[2..];
            var ii = po.GetColumnIndex(propertyName);
            if (ii >= 0)
            {
                return po.Get_Value(ii);
            }
            ii = po.GetColumnIndex("Is" + propertyName);
            if (ii >= 0)
            {
                return po.Get_Value(ii);
            }
            //
            throw new ArgumentException("Method not supported - " + methodName);
        }
        else
        {
            return invokeParent(targetMethod, args);
        }
    }

    // ---------------------------------------------------------------- PO access helpers

    /// <summary>Returns the underlying PO of a model, or <see langword="null"/>.</summary>
    public static PO? GetPO(object? model)
    {
        const bool checkOtherWrapper = true;
        return getPO(model, checkOtherWrapper);
    }

    /// <summary>
    /// Returns the underlying PO of a model. <paramref name="checkOtherWrapper"/> had a meaning only for the unported
    /// <c>GridTabWrapper</c> and is kept for signature compatibility.
    /// </summary>
    public static PO? GetPO(object? model, bool checkOtherWrapper)
    {
        return getPO(model, checkOtherWrapper);
    }

    /// <summary>Returns the underlying PO of a model, or <see langword="null"/>.</summary>
    /// <remarks>
    /// Java's <c>instanceof PO</c> and <c>Proxy.isProxyClass</c>/<c>Proxy.getInvocationHandler</c> checks are folded into
    /// the <see cref="PO"/> and <see cref="POWrapper"/> pattern matches; the <c>GridTabWrapper</c> branch is omitted (that
    /// class is not ported).
    /// </remarks>
    private static PO? getPO(object? model, bool checkOtherWrapper)
    {
        if (model is null)
        {
            return null;
        }

        if (model is PO po)
        {
            return po;
        }

        if (model is POWrapper wrapper)
        {
            return wrapper.getPO();
        }
        return null;
    }

    /// <summary>Returns the context of a model.</summary>
    public static IDictionary<string, object?> GetCtx(object? model)
    {
        return getCtx(model, false);
    }

    /// <summary>
    /// Returns the context of a model. When <paramref name="useClientOrgFromModel"/> is set, the returned context contains
    /// the model's <c>AD_Client_ID</c> and <c>AD_Org_ID</c> in its <c>#AD_Client_ID</c>/<c>#AD_Org_ID</c> entries.
    /// </summary>
    public static IDictionary<string, object?> GetCtx(object? model, bool useClientOrgFromModel)
    {
        return getCtx(model, useClientOrgFromModel);
    }

    private static IDictionary<string, object?> getCtx(object? model, bool useClientOrgFromModel)
    {
        var po = getPO(model, false);

        if (po is not null)
        {
            IDictionary<string, object?> poCtx;
            if (useClientOrgFromModel)
            {
                poCtx = new Dictionary<string, object?>(po.GetCtx()); // won't change the original.

                poCtx["#AD_Client_ID"] = po.GetAD_Client_ID();
                poCtx["#AD_Org_ID"] = po.GetAD_Org_ID();
            }
            else
            {
                poCtx = po.GetCtx();
            }
            return poCtx;
        }
        return Env.GetCtx();
    }

    /// <summary>Returns the transaction name of a model.</summary>
    public static string? GetTrxName(object? model)
    {
        var po = getPO(model, false);
        return po?.Get_TrxName();
    }

    /// <summary>Returns the table name of the given model interface.</summary>
    /// <exception cref="InterfaceWrapperHelper.MissingTableNameException">When the interface has no <c>Table_Name</c>.</exception>
    public static string getTableName(Type clazz)
    {
        return InterfaceWrapperHelper.GetTableName(clazz);
    }

    // ---------------------------------------------------------------- instance state helpers

    /// <summary>Returns the context of the wrapped PO.</summary>
    protected IDictionary<string, object?> getCtx()
    {
        return po is null ? Env.GetCtx() : po.GetCtx();
    }

    /// <summary>Returns the transaction name of the wrapped PO.</summary>
    protected string? getTrxName()
    {
        return po?.Get_TrxName();
    }

    /// <summary>Returns the column index of the named column on the wrapped PO.</summary>
    protected int getColumnIndex(string name)
    {
        return po?.GetColumnIndex(name) ?? -1;
    }

    /// <summary>
    /// Returns a column value as the requested type. <paramref name="returnType"/> is <see cref="bool"/> for the generated
    /// <c>is*</c> accessors; the other types return the stored value unchanged (Java's `"Y".equals(value)` conversion is
    /// reproduced for booleans).
    /// </summary>
    protected object? getValue(string columnName, int index, Type returnType)
    {
        if (po is null)
        {
            return null;
        }
        if (trlAdLanguage is not null && typeof(string) == returnType)
        {
            return po.Get_Translation(columnName, trlAdLanguage);
        }

        var value = useOldValues ? po.Get_ValueOld(index) : po.Get_Value(index);

        if (typeof(bool) == returnType)
        {
            if (value is null)
            {
                return false;
            }
            else
            {
                return value is bool boolean ? boolean : "Y".Equals(value);
            }
        }
        else
        {
            return value;
        }
    }

    /// <summary>Normalizes a zero/negative <c>*_ID</c> value (the Java helper returns <see langword="null"/> for it).</summary>
    protected static object? checkZeroIdValue(string columnName, object? value)
    {
        // TODO: check and refactor with see ModelClassGenerator.createColumnMethods

        if (value is not int)
        {
            return value;
        }

        if (!columnName.EndsWith("_ID", StringComparison.Ordinal))
        {
            return value;
        }

        var id = (int)value;
        if (id > 0)
        {
            return id;
        }

        var firstOK = 1;
        // check special column
        if (columnName.Equals("AD_Client_ID") || columnName.Equals("AD_Org_ID")
                || columnName.Equals("Record_ID") || columnName.Equals("C_DocType_ID")
                || columnName.Equals("Node_ID") || columnName.Equals("AD_Role_ID")
                || columnName.Equals("M_AttributeSet_ID") || columnName.Equals("M_AttributeSetInstance_ID"))
        {
            firstOK = 0;
        }

        if (id < firstOK)
        {
            return null;
        }

        return id;
    }

    /// <summary>Invokes the given method on the wrapped PO (Java's <c>method.invoke(po, args)</c>).</summary>
    protected object? invokeParent(MethodInfo method, object?[]? args)
    {
        if (po is null)
        {
            throw new InvalidOperationException("POWrapper has no PO");
        }
        var argumentTypes = args is null
            ? Type.EmptyTypes
            : args.Select(argument => argument?.GetType() ?? typeof(object)).ToArray();
        var target = po.GetType().GetMethod(method.Name, BindingFlags.Public | BindingFlags.Instance,
            binder: null, types: argumentTypes, modifiers: null);
        if (target is null)
        {
            throw new ArgumentException("Method not supported - " + method.Name);
        }
        return target.Invoke(po, args);
    }

    /// <summary>Returns the wrapped PO.</summary>
    public PO? getPO()
    {
        return po;
    }

    /// <summary>Returns the wrapped model interface.</summary>
    public Type? getInterfaceClass()
    {
        return interfaceClass;
    }

    /// <summary>
    /// Loads the object that is referenced by the given property. Example: <c>getReferencedObject("M_Product", method)</c>
    /// loads the <c>M_Product</c> record with the id given by the <c>M_Product_ID</c> property.
    /// </summary>
    private object? getReferencedObject(string propertyName, MethodInfo method)
    {
        if (po is null)
        {
            return null;
        }
        var i = po.GetColumnIndex(propertyName + "_ID");
        if (i < 0)
        {
            return null;
        }

        // Fetch Record_ID
        var record_id = po.Get_ValueAsInt(i);
        if (record_id <= 0)
        {
            return null;
        }

        // Fetch TableName from returning class
        var cl = method.ReturnType;
        string? tableName;
        try
        {
            var field = cl.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static);
            tableName = field?.GetValue(null) as string;
            if (tableName is null)
            {
                log.Severe("No Table_Name in " + cl);
                return null;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
            return null;
        }

        // Load Persistent Object
        var child = MTable.Get(po.GetCtx(), tableName)?.GetPO(record_id, po.Get_TrxName());
        return child;
    }

    /// <summary>Whether the given type is a model interface (i.e. declares a <c>Table_Name</c>).</summary>
    private static bool isModelInterface(Type cl)
    {
        try
        {
            var tableName = getTableName(cl);
            return tableName is not null;
        }
        catch (InterfaceWrapperHelper.MissingTableNameException)
        {
            return false;
        }
    }

    // ---------------------------------------------------------------- save / delete / refresh

    /// <summary>Saves the model.</summary>
    public static void Save(object? o)
    {
        if (o is null)
        {
            throw new ArgumentException("model is null");
        }

        var po = getPO(o, false);
        if (po is not null)
        {
            po.SaveEx();
        }
        else
        {
            throw new ArgumentException("Class is not supported - " + o.GetType());
        }
    }

    /// <summary>Deletes the model.</summary>
    public static void Delete(object? o)
    {
        if (o is null)
        {
            throw new ArgumentException("model is null");
        }

        var po = getPO(o, false);
        if (po is not null)
        {
            po.DeleteEx(false, null);
        }
        else
        {
            throw new ArgumentException("Class is not supported - " + o.GetType());
        }
    }

    /// <summary>Whether the model is handled by this wrapper.</summary>
    public static bool IsHandled(object? model)
    {
        return getPO(model, false) is not null; // checkOtherWrapper=false
    }

    /// <summary>Reloads the underlying PO in the same transaction as it was.</summary>
    public static void Refresh(object? model)
    {
        if (model is null)
        {
            throw new ArgumentException("model is null");
        }
        var po = getPO(model, false);
        if (po is null)
        {
            throw new ArgumentException("Class is not supported - " + model.GetType());
        }

        po.Load(po.Get_TrxName());
    }

    /// <summary>Reloads the underlying PO using the given transaction.</summary>
    public static void Refresh(object? model, string? trxName)
    {
        if (model is null)
        {
            throw new ArgumentException("model is null");
        }
        var po = getPO(model, false);
        if (po is null)
        {
            throw new ArgumentException("Class is not supported - " + model.GetType());
        }

        po.Load(trxName);
    }

    /// <summary>Whether the given column of the model is null.</summary>
    public static bool IsNull(object? model, string columnName)
    {
        var po = getPO(model, false);
        if (po is null)
        {
            return true;
        }

        var value = po.Get_Value(columnName);
        return value is null;
    }
}
