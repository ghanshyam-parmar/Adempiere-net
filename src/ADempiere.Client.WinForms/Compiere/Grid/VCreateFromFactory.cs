using Compiere.Model;
using Compiere.Util;

namespace Compiere.Grid;

//	The factory is [Obsolete] in Java (@Deprecated) and handles ICreateFrom, which is [Obsolete] in the port as well.
#pragma warning disable CS0618

/// <summary>
/// Factory of the "Create From" dialogs: maps an <c>AD_Table_ID</c> to a registered <see cref="ICreateFrom"/>
/// implementation and instantiates it. Port of <c>org.compiere.grid.VCreateFromFactory</c>.
/// </summary>
/// <remarks>
/// <para>Java marks the whole class <c>@Deprecated</c> (FR [ 114 ]: the Create-From UI became a form/dialog like the
/// window-less dialogs), so the port keeps it and marks it <see cref="ObsoleteAttribute"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>HashMap&lt;Integer, Class&lt;? extends ICreateFrom&gt;&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/> to <see cref="Type"/>; Java's bounded wildcard cannot be expressed, the registration contract is
/// documented on <see cref="RegisterClass"/>.</item>
/// <item><c>Class.getConstructor(GridTab.class).newInstance(mTab)</c> → <see cref="Type.GetConstructor(Type[])"/> plus
/// <see cref="System.Reflection.ConstructorInfo.Invoke(object?[])"/>. Java catches <c>Throwable</c>; the port catches
/// <see cref="Exception"/> (the runtime errors the reflection path produces are exceptions).</item>
/// <item><c>CLogger.getCLogger(...)</c> → <see cref="CLogger.GetCLogger(Type)"/>;
/// <c>log.log(Level.SEVERE, msg, e)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>Env.getContextAsInt(ctx, windowNo, "BaseTable_ID")</c>: the ported <see cref="Env"/> has no window-number
/// overload, so <see cref="GetContextAsInt"/> resolves the window value with <see cref="Env.GetContext(IDictionary{string,object?},int,string?)"/>
/// (the same local helper the ported callout classes use).</item>
/// <item>The static initialiser keeps the Java comments for the unported default registrations
/// (<c>VCreateFromInvoiceUI</c>, <c>VCreateFromStatementUI</c>, <c>VCreateFromShipmentUI</c>, <c>VCreateFromRMAUI</c>);
/// those concrete dialogs are not ported in this slice, so nothing is registered by default — exactly the state of the
/// Java static block, whose registrations are commented out.</item>
/// </list>
/// </remarks>
[Obsolete("Deprecated in Java (FR [ 114 ] - Create From UI replaced by a form dialog).")]
public class VCreateFromFactory
{
    /// <summary>Static logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(VCreateFromFactory));

    /// <summary>Registered classes map: AD_Table_ID → class (Java <c>s_registeredClasses</c>).</summary>
    private static readonly Dictionary<int, Type> s_registeredClasses;

    /// <summary>Static initialiser: creates the registration map (Java's <c>static</c> block).</summary>
    static VCreateFromFactory()
    {
        //	Register defaults:
        s_registeredClasses = new Dictionary<int, Type>();
        //	s_registeredClasses[I_C_Invoice.Table_ID] = typeof(VCreateFromInvoiceUI);

        //	s_registeredClasses[I_C_BankStatement.Table_ID] = typeof(VCreateFromStatementUI);
        //	s_registeredClasses[I_M_InOut.Table_ID] = typeof(VCreateFromShipmentUI);
        //	s_registeredClasses[I_M_RMA.Table_ID] = typeof(VCreateFromRMAUI);
    }

    /// <summary>
    /// Registers a custom Create-From class (Java <c>registerClass(int, Class&lt;? extends ICreateFrom&gt;)</c>). The
    /// <see cref="Type"/> must be an <see cref="ICreateFrom"/> implementation with a public constructor taking a
    /// <see cref="GridTab"/>.
    /// </summary>
    /// <param name="adTableId">the <c>AD_Table_ID</c> the dialog belongs to.</param>
    /// <param name="cl">the class to instantiate.</param>
    public static void RegisterClass(int adTableId, Type cl)
    {
        ArgumentNullException.ThrowIfNull(cl);
        s_registeredClasses[adTableId] = cl;
        s_log.Info("Registered AD_Table_ID=" + adTableId + ", Class=" + cl);
    }

    /// <summary>
    /// Creates the registered dialog for a tab, or <see langword="null"/> when no class is registered
    /// (Java <c>create(GridTab mTab)</c>, called from <c>APanel</c>).
    /// </summary>
    /// <param name="mTab">the model tab of the transaction.</param>
    /// <returns>the dialog, or <see langword="null"/> for an unsupported table or a failed construction.</returns>
    public static ICreateFrom? Create(GridTab mTab)
    {
        ArgumentNullException.ThrowIfNull(mTab);

        //	dynamic init preparation
        var adTableId = GetContextAsInt(Env.GetCtx(), mTab.GetWindowNo(), "BaseTable_ID");

        ICreateFrom? retValue = null;
        if (s_registeredClasses.TryGetValue(adTableId, out var cl))
        {
            try
            {
                var ctor = cl.GetConstructor([typeof(GridTab)]);
                retValue = ctor?.Invoke([mTab]) as ICreateFrom;
            }
            catch (Exception e)
            {
                s_log.Log(LogLevel.Severe, e.Message, e);
                return null;
            }
        }

        if (retValue is null)
        {
            s_log.Info("Unsupported AD_Table_ID=" + adTableId);
            return null;
        }

        return retValue;
    }

    /// <summary>
    /// Returns a window context value converted to an integer (Java
    /// <c>Env.getContextAsInt(Properties, int, String)</c>, which the ported <see cref="Env"/> does not declare).
    /// </summary>
    /// <param name="ctx">the context.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="context">the context key.</param>
    /// <returns>the value, or 0.</returns>
    private static int GetContextAsInt(IDictionary<string, object?> ctx, int windowNo, string context)
    {
        var s = Env.GetContext(ctx, windowNo, context);
        if (s.Length == 0)
        {
            return 0;
        }

        try
        {
            return int.Parse(s, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            s_log.Log(LogLevel.Severe, "(" + context + ") = " + s, e);
        }

        return 0;
    }
}

#pragma warning restore CS0618
