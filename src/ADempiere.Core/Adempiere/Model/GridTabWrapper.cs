using System.Linq;
using System.Reflection;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Wrap GridTab to ADempiere Bean Interface (i.e. generated interfaces). Usage example:
/// <code>
/// I_A_Asset_Disposed bean = GridTabWrapper.Create&lt;I_A_Asset_Disposed&gt;(mTab);
/// bean.DateAcct = dateDoc;
/// bean.A_Disposed_Date = dateDoc;
/// </code>
/// Line-for-line port of <c>org.adempiere.model.GridTabWrapper</c> (325 Java lines).
/// </summary>
/// <remarks>
/// <para><c>java.lang.reflect.InvocationHandler</c> + <c>Proxy.newProxyInstance</c> → <see cref="DispatchProxy"/>: the
/// class derives from it, <see cref="Create{T}"/> builds the proxy with
/// <c>DispatchProxy.Create&lt;T, GridTabWrapper&gt;()</c> and assigns the handler state on the returned proxy (the
/// generated proxy type derives from <see cref="GridTabWrapper"/>). The C# runtime requires the wrapped type to be an
/// <b>interface</b>, so Java's <c>create(Object, Class&lt;T&gt;)</c> becomes the generic <see cref="Create{T}"/> whose type
/// argument is that interface — the substitution already used by <see cref="POWrapper"/>.</para>
/// <para><c>Class&lt;?&gt;</c> → <see cref="Type"/>; <c>Proxy.isProxyClass</c> + <c>Proxy.getInvocationHandler</c> become the
/// <c>is GridTabWrapper</c> pattern match of <see cref="GetGridTab"/>, because the proxy instance *is* the
/// <see cref="GridTabWrapper"/> in the CLR model. <c>cl.getClassLoader()</c> has no counterpart and is not needed.</para>
/// <para><c>Method.invoke(m_gridTab, args)</c> (the fall-through branch) → reflection on the <see cref="GridTab"/> type:
/// the method with the same name and argument types is looked up on <c>gridTab.GetType()</c> and invoked; an unsupported
/// name throws <see cref="ArgumentException"/> like Java's <c>IllegalArgumentException</c>.</para>
/// <para><c>PO.class.isAssignableFrom(returnType)</c> → <c>typeof(PO).IsAssignableFrom(returnType)</c>; boxed
/// <c>Integer.valueOf(0)</c>/<c>BigDecimal.ZERO</c> → <c>0</c>/<c>0m</c>; the <c>Boolean</c>/<c>"Y".equals(value)</c>
/// conversion is kept as <c>value is bool</c>/<c>"Y".Equals(value)</c>.</para>
/// <para>Missing-access substitutions: Java's <c>POWrapper.checkZeroIdValue</c> is <c>protected</c> in the ported
/// <see cref="POWrapper"/>, and <see cref="GridTabWrapper"/> is not one of its subclasses, so the identical helper is
/// duplicated as <see cref="CheckZeroIdValue"/> with a note. Java's <c>isModelInterface</c> is duplicated the same way it
/// exists in both Java classes (it is <c>private</c> there as well).</para>
/// <para>Naming: the public static entry points follow the already-ported <see cref="POWrapper"/> convention
/// (<c>Create</c>/<c>GetGridTab</c>/<c>Refresh</c>/<c>IsHandled</c>/<c>Save</c>/<c>IsNull</c>), so a rebase of
/// <see cref="POWrapper"/>/<see cref="InterfaceWrapperHelper"/> can call the same names the Java code calls with the C#
/// casing. The invocation-handler members keep the Java names (<c>invoke</c> → <see cref="Invoke"/>,
/// <c>getGridTab</c> → <see cref="GetGridTab()"/>, <c>getCtx</c>/<c>getTrxName</c>, <c>getReferencedObject</c>,
/// <c>isModelInterface</c>).</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization). Java's <c>private final GridTab m_gridTab</c>
/// is not <c>readonly</c> here because <see cref="DispatchProxy.Create{T,TProxy}()"/> constructs the generated proxy
/// through its parameterless constructor and the handler state is assigned afterwards (the same shape as
/// <see cref="POWrapper"/>; Java's private constructor is replaced by that implicit constructor).</para>
/// <para>Callers that can now be rebased: the <c>GridTabWrapper.isHandled</c> branches of <see cref="POWrapper.GetPO"/>
/// / <see cref="InterfaceWrapperHelper"/> (they currently omit them, see their remarks), and the <c>GridTab</c> callout
/// paths of <c>MProcess</c>.</para>
/// </remarks>
public class GridTabWrapper : DispatchProxy
{
    private static readonly CLogger log = CLogger.GetCLogger(typeof(GridTabWrapper));

