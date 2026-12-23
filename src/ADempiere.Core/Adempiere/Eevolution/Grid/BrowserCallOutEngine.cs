using System.Reflection;
using System.Text;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// Browser CallOut Engine — the base class of every Smart Browser callout.
/// Port of <c>org.eevolution.grid.BrowserCallOutEngine</c> (146 Java lines); Java package <c>org.eevolution.grid</c> →
/// C# namespace <c>Adempiere.Eevolution.Grid</c>, extending the ported <see cref="CalloutEngine"/> and implementing the
/// ported <see cref="BrowserCallOut"/> interface.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// its eventual home is <c>Adempiere\Eevolution\Grid\BrowserCallOutEngine.cs</c>.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>m_mRow</c>/<c>m_mField</c> (38, 40), <c>getBrowserRow</c> (47-49),
/// <c>getGridField</c> (55-57), <c>start</c> (76-128), <c>getMethod</c> (135-144). <b>Omitted</b>: the
/// <c>protected CLogger log = CLogger.getCLogger(getClass())</c> field (37). Java shadows the inherited
/// <c>CalloutEngine.log</c> with an identically initialised logger; the ported <see cref="CalloutEngine"/> already
/// creates its protected <see cref="CalloutEngine.Log"/> field from <see cref="object.GetType"/> in its constructor, so a
/// second field would be the same logger for the same class and is omitted under the house rule against unused
/// members. The <c>@Override</c> annotation on <c>start</c> (59) is a Java documentation artefact: the nine-argument
/// <c>start</c> is an overload of, not an override of, <c>CalloutEngine.start</c> — in both languages.</para>
/// <para><b>Dispatch contract (the reason this class exists).</b> Java's <c>start</c> receives the callout definition
/// (<c>Class.method</c>) split by the browser, resolves the method by reflection and invokes it with the eight browser
/// arguments <c>(ctx, WindowNo, row, field, value, oldValue, currentRow, currentColumn)</c>; a non-empty return is the
/// error message the browse grid displays. The port keeps that contract exactly, including the checks Java performs:
/// an empty method name, a missing method and a wrong argument count raise <see cref="ArgumentException"/> (Java's
/// <c>IllegalArgumentException</c> before the reflective call) while a failure <i>inside</i> the callout is logged and
/// returned as its message (Java unwraps the invocation exception).</para>
/// <para><b>Method lookup.</b> Java compares the configured method name against <c>getClass().getMethods()</c> (public,
/// inherited included) and requires exactly eight parameters. Because ported members are PascalCase while the callout
/// definitions keep the Java names (e.g. <c>BrowserCalloutCreateFrom.quantity</c>), <see cref="GetMethod"/> tries the
/// name as given and then its PascalCase form — the identical rule the ported
/// <see cref="CalloutEngine.GetMethod"/> uses for tab callouts. Reflection order is not defined in Java either; the
/// port returns the first name match, exactly as Java does, and only then checks the argument count. As in Java, a
/// derived class's public methods are visible to the lookup but the declared target methods are private to their
/// callout class.</para>
/// <para><b>Logger and callout-active state.</b> <c>log.info(...)</c> and <c>log.log(SEVERE, ...)</c> use the inherited
/// <see cref="CalloutEngine.Log"/>. <c>isCalloutActive()</c> is inherited unchanged: it consults the <c>GridTab</c> the
/// base engine tracks, and because a browser callout never goes through <c>CalloutEngine.Start(GridTab, ...)</c> that
/// tab is <see langword="null"/> and the inherited test answers <see langword="false"/> — the same condition Java
/// evaluates for the same reason (its <c>m_mTab</c> is also unset here).</para>
/// <para><b>Base-type surface and the <c>new</c> member.</b> Java's <c>getGridField()</c> overrides
/// <c>CalloutEngine.getGridField()</c> (public in both classes) so that a browser callout exposes the browser field,
/// not the tab field. The ported base member is public and non-virtual, so <see cref="GetGridField"/> is declared with
/// <see langword="new"/>: it hides, rather than overrides, the inherited accessor. Nothing in the base class calls its
/// own <c>GetGridField()</c> (only <c>Start(GridTab, ...)</c> assigns the private base field), so the substitution is
/// behaviourally identical to Java's override. <see cref="GetBrowserRow"/> has no base counterpart.</para>
/// <para><b>Documented substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Object</c> → <see cref="object"/>?; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.lang.reflect.Method</c> → <see cref="MethodInfo"/>;
/// <c>getClass().getMethods()</c> → <see cref="Type.GetMethods(BindingFlags)"/>; <c>method.invoke(this, args)</c> →
/// <see cref="MethodBase.Invoke(object, object?[])"/>; <c>InvocationTargetException.getCause()</c> →
/// <see cref="Exception.InnerException"/>; <c>getLocalizedMessage()</c>/<c>toString()</c> →
/// <see cref="Exception.Message"/>/<see cref="Exception.ToString"/> (a null callout return is coerced to <c>""</c> as
/// the ported <see cref="CalloutEngine.Start"/> already does, Java's <c>GridTab</c>/browser loop treating both the
/// same); <c>java.util.logging.Level</c> → <see cref="LogLevel"/>.</para>
/// <para><b>Rebase opportunities</b> (nothing outside this folder is modified):</para>
/// <list type="bullet">
/// <item><see cref="BrowserRow"/> can cast its resolved callout instance to <see cref="BrowserCallOut"/> and call
/// <see cref="Start"/> instead of reflecting on <c>Start</c>/<c>start</c> — the ported <see cref="BrowserRow"/>
/// documents that workaround and the signatures match exactly.</item>
/// <item>The ported <c>BrowserCallOutExample</c> documents that it cannot declare the missing base class; it can now be
/// rebased onto <see cref="BrowserCallOutEngine"/> (one base-type token) and becomes invokable through this engine.</item>
/// <item><see cref="BrowserCalloutCreateFrom"/> already derives from this engine, reproducing Java's process-callout
/// pattern (a browser callout with a <c>quantity</c> method).</item>
/// </list>
/// </remarks>
public class BrowserCallOutEngine : CalloutEngine, BrowserCallOut
{
    /// <summary>The browser row of the running callout (Java <c>m_mRow</c>).</summary>
    private BrowserRow? m_mRow;

