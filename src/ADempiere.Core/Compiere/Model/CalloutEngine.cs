using System.Reflection;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Callout Engine — the base class of every <c>AD_Column.Callout</c> implementation.
/// Line-for-line port of <c>org.compiere.model.CalloutEngine</c> (285 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Ported members</b> (Java line ranges): <c>NO_ERROR</c> (41), constructor (46), <c>log</c> (52),
/// <c>m_mTab</c>/<c>m_mField</c> (53-54), <c>start</c> (73-129), <c>convert</c> (139-169), <c>getMethod</c> (176-185),
/// <c>isCalloutActive</c> (198-202), <c>setCalloutActive</c> (212-215), <c>dateAcct</c> (227-235), <c>rate</c>
/// (247-265), <c>getGridTab</c> (271-274), <c>getGridField</c> (280-283). No Java member is omitted and none is
/// invented.</para>
/// <para><b>Base type</b>: Java declares <c>implements Callout</c>. The <c>org.compiere.model.Callout</c> interface is
/// ported (<c>Compiere/Model/Callout.cs</c>), so this class implements <see cref="Callout"/> and its
/// <see cref="Start"/>/<see cref="Convert"/> satisfy that interface exactly (<see cref="Start"/> returns
/// <see cref="string"/>, <see cref="Convert"/> returns <see cref="string"/>?). <see cref="Start"/> also carries exactly
/// the signature that the integrated <c>GridTab.InvokeCallout</c> looks up —
/// <c>(IDictionary&lt;string,object?&gt;, string, int, GridTab, GridField, object?, object?)</c> — because
/// <c>GridTab.ProcessCallout</c> still dispatches callouts by reflection (it predates the interface in this port);
/// derived callouts therefore work both through <see cref="Callout"/> and through the reflective dispatch.</para>
/// <para><b>Method names</b>: Java members are lowerCamelCase (<c>start</c>, <c>convert</c>, <c>dateAcct</c>,
/// <c>rate</c>) while ported members are PascalCase. <see cref="GetMethod"/> keeps Java's
/// <c>getClass().getMethods()</c> lookup (public, including inherited) and, because <c>AD_Column.Callout</c> names the
/// Java method (<c>org.compiere.model.CalloutOrder.docType</c>), also tries the PascalCase form of the requested name.
/// This is the same dispatch rule the previously ported callouts implement privately.</para>
/// <para><b>Logger</b>: Java's <c>protected CLogger log = CLogger.getCLogger(getClass())</c> is an instance field
/// initialised from the runtime class, so each callout logs under its own name. The C# field initializer cannot call the
/// instance member <c>GetType()</c>, so the identical assignment is made in the constructor:
/// <c>Log = CLogger.GetCLogger(GetType())</c> — <see cref="CLogger"/> caches one logger per name, so this stays a
/// per-callout logger exactly as in Java. The field is named <c>Log</c> per the port's naming rule.</para>
/// <para><b>Java-revision note (do not invent helpers)</b>: the task brief listed <c>convertToInteger</c>,
/// <c>convertToString</c>, <c>getCtx</c> and <c>startContext</c> as expected members. None of them exists in this
/// 285-line revision of <c>CalloutEngine.java</c> (they belong to a newer ADempiere revision of the class), so they are
/// not ported here. The complete member list of the source is the one enumerated above.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?.</description></item>
/// <item><description><c>java.lang.reflect.Method</c> → <see cref="MethodInfo"/>; <c>getClass().getMethods()</c> →
/// <see cref="Type.GetMethods(BindingFlags)"/> with <see cref="BindingFlags.Public"/> |
/// <see cref="BindingFlags.Instance"/>; <c>method.getParameterTypes().length</c> →
/// <see cref="MethodBase.GetParameters"/> length; <c>method.invoke(this, args)</c> →
/// <see cref="MethodBase.Invoke(object, object?[])"/>.</description></item>
/// <item><description><c>IllegalArgumentException</c> → <see cref="ArgumentException"/> (the port's house rule for
/// Java's unchecked argument exception).</description></item>
/// <item><description><c>java.lang.reflect.InvocationTargetException.getCause()</c> →
/// <see cref="Exception.InnerException"/>; Java's <c>getLocalizedMessage()</c>/<c>toString()</c> fallback →
/// <see cref="Exception.Message"/> (the same substitution the ported callouts document).</description></item>
/// <item><description><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>printStackTrace(System.err)</c> in
/// <c>convert</c> → the preceding <see cref="CLogger"/> severe log, which writes the exception (stack trace included),
/// because the port has no separate stderr stack-trace channel.</description></item>
/// <item><description><c>Timestamp</c> → <see cref="DateTime"/> and <c>value instanceof Timestamp</c> →
/// <c>value is DateTime</c> in <see cref="DateAcct"/>.</description></item>
/// <item><description><c>BigDecimal</c> → <see cref="decimal"/>; <c>Env.ZERO</c> → <c>0m</c> (the ported
/// <see cref="Env"/> declares no <c>ZERO</c>); <c>new BigDecimal(1.0)</c> → <c>1m</c>;
/// <c>MathContext.DECIMAL128</c> division → <see cref="decimal"/> division (28-29 significant digits instead of Java's
/// 34, the same substitution the ported <c>CalloutPaySelection</c> documents); Java's
/// <c>rate1.doubleValue() != 0.0</c> guard → <c>rate1 != 0m</c>.</description></item>
/// <item><description><c>setCalloutActive</c> was already a deprecated no-op in Java (body <c>;</c>); the port keeps the
/// member with the same empty body so the not-yet-ported legacy callouts that call it can be rebased unchanged.</description></item>
/// </list>
/// <para><b>Existing callouts that can be rebased later (not modified by this port)</b>: <c>CalloutOrder</c>,
/// <c>CalloutInvoice</c> (written in <c>Stage5</c>), <c>CalloutInOut</c> (<c>Stage6</c>),
/// <c>CalloutPaySelection</c> and <c>CalloutPayment</c> (<c>Stage7</c>) and <c>CalloutInvoiceBatch</c> (<c>Stage9</c>)
/// — all now flattened into <c>Compiere/Model</c> — were written before this base class existed. Each of them privately
/// duplicates <c>Start</c>, <c>GetMethod</c>+<c>Capitalize</c>, <c>IsCalloutActive</c> and a static <c>Log</c>. Once they
/// derive from <see cref="CalloutEngine"/> those private copies can be deleted: they inherit <see cref="Start"/>,
/// <see cref="IsCalloutActive"/>, <see cref="GetMethod"/> dispatch and the protected <see cref="Log"/> field unchanged
/// (the only required edit is dropping the private <c>Log</c> field, whose name would hide the inherited one), and they
/// then also implement the ported <see cref="Callout"/> interface.</para>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Stage20</c> and then flattened by the
/// workspace's stage integration into <c>Compiere/Model</c> (its final namespace folder), so this file is now part of the
/// compiled <c>ADempiere.Core</c> project.</para>
/// </remarks>
public class CalloutEngine : Callout
{
    /// <summary>No error return value. Use this when returning from a callout without error
    /// (Java <c>NO_ERROR</c>).</summary>
    public const string NO_ERROR = "";

