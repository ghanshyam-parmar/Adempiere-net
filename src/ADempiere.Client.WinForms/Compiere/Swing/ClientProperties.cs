using System.Runtime.CompilerServices;

namespace Compiere.Swing;

/// <summary>
/// Per-control keyed properties: the .NET counterpart of <c>JComponent.putClientProperty</c>/<c>getClientProperty</c>.
/// </summary>
/// <remarks>
/// <para>Java attaches arbitrary keyed values to a component (the client stores its <c>CompiereColor</c> background under
/// <c>CompiereLookAndFeel.BACKGROUND</c>, the tab level under <c>TABLEVEL</c>, …). WinForms has a single
/// <see cref="Control.Tag"/> slot, and the port already uses it for column metadata, so this table provides the same
/// keyed store. Keys are matched by <see cref="object.Equals(object)"/>, as Java's <c>Hashtable</c> did.</para>
/// <para>The table holds controls weakly, so a stored property never keeps a disposed control alive. Like the Swing
/// original it is not thread-safe for concurrent mutation; the UI thread is the only writer.</para>
/// </remarks>
public static class ClientProperties
{
    private static readonly ConditionalWeakTable<Control, Dictionary<object, object?>> Properties = new();

    /// <summary>Stores a property on a control (Java <c>putClientProperty</c>). A <see langword="null"/> value removes it.</summary>
    /// <param name="control">the control.</param>
    /// <param name="key">the key.</param>
    /// <param name="value">the value, or <see langword="null"/> to remove.</param>
    public static void Put(Control control, object key, object? value)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(key);

        if (value is null)
        {
            Remove(control, key);
            return;
        }

        var bag = Properties.GetOrCreateValue(control);
        bag[key] = value;
    }

    /// <summary>Reads a property (Java <c>getClientProperty</c>).</summary>
    /// <param name="control">the control.</param>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public static object? Get(Control control, object key)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(key);

        return Properties.TryGetValue(control, out var bag) && bag.TryGetValue(key, out var value) ? value : null;
    }

    /// <summary>Reads a typed property (Java <c>getClientProperty</c> cast by the caller).</summary>
    /// <typeparam name="T">the expected type.</typeparam>
    /// <param name="control">the control.</param>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="null"/>.</returns>
    public static T? Get<T>(Control control, object key)
        where T : class
        => Get(control, key) as T;

    /// <summary>Whether the control carries the property (Java <c>getClientProperty(key) != null</c>).</summary>
    /// <param name="control">the control.</param>
    /// <param name="key">the key.</param>
    /// <returns><see langword="true"/> when set.</returns>
    public static bool ContainsKey(Control control, object key)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(key);

        return Properties.TryGetValue(control, out var bag) && bag.ContainsKey(key);
    }

    /// <summary>Removes a property (Java <c>putClientProperty(key, null)</c>).</summary>
    /// <param name="control">the control.</param>
    /// <param name="key">the key.</param>
    public static void Remove(Control control, object key)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(key);

        if (Properties.TryGetValue(control, out var bag))
        {
            bag.Remove(key);
        }
    }
}