    /// <summary>Wraps the given model into the given model interface.</summary>
    /// <typeparam name="T">Model interface.</typeparam>
    /// <param name="model">A <see cref="GridTab"/> or a model already wrapped by this class.</param>
    /// <returns>The proxy, or <see langword="null"/> when <paramref name="model"/> is null.</returns>
    /// <exception cref="AdempiereException">The model cannot be wrapped, or the interface's table name does not match.</exception>
    public static T? Create<T>(object? model) where T : class
    {
        if (model is null)
        {
            return null;
        }

        GridTab? gridTab = null;
        if (model is GridTab tab)
        {
            gridTab = tab;
        }

        gridTab ??= GetGridTab(model);
        if (gridTab is null)
        {
            throw new AdempiereException("Cannot wrap " + model + " (class:" + model.GetType());
        }

        //
        // Check if given interface is compatible with gridTab, i.e.
        // * interface does not define a Table_Name field
        // * interface has a Table_Name static field, which is equal with gridTab's Table_Name
        var interfaceTableName = InterfaceWrapperHelper.GetTableNameOrNull(typeof(T));
        if (interfaceTableName is not null && !interfaceTableName.Equals(gridTab.GetTableName()))
        {
            throw new AdempiereException("Interface " + typeof(T) + " (tableName=" + interfaceTableName
                + ") is not compatible with " + gridTab + " (tableName=" + gridTab.GetTableName() + ")");
        }

        var result = DispatchProxy.Create<T, GridTabWrapper>();
        var wrapper = (GridTabWrapper)(object)result!;
        wrapper.m_gridTab = gridTab;
        return result;
    }

    /// <summary>
    /// Returns the <see cref="GridTab"/> or <see langword="null"/> if the model is not a <see cref="GridTab"/> and is not
    /// wrapping a <see cref="GridTab"/>.
    /// </summary>
    /// <param name="model">Model.</param>
    /// <returns>The grid tab, or <see langword="null"/>.</returns>
    public static GridTab? GetGridTab(object? model)
    {
        if (model is null)
        {
            return null;
        }

        if (model is GridTab tab)
        {
            return tab;
        }

        if (model is GridTabWrapper wrapper)
        {
            return wrapper.GetGridTab();
        }

        return null;
    }

    /// <summary>Refreshes the wrapped grid tab.</summary>
    /// <param name="model">Model.</param>
    public static void Refresh(object? model)
    {
        var gridTab = GetGridTab(model);
        if (gridTab is not null)
        {
            gridTab.DataRefresh();
        }
        else
        {
            log.Fine("Wrapped object is not a GridTab [SKIP]");
        }
    }

    private GridTab? m_gridTab;