    /// <summary>
    /// Logger (Java <c>protected CLogger log</c>). Assigned in the constructor from the runtime class, mirroring
    /// Java's <c>CLogger.getCLogger(getClass())</c> field initializer.
    /// </summary>
    protected readonly CLogger Log;

    /// <summary>The tab being processed (Java <c>private GridTab m_mTab</c>).</summary>
    private GridTab? m_mTab;

    /// <summary>The field being processed (Java <c>private GridField m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Constructor (Java <c>CalloutEngine()</c>). Reproduces the Java field initializer
    /// <c>log = CLogger.getCLogger(getClass())</c>: <see cref="object.GetType"/> is the concrete callout class, so
    /// every derived callout gets the logger named after itself.
    /// </summary>
    public CalloutEngine()
    {
        Log = CLogger.GetCLogger(GetType());
    }

    /// <summary>
    /// Start Callout (Java <c>CalloutEngine.start</c>, which implements <c>Callout.start</c>).
    /// <para>Callouts are used for cross field validation and setting values in other fields; when they return a
    /// non-empty (error message) string, an exception is raised. When invoked, the Tab model already has the new
    /// value.</para>
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="methodName">Method name, as listed in the callout definition.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <exception cref="ArgumentException">No method name, or the method does not exist / has a wrong argument
    /// count.</exception>
    public string Start(IDictionary<string, object?> ctx, string? methodName, int windowNo,
        GridTab mTab, GridField mField, object? value, object? oldValue)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        m_mTab = mTab;
        m_mField = mField;

