using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Script Model.
/// Line-for-line port of <c>org.compiere.model.Scriptlet</c> (444 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented gap — BeanShell.</b> Java evaluates the script with an embedded BeanShell interpreter
/// (<c>bsh.Interpreter</c>) and validates it with <c>bsh.Parser</c>. There is no BeanShell for .NET and this port
/// references no third-party scripting engine (Npgsql only), so the script cannot be evaluated:
/// <see cref="Execute"/> reproduces Java's own failure path (the exception is logged and returned, the result and
/// description stay <see langword="null"/>) and <c>validate()</c> — which only wraps <c>bsh.Parser</c> — is omitted
/// rather than stubbed, per the repository rule that members needing an absent dependency are not stubbed. Everything
/// that does not need the interpreter is ported unchanged: the variable/script contract, both constructors, the whole
/// <c>setEnvironment</c> family (including the key filter and the <c>"Y"</c>/<c>"N"</c>, timestamp and numeric
/// conversions), <c>convertKey</c>, the getters and <see cref="ToString"/>.</para>
/// <para><b>Java -&gt; C# substitutions</b>: <c>java.util.Properties</c> and <c>java.util.HashMap&lt;String,Object&gt;</c>
/// -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>? (the two Java container
/// types collapse into one, which is why the C# <c>setEnvironment</c> overloads differ only by arity);
/// <c>java.util.Enumeration</c> -&gt; <see cref="IDictionary{TKey,TValue}.Keys"/>;
/// <c>Integer.valueOf</c>/<c>Double.valueOf</c> -&gt; <see cref="int.TryParse(string?, NumberStyles,
/// IFormatProvider?, out int)"/> / <see cref="double.TryParse(string?, NumberStyles, IFormatProvider?, out double)"/>
/// with the invariant culture and the same <c>NumberStyles</c> subsets Java accepts; <c>Timestamp.valueOf</c> -&gt;
/// an exact parse of Java's <c>yyyy-MM-dd HH:mm:ss[.fff…]</c> forms (a stricter, documented substitute: Java requires
/// the time part, so a date-only value still falls through to the numeric/text branches as it does in Java);
/// <c>EvalError</c> -&gt; <see cref="Exception"/>.</para>
/// <para>The fields are initialized to the value the constructors always install (<see cref="VARIABLE"/>, <c>""</c>,
/// an empty map) so the C# fields can stay non-nullable; Java leaves them <see langword="null"/> until the
/// constructors run, and every constructor runs <c>setVariable</c>/<c>setScript</c>/<c>setEnvironment</c>.</para>
/// <para>Omitted Java members: <c>validate()</c> (needs <c>bsh.Parser</c>, see above),
/// <c>loadEnvironment(bsh.Interpreter)</c> (needs <c>bsh.Interpreter</c>; it can only feed the missing interpreter)
/// and <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class Scriptlet
{
    /// <summary>Default Result Variable Name.</summary>
    public const string VARIABLE = "result";

    /// <summary>Default Description Variable Name.</summary>
    public const string DESCRIPTION_VARIABLE = "description";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Scriptlet));

    /// <summary>Exact parses accepted for Java's <c>Timestamp.valueOf</c> (which requires the time part).</summary>
    private static readonly string[] TimestampFormats =
    [
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm:ss.FFFFFFF"
    ];

    private int m_windowNo;

    /// <summary>Variable.</summary>
    private string m_variable = VARIABLE;

    /// <summary>Script.</summary>
    private string m_script = "";

    /// <summary>Context.</summary>
    private IDictionary<string, object?> m_ctx = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>Result.</summary>
    private object? m_result;

    /// <summary>Description.</summary>
    private object? m_description;

    /// <summary>
    /// Run Script.
    /// </summary>
    /// <param name="variable">Variable.</param>
    /// <param name="script">Script.</param>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Included window variables.</param>
    /// <returns>Result.</returns>
    /// <remarks>Java's package-private static helper; <c>internal</c> is the C# equivalent scope.</remarks>
    internal static object? Run(string? variable, string? script, IDictionary<string, object?>? ctx, int windowNo)
    {
        var scr = new Scriptlet(variable, script, ctx, windowNo);
        scr.Execute();
        return scr.GetResult(false);
    } //  run

    /// <summary>
    /// Constructor.
    /// </summary>
    public Scriptlet()
        : this(VARIABLE, "", Env.GetCtx(), 0)
    {
    } //  Scriptlet

    /// <summary>
    /// Full Constructor.
    /// </summary>
    /// <param name="variable">Variable name.</param>
    /// <param name="script">The script.</param>
    /// <param name="prop">Environment.</param>
    /// <param name="windowNo">Included window variables.</param>
    public Scriptlet(string? variable, string? script, IDictionary<string, object?>? prop, int windowNo)
    {
        m_windowNo = windowNo;
        SetVariable(variable);
        SetScript(script);
        SetEnvironment(prop, windowNo);
    } //  Scriptlet

    /// <summary>
    /// Full Constructor.
    /// </summary>
    /// <param name="variable">Variable name.</param>
    /// <param name="script">The script.</param>
    /// <param name="ctx">Environment.</param>
    public Scriptlet(string? variable, string? script, IDictionary<string, object?>? ctx)
    {
        SetVariable(variable);
        SetScript(script);
        SetEnvironment(ctx);
    } //  Scriptlet

    /// <summary>
    /// Execute Script.
    /// Loads environment and saves result.
    /// </summary>
    /// <returns><see langword="null"/> or Exception.</returns>
    public Exception? Execute()
    {
        m_result = null;
        m_description = null;
        if (string.IsNullOrEmpty(m_variable) || string.IsNullOrEmpty(m_script))
        {
            var e = new ArgumentException("No variable/script");
            Log.Warning(e.ToString());
            return e;
        }

        Log.Config(m_script);

        //  GAP: Java instantiates bsh.Interpreter, loads the environment into it, evaluates the script and reads the
        //  result/description variables back. BeanShell does not exist for .NET and cannot be evaluated here, so
        //  Java's exception path is reproduced (see the type remarks).
        var gap = new NotSupportedException("BeanShell interpreter is not available in this port - script not evaluated");
        Log.Warning(gap.ToString());
        return gap;
    } //  execute

    /// <summary>
    /// Get Variable.
    /// </summary>
    /// <returns>Variable.</returns>
    public string GetVariable()
    {
        return m_variable;
    } //  getVariable

    /// <summary>
    /// Set Variable.
    /// </summary>
    /// <param name="variable">If null set to <see cref="VARIABLE"/>.</param>
    public void SetVariable(string? variable)
    {
        if (string.IsNullOrEmpty(variable))
        {
            m_variable = VARIABLE;
        }
        else
        {
            m_variable = variable;
        }
    }

    /// <summary>
    /// Set Script.
    /// </summary>
    /// <param name="script">Script.</param>
    public void SetScript(string? script)
    {
        if (script is null)
        {
            m_script = "";
        }
        else
        {
            m_script = script;
        }
    } //  setScript

    /// <summary>
    /// Get Script.
    /// </summary>
    /// <returns>Script.</returns>
    public string GetScript()
    {
        return m_script;
    } //  getScript

    /// <summary>
    /// Set Environment.
    /// </summary>
    /// <param name="prop">Environment.</param>
    /// <param name="windowNo">Included window variables.</param>
    public void SetEnvironment(IDictionary<string, object?>? prop, int windowNo)
    {
        if (prop is null)
        {
            prop = Env.GetCtx();
        }

        m_ctx = new Dictionary<string, object?>(StringComparer.Ordinal);
        //  Convert properties to HashMap
        foreach (var key in prop.Keys)
        {
            //  filter
            if (key.Length == 0
                || key.StartsWith('P') //  Preferences
                || (key.IndexOf('|') != -1
                    && !key.StartsWith(windowNo.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)) //  other Window Settings
                || (key.IndexOf('|') != -1 && key.IndexOf('|') != key.LastIndexOf('|')) //other tab
               )
            {
                continue;
            }

            prop.TryGetValue(key, out var value);
            SetEnvironment(key, value);
        }
    } //  setEnvironment

    /// <summary>
    /// Set Environment key to value.
    /// </summary>
    /// <param name="key">Variable name ('#' will be converted to '_').</param>
    /// <param name="stringValue">Try to convert to Object.</param>
    public void SetEnvironment(string? key, string? stringValue)
    {
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        if (stringValue is null)
        {
            m_ctx.Remove(key);
            return;
        }

        //  Boolean
        if (stringValue.Equals("Y", StringComparison.Ordinal))
        {
            m_ctx[ConvertKey(key)] = true;
            return;
        }

        if (stringValue.Equals("N", StringComparison.Ordinal))
        {
            m_ctx[ConvertKey(key)] = false;
            return;
        }

        //  Timestamp
        if (DateTime.TryParseExact(stringValue, TimestampFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var timeValue))
        {
            m_ctx[ConvertKey(key)] = timeValue;
            return;
        }

        //  Numeric
        int? intValue = null;
        if (int.TryParse(stringValue, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
        {
            intValue = integer;
        }

        double? doubleValue = null;
        if (double.TryParse(stringValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var real))
        {
            doubleValue = real;
        }

        if (doubleValue is { } doubleResult)
        {
            if (intValue is { } intResult)
            {
                //  the numbers are the same -> integer
                if (((double)intResult).CompareTo(doubleResult) == 0)
                {
                    m_ctx[ConvertKey(key)] = intResult;
                    return;
                }
            }

            m_ctx[ConvertKey(key)] = doubleResult;
            return;
        }

        if (intValue is { } onlyInteger)
        {
            m_ctx[ConvertKey(key)] = onlyInteger;
            return;
        }

        m_ctx[ConvertKey(key)] = stringValue;
    } //  SetEnvironment

    /// <summary>
    /// Set Environment key to value.
    /// </summary>
    /// <param name="key">Variable name ('#' will be converted to '_').</param>
    /// <param name="value">Value.</param>
    public void SetEnvironment(string? key, object? value)
    {
        if (key is not null && key.Length > 0)
        {
            if (value is null)
            {
                m_ctx.Remove(key);
            }
            else
            {
                m_ctx[ConvertKey(key)] = value;
            }
        }
    } //  SetEnvironment

    /// <summary>
    /// Convert Key.
    /// # -&gt; _
    /// </summary>
    /// <param name="key">Key.</param>
    /// <returns>Converted key.</returns>
    private string ConvertKey(string key)
    {
        return MRule.ConvertKey(key, m_windowNo);
    } //  convertKey

    /// <summary>
    /// Set Environment.
    /// </summary>
    /// <param name="ctx">Context.</param>
    public void SetEnvironment(IDictionary<string, object?>? ctx)
    {
        if (ctx is null)
        {
            m_ctx = new Dictionary<string, object?>(StringComparer.Ordinal);
        }
        else
        {
            m_ctx = ctx;
        }
    } //  setEnvironment

    /// <summary>
    /// Get Environment.
    /// </summary>
    /// <returns>Environment.</returns>
    public IDictionary<string, object?> GetEnvironment()
    {
        return m_ctx;
    } //  getEnvironment

    /// <summary>
    /// Get Result.
    /// </summary>
    /// <param name="runIt">If true, execute script.</param>
    /// <returns>Result or null.</returns>
    public object? GetResult(bool runIt)
    {
        if (runIt)
        {
            Execute();
        }

        return m_result;
    } //  getResult

    /// <summary>
    /// Get Description.
    /// </summary>
    /// <returns>Description or null.</returns>
    public object? GetDescription()
    {
        return m_description;
    } //  getResult

    /// <summary>
    /// String Representation incl. Result.
    /// </summary>
    /// <returns>Script.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder(m_variable);
        sb.Append(" { ").Append(m_script).Append(" } = ").Append(GetResult(true));
        return sb.ToString();
    } //  toString
} //  Scriptlet