    /// <summary>The field of the running callout (Java <c>m_mField</c>).</summary>
    private GridField? m_mField;

    /// <summary>
    /// Returns the browser row of the running callout (Java <c>getBrowserRow</c>).
    /// </summary>
    /// <returns>The row, or <see langword="null"/> outside <see cref="Start"/>.</returns>
    public BrowserRow? GetBrowserRow() => m_mRow;

    /// <summary>
    /// Returns the field of the running callout (Java <c>getGridField</c>). Java overrides
    /// <c>CalloutEngine.getGridField</c>; the ported base accessor is non-virtual, so this accessor hides it (see the
    /// type remarks).
    /// </summary>
    /// <returns>The field, or <see langword="null"/> outside <see cref="Start"/>.</returns>
    public new GridField? GetGridField() => m_mField;

    /// <summary>
    /// Start BrowserCallOut (Java <c>BrowserCallOutEngine.start</c>): resolve the callout method named
    /// <paramref name="methodName"/> and invoke it with the eight browser arguments.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="methodName">Method name from the callout definition (<c>Class.method</c> tail).</param>
    /// <param name="WindowNo">Current window number.</param>
    /// <param name="mRow">Browser row.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="currentRow">Current row index.</param>
    /// <param name="currentColumn">Current column index.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    /// <exception cref="ArgumentException">No method name, the method does not exist, or it does not take exactly eight
    /// arguments.</exception>
    public string Start(IDictionary<string, object?> ctx, string? methodName, int WindowNo,
        BrowserRow mRow, GridField mField, object? value, object? oldValue, int currentRow, int currentColumn)
    {
        if (string.IsNullOrEmpty(methodName))
        {
            throw new ArgumentException("No Method Name");
        }

        m_mRow = mRow;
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
        if (argLength is not 8)
        {
            throw new ArgumentException("Method " + methodName + " has invalid no of arguments: " + argLength);
        }

        //	Call Method
        try
        {
            //	Java builds the argument array only inside `if (argLength == 8)`; the check above makes that guard
            //	always true, so the array is built unconditionally here.
            object?[] args =
                [ctx, WindowNo, mRow, mField, value, oldValue, currentRow, currentColumn];
            retValue = (string?)method.Invoke(this, args) ?? "";
        }
        catch (Exception e)
        {
            var ex = e.InnerException ?? e;	//	Java: InvocationTargetException.getCause()
            Log.Log(LogLevel.Severe, "start: " + methodName, ex);
            //	Java: retValue = ex.getLocalizedMessage(); if (retValue == null) retValue = ex.toString();
            retValue = ex.Message ?? ex.ToString();
        }
        finally
        {
            m_mRow = null;
            m_mField = null;
        }

        return retValue;
    } //	start

    /// <summary>
    /// Returns the public instance method with the given name (Java <c>getMethod</c>), trying the Java (lowerCamelCase)
    /// name first and its PascalCase form second.
    /// </summary>
    /// <param name="methodName">Method name from the callout definition.</param>
    /// <returns>The method, or <see langword="null"/>.</returns>
    private MethodInfo? GetMethod(string methodName)
    {
        //	Java: getClass().getMethods() — public methods of the runtime class, inherited ones included.
        var allMethods = GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);
        foreach (var candidate in new[] { methodName, Capitalize(methodName) })
        {
            foreach (var method in allMethods)
            {
                if (candidate == method.Name)
                {
                    return method;
                }
            }
        }

        return null;
    } //	getMethod

    /// <summary>Capitalizes the first character (Java lowerCamelCase → port PascalCase).</summary>
    /// <param name="name">Name.</param>
    /// <returns>The PascalCase name.</returns>
    private static string Capitalize(string name)
        => name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
}