        //
        var retValue = "";
        var msg = new StringBuilder(methodName).Append(" - ")
            .Append(mField.GetColumnName())
            .Append('=').Append(value)
            .Append(" (old=").Append(oldValue)
            .Append(") {active=").Append(IsCalloutActive()).Append('}');
        if (!IsCalloutActive())
        {
            Log.Info(msg.ToString());
        }

        //	Find Method
        var method = GetMethod(methodName);
        if (method is null)
        {
            throw new ArgumentException("Method not found: " + methodName);
        }

        var argLength = method.GetParameters().Length;
        if (argLength is not (5 or 6))
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        //	Call Method
        try
        {
            object?[] args = argLength == 6
                ? [ctx, windowNo, mTab, mField, value, oldValue]
                : [ctx, windowNo, mTab, mField, value];
            //	Java returns null when the callout method returns null; the ported Callout interface declares a
            //	non-null string and empty is the "no error" value, so a null return is coerced to "" (Java's
            //	GridTab.ProcessCallout treats both identically: Util.isEmpty(retValue)).
            retValue = (string?)method.Invoke(this, args) ?? "";
        }
        catch (Exception e)
        {
            var ex = e.InnerException ?? e; //	Java: InvocationTargetException.getCause()
            Log.Log(LogLevel.Severe, "start: " + methodName, ex);
            //	Java: retValue = ex.getLocalizedMessage(); if (retValue == null) retValue = ex.toString();
            retValue = ex.Message ?? ex.ToString();
        }
        finally
        {
            m_mTab = null;
            m_mField = null;
        }

