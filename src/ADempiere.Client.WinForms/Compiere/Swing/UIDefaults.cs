namespace Compiere.Swing;

/// <summary>
/// The look-and-feel's UI-property table. Port of <c>javax.swing.UIDefaults</c>.
/// </summary>
/// <remarks>
/// <para>Java's <c>UIDefaults</c> extends <c>Hashtable&lt;Object,Object&gt;</c> and is the map a look-and-feel fills with
/// fonts, colours and UI-delegate class names; <c>UIManager.getColor("control")</c> and friends read it. The port keeps
/// the table and the same accessors, but the values are plain .NET objects: a Swing <c>ColorUIResource</c> is a
/// <see cref="Color"/>, a <c>FontUIResource</c> is a <see cref="Font"/>, and a border resource is described by the entry
/// its consumer expects (see the classes that fill the table).</para>
/// <para>Nothing in WinForms installs UI delegates, so the "…UI" keys are <b>reference data</b> that records the Java
/// mapping; they are never reflected on. The colour and font keys <i>are</i> consumed, by
/// <c>AdempierePLAF</c>.</para>
/// </remarks>
public class UIDefaults : Dictionary<object, object?>
{
    /// <summary>Returns the value for a key, or <see langword="null"/> when absent (Java <c>get</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value.</returns>
    public object? Get(object key) => TryGetValue(key, out var value) ? value : null;

    /// <summary>Returns a colour entry, or <see langword="null"/> when absent or not a colour (Java <c>getColor</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the colour.</returns>
    public Color? GetColor(object key) => Get(key) is Color color ? color : null;

    /// <summary>Returns a font entry, or <see langword="null"/> when absent or not a font (Java <c>getFont</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the font.</returns>
    public Font? GetFont(object key) => Get(key) is Font font ? font : null;

    /// <summary>Returns a boolean entry (Java <c>getBoolean</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value, or <see langword="false"/>.</returns>
    public bool GetBoolean(object key) => Get(key) is bool value && value;

    /// <summary>Returns an integer entry, or <c>0</c> (Java <c>getInt</c>).</summary>
    /// <param name="key">the key.</param>
    /// <returns>the value.</returns>
    public int GetInt(object key) => Get(key) is int value ? value : 0;

    /// <summary>Stores a value (Java <c>put</c>).</summary>
    /// <param name="key">the key.</param>
    /// <param name="value">the value.</param>
    public void Put(object key, object? value) => this[key] = value;

    /// <summary>
    /// Stores alternating key/value pairs (Java <c>putDefaults(Object[])</c>). A <see langword="null"/> value removes the
    /// key, matching Java's <c>put(key, null)</c>.
    /// </summary>
    /// <param name="keyValueList">key, value, key, value, …</param>
    public void PutDefaults(params object?[] keyValueList)
    {
        ArgumentNullException.ThrowIfNull(keyValueList);
        if (keyValueList.Length % 2 != 0)
        {
            throw new ArgumentException("The key/value list must have an even length.", nameof(keyValueList));
        }

        for (var index = 0; index < keyValueList.Length; index += 2)
        {
            var key = keyValueList[index]
                      ?? throw new ArgumentException("A UI-default key cannot be null.", nameof(keyValueList));
            var value = keyValueList[index + 1];
            if (value is null)
            {
                Remove(key);
            }
            else
            {
                this[key] = value;
            }
        }
    }

    /// <summary>The keys in the table (Java <c>keySet</c>).</summary>
    /// <returns>the key collection.</returns>
    public ICollection<object> KeySet() => Keys;
}