    private bool failOnColumnNotFound = false;

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod is null)
        {
            throw new InvalidOperationException("GridTabWrapper has no target method");
        }

        var methodName = targetMethod.Name;
        if (methodName.StartsWith("set", StringComparison.Ordinal) && args is { Length: 1 })
        {
            var paramType = targetMethod.GetParameters()[0].ParameterType;

            string propertyName;
            object? value;
            if (IsModelInterface(paramType))
            {
                // Model setter - me00_03374
                propertyName = methodName[3..] + "_ID";
                value = InterfaceWrapperHelper.GetId(args[0]);
            }
            else
            {
                propertyName = methodName[3..];
                value = CheckZeroIdValue(propertyName, args[0]);
            }

            var errorMsg = m_gridTab!.SetValue(propertyName, value);

            if (!global::Compiere.Util.Util.IsEmpty(errorMsg))
            {
                var msg = "Attempt to set field " + propertyName
                          + " of grid tab " + m_gridTab
                          + " to value '" + value + " (original: " + args[0] + ")"
                          + "' returned an error message: " + errorMsg;
                if (failOnColumnNotFound)
                {
                    throw new AdempiereException(msg);
                }
                else
                {
                    log.Severe(msg);
                }
            }

            return null;
        }
        else if (methodName.StartsWith("get", StringComparison.Ordinal) && (args is null || args.Length == 0)
                 // metas: GridTab direct calls should be forwarded to GridTab directly
                 && !methodName.StartsWith("get_", StringComparison.Ordinal))
        {
            var propertyName = methodName[3..];
            var value = m_gridTab!.GetValue(propertyName);
            if (value is not null)
            {
                return value;
            }
            //
            if (targetMethod.ReturnType == typeof(int))
            {
                value = 0;
            }
            else if (targetMethod.ReturnType == typeof(decimal))
            {
                value = 0m;
            }
            else if (IsModelInterface(targetMethod.ReturnType))
            {
                value = GetReferencedObject(propertyName, targetMethod);
            }
            else if (typeof(PO).IsAssignableFrom(targetMethod.ReturnType))
            {
                throw new ArgumentException("Method not supported - " + methodName);
            }

            return value;
        }
        else if (methodName.StartsWith("is", StringComparison.Ordinal) && (args is null || args.Length == 0))
        {
            var propertyName = methodName[2..];
            var field = m_gridTab!.GetField(propertyName);
            if (field is not null)
            {
                var value = field.GetValue();
                return value is bool boolean ? boolean : "Y".Equals(value);
            }
            //
            field = m_gridTab!.GetField("Is" + propertyName);
            if (field is not null)
            {
                var value = field.GetValue();
                return value is bool boolean ? boolean : "Y".Equals(value);
            }
            //
            throw new ArgumentException("Method not supported - " + methodName);
        }
        else if (targetMethod.Name.Equals("get_TableName", StringComparison.Ordinal))
        {
            return m_gridTab!.Get_TableName();
        }
        else
        {
            return InvokeParent(targetMethod, args);
        }
    }

    /// <summary>Returns the wrapped grid tab.</summary>
    /// <returns>The grid tab.</returns>
    public GridTab? GetGridTab()
    {
        return m_gridTab;
    }

    /// <summary>Returns the context of the grid tab (Java <c>getCtx</c>).</summary>
    /// <returns>The global context.</returns>
    private static IDictionary<string, object?> getCtx()
    {
        return Env.GetCtx();
    }

    /// <summary>Returns the transaction name (Java always returns <see langword="null"/>).</summary>
    /// <returns>Always <see langword="null"/>.</returns>
    private static string? getTrxName()
    {
        return null;
    }

    /// <summary>
    /// Loads the object that is referenced by the given property. Example:
    /// <c>getReferencedObject("M_Product", method)</c> loads the <c>M_Product</c> record with the id given by the
    /// <c>M_Product_ID</c> property name.
    /// </summary>
    /// <param name="propertyName">Property name.</param>
    /// <param name="method">Accessor method.</param>
    /// <returns>The referenced persistent object, or <see langword="null"/>.</returns>
    private object? GetReferencedObject(string propertyName, MethodInfo method)
    {
        var idField = m_gridTab!.GetField(propertyName + "_ID");
        if (idField is null)
        {
            return null;
        }

        // Fetch Record_ID
        var recordIdValue = m_gridTab!.GetValue(idField);
        if (recordIdValue is not int record_id || record_id <= 0)
        {
            return null;
        }

        // Fetch TableName from returning class
        var cl = method.ReturnType;
        string? tableName;
        try
        {
            tableName = cl.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) as string;
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, e.Message, e);
            return null;
        }

        // Load Persistent Object
        var po = MTable.Get(getCtx(), tableName)?.GetPO(record_id, getTrxName());
        return po;
    }

    /// <summary>Whether the given type is a model interface (i.e. declares a <c>Table_Name</c>).</summary>
    /// <param name="cl">Type.</param>
    /// <returns><see langword="true"/> when the type declares <c>Table_Name</c>.</returns>
    private static bool IsModelInterface(Type cl)
    {
        try
        {
            var tableName = cl.GetField("Table_Name", BindingFlags.Public | BindingFlags.Static)
                ?.GetValue(null) as string;
            return tableName is not null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Whether the given model is handled by this wrapper.</summary>
    /// <param name="model">Model.</param>
    /// <returns><see langword="true"/> when the model wraps a grid tab.</returns>
    public static bool IsHandled(object? model)
    {
        return GetGridTab(model) is not null;
    }

    /// <summary>Saves the wrapped grid tab.</summary>
    /// <param name="model">Model.</param>
    /// <exception cref="AdempiereException">The save failed.</exception>
    public static void Save(object? model)
    {
        var gridTab = GetGridTab(model);

        // We save the GridTab because else, even if there is no change it will return false
        const bool manualCmd = false;
        var ok = gridTab!.DataSave(manualCmd);
        if (!ok)
        {
            throw new AdempiereException("Error saving " + model); // TODO: fetch the actual error message
        }
    }

    /// <summary>
    /// Check if given columnName's value is null.
    /// </summary>
    /// <param name="model">Model.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns><see langword="true"/> if columnName's value is null.</returns>
    public static bool IsNull(object? model, string columnName)
    {
        var gridTab = GetGridTab(model);
        if (gridTab is null)
        {
            return true;
        }

        var value = gridTab.GetValue(columnName);
        return value is null;
    }

    /// <summary>
    /// Normalizes a zero/negative <c>*_ID</c> value (the Java helper returns <see langword="null"/> for it).
    /// </summary>
    /// <remarks>Copy of <c>POWrapper.checkZeroIdValue</c>: that member is <c>protected</c> in the ported
    /// <see cref="POWrapper"/> and is not accessible from this class.</remarks>
    /// <param name="columnName">Column name.</param>
    /// <param name="value">Value.</param>
    /// <returns>The value, or <see langword="null"/> for a zero/negative id.</returns>
    private static object? CheckZeroIdValue(string columnName, object? value)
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

    /// <summary>Invokes the given method on the wrapped grid tab (Java's <c>method.invoke(m_gridTab, args)</c>).</summary>
    /// <param name="method">Method.</param>
    /// <param name="args">Arguments.</param>
    /// <returns>The invocation result.</returns>
    private object? InvokeParent(MethodInfo method, object?[]? args)
    {
        if (m_gridTab is null)
        {
            throw new InvalidOperationException("GridTabWrapper has no GridTab");
        }

        var argumentTypes = args is null
            ? Type.EmptyTypes
            : args.Select(argument => argument?.GetType() ?? typeof(object)).ToArray();
        var target = m_gridTab.GetType().GetMethod(method.Name, BindingFlags.Public | BindingFlags.Instance,
            binder: null, types: argumentTypes, modifiers: null);
        if (target is null)
        {
            throw new ArgumentException("Method not supported - " + method.Name);
        }

        return target.Invoke(m_gridTab, args);
    }
}