        return retValue;
    }

    /// <summary>
    /// Conversion Rules — convert a String through the single-argument method <paramref name="methodName"/>
    /// (Java <c>CalloutEngine.convert</c>).
    /// </summary>
    /// <param name="methodName">Method name.</param>
    /// <param name="value">The value.</param>
    /// <returns>Converted string, or <see langword="null"/> when no method was found / the invocation failed.</returns>
    /// <exception cref="ArgumentException">No method name, the method does not exist, or it has not exactly one
    /// argument.</exception>
    public string? Convert(string methodName, string value)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        //
        string? retValue = null;
        Log.Info(methodName + " - " + value);
        //
        //	Find Method
        var method = GetMethod(methodName);
        if (method is null)
        {
            throw new ArgumentException("Method not found: " + methodName);
        }

        var argLength = method.GetParameters().Length;
        if (argLength != 1)
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        //	Call Method
        try
        {
            retValue = (string?)method.Invoke(this, [value]);
        }
        catch (Exception e)
        {
            //	Java: log.log(Level.SEVERE, "convert: " + methodName, e); e.printStackTrace(System.err);
            //	The port has no separate stderr channel; the CLogger writes the exception (stack trace included).
            Log.Log(LogLevel.Severe, "convert: " + methodName, e);
        }

        return retValue;
    }

    /// <summary>
    /// Get Method (Java <c>CalloutEngine.getMethod</c>): the public instance method named
    /// <paramref name="methodName"/>, or its PascalCase form (the port's member casing).
    /// </summary>
    /// <param name="methodName">Java (lowerCamelCase) method name.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private MethodInfo? GetMethod(string methodName)
    {
        //	Java: getClass().getMethods() — public methods of the runtime class, inherited ones included.
        //	Java resolution follows the override chain, so a declaration on the runtime type wins over the base one;
        //	C# reflection returns them unordered, so prefer the most derived declaration explicitly (otherwise a
        //	callout such as CalloutGLJournal.Rate would dispatch to the inherited CalloutEngine.Rate).
        foreach (var candidate in new[] { methodName, Capitalize(methodName) })
        {
            var matches = GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(method => method.Name == candidate)
                .OrderByDescending(method => InheritanceDepth(method.DeclaringType))
                .ToArray();
            if (matches.Length > 0)
            {
                return matches[0];
            }
        }

        return null;
    }

    /// <summary>Number of classes between the given type and <see cref="object"/> (most derived wins).</summary>
    /// <param name="type">Declaring type.</param>
    /// <returns>Depth; 0 for null.</returns>
    private static int InheritanceDepth(Type? type)
    {
        var depth = 0;
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            depth++;
        }

        return depth;
    }

    /// <summary>Capitalizes the first character (Java lowerCamelCase → port PascalCase).</summary>
    /// <param name="name">Name.</param>
    /// <returns>The PascalCase name.</returns>
    private static string Capitalize(string name)
        => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary>
    /// Is the current callout being called in the middle of another callout doing her works
    /// (Java <c>CalloutEngine.isCalloutActive</c>). A callout can use <c>GridTab.GetActiveCallouts()</c> to find out
    /// for which field the running callout was started.
    /// </summary>
    /// <returns><see langword="true"/> if active.</returns>
    protected bool IsCalloutActive()
        //	greater than 1 instead of 0 to discount this callout instance
        => m_mTab is not null && m_mTab.GetActiveCallouts().Length > 1;

    /// <summary>
    /// Set Callout (in)active (Java <c>CalloutEngine.setCalloutActive</c>).
    /// Deprecated in Java as well: the implementation is not thread safe and fragile — it breaks other callouts if a
    /// developer forgets to call <c>setCalloutActive(false)</c> after <c>setCalloutActive(true)</c>.
    /// </summary>
    /// <param name="active">Active.</param>
    protected static void SetCalloutActive(bool active)
    {
        //	Java body is ";" — deliberately empty.
    }

    /// <summary>
    /// Set Account Date Value (Java <c>org.compiere.model.CalloutEngine.dateAcct</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see cref="NO_ERROR"/> or error message.</returns>
    public string DateAcct(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive()) //	assuming it is resetting value
        {
            return NO_ERROR;
        }

        if (value is not DateTime)
        {
            return NO_ERROR;
        }

        mTab.SetValue("DateAcct", value);
        return NO_ERROR;
    }

    /// <summary>
    /// Rate — set Multiply Rate from Divide Rate and vice versa
    /// (Java <c>org.compiere.model.CalloutEngine.rate</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns><see cref="NO_ERROR"/> or error message.</returns>
    public string Rate(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        if (IsCalloutActive() || value is null) //	assuming it is Conversion_Rate
        {
            return NO_ERROR;
        }

        var rate1 = (decimal)value;
        var rate2 = 0m;
        const decimal one = 1m;

        if (rate1 != 0m) //	no divide by zero
        {
            rate2 = one / rate1; //	Java: one.divide(rate1, MathContext.DECIMAL128)
        }

        //
        if (mField.GetColumnName() == "MultiplyRate")
        {
            mTab.SetValue("DivideRate", rate2);
        }
        else
        {
            mTab.SetValue("MultiplyRate", rate2);
        }

        Log.Info(mField.GetColumnName() + "=" + rate1 + " => " + rate2);
        return NO_ERROR;
    }

    /// <summary>Gets the tab of the running callout (Java <c>CalloutEngine.getGridTab</c>).</summary>
    /// <returns>The grid tab, or <see langword="null"/> outside <see cref="Start"/>.</returns>
    public GridTab? GetGridTab() => m_mTab;

    /// <summary>Gets the field of the running callout (Java <c>CalloutEngine.getGridField</c>).</summary>
    /// <returns>The grid field, or <see langword="null"/> outside <see cref="Start"/>.</returns>
    public GridField? GetGridField() => m_mField;
}
