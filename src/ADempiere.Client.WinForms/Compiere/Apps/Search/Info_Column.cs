using Compiere.MiniGrid;

namespace Compiere.Apps.Search;

/// <summary>
/// Info-window column descriptor: the Java compatibility subclass that names the key-pair ("ID") column of a
/// <see cref="ColumnInfo"/>. Port of <c>org.compiere.apps.search.Info_Column</c>.
/// </summary>
/// <remarks>
/// <para>Java declares the class as a shim whose Javadoc says to use <c>org.compiere.minigrid.ColumnInfo</c> instead, but
/// because it is still part of the public client API the port keeps it verbatim: the five constructors and the three
/// <c>IDcolSQL</c> accessors delegate to the base class exactly as the Java source does, and no member is added, removed or
/// reordered.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>extends org.compiere.minigrid.ColumnInfo</c> → the already ported <see cref="ColumnInfo"/> (namespace
/// <c>Compiere.MiniGrid</c>, assembly <c>ADempiere.Core</c>, which this project references), so the base type this file
/// depends on is <b>not</b> a gap.</item>
/// <item><c>Class&lt;?&gt;</c> → <see cref="Type"/>, matching the ported base class. The header, SQL and key-pair SQL stay
/// <see cref="string"/>; they are declared <see cref="string"/>? because the ported base setter accepts Java
/// <see langword="null"/> (and this class passes <see langword="null"/> for <c>IDcolSQL</c> in the
/// <c>readOnly</c> constructor, as Java did).</item>
/// <item><c>setIDcolSQL</c>, <c>getIDcolSQL</c>, <c>isIDcol</c> → <see cref="SetIDcolSQL"/>,
/// <see cref="GetIDcolSQL"/>, <see cref="IsIDcol"/> (PascalCase house style, Java <c>ID</c> acronym preserved). Each one
/// forwards to <see cref="ColumnInfo.SetKeyPairColSQL"/>, <see cref="ColumnInfo.GetKeyPairColSQL"/> and
/// <see cref="ColumnInfo.IsKeyPairCol"/> respectively, so behaviour is identical — in particular <see langword="null"/> is
/// still normalised to <c>""</c> by the base setter and <see cref="IsIDcol"/> is still true only for a non-empty SQL
/// string.</item>
/// <item>No Swing or graphical member is substituted: the Java file has no fields and no <c>Control</c>/<c>JComponent</c>,
/// <c>Dimension</c>, <c>Insets</c>, <c>Color</c> or <c>Font</c> usage, so no WinForms control mapping applies and nothing
/// was dropped as a no-op.</item>
/// </list>
/// <para><b>Port gaps:</b> none — every base and referenced type is already ported.</para>
/// </remarks>
public class Info_Column : ColumnInfo
{
    /// <summary>
    /// Creates a read-only info column that is not a colour column (Java <c>Info_Column(String, String, Class)</c>).
    /// </summary>
    /// <param name="colHeader">column header.</param>
    /// <param name="colSQL">SQL select code for the column.</param>
    /// <param name="colClass">class of the column — determines display.</param>
    public Info_Column(string? colHeader, string? colSQL, Type? colClass)
        : base(colHeader, colSQL, colClass)
    {
    }

    /// <summary>
    /// Creates a read-only info column with a key-pair ("ID") SQL and no colour column (Java
    /// <c>Info_Column(String, String, Class, String)</c>).
    /// </summary>
    /// <param name="colHeader">column header.</param>
    /// <param name="colSQL">SQL select code for the column.</param>
    /// <param name="colClass">class of the column — determines display.</param>
    /// <param name="IDcolSQL">SQL select for the ID of the displayed column (a key-name pair).</param>
    public Info_Column(string? colHeader, string? colSQL, Type? colClass, string? IDcolSQL)
        : base(colHeader, colSQL, colClass, true, false, IDcolSQL)
    {
    }

    /// <summary>
    /// Creates an info column with an explicit read-only flag and no colour column (Java
    /// <c>Info_Column(String, String, Class, boolean)</c>, added by ashley).
    /// </summary>
    /// <param name="colHeader">column header.</param>
    /// <param name="colSQL">SQL select code for the column.</param>
    /// <param name="colClass">class of the column — determines display.</param>
    /// <param name="readOnly">whether the column is read only.</param>
    public Info_Column(string? colHeader, string? colSQL, Type? colClass, bool readOnly)
        : base(colHeader, colSQL, colClass, readOnly, false, null)
    {
    }

    /// <summary>
    /// Creates a read-only info column with a display type, a key-pair ("ID") SQL and no colour column (Java
    /// <c>Info_Column(String, String, Class, int, String)</c>).
    /// </summary>
    /// <param name="colHeader">column header.</param>
    /// <param name="colSQL">SQL select code for the column.</param>
    /// <param name="colClass">class of the column — determines display.</param>
    /// <param name="displayType">display type.</param>
    /// <param name="IDcolSQL">SQL select for the ID of the displayed column (a key-name pair).</param>
    public Info_Column(string? colHeader, string? colSQL, Type? colClass, int displayType, string? IDcolSQL)
        : base(colHeader, colSQL, colClass, displayType, true, false, IDcolSQL)
    {
    }

    /// <summary>
    /// Creates an info column with explicit read-only and colour-column flags and a key-pair ("ID") SQL (Java
    /// <c>Info_Column(String, String, Class, boolean, boolean, String)</c>).
    /// </summary>
    /// <param name="colHeader">column header.</param>
    /// <param name="colSQL">SQL select code for the column.</param>
    /// <param name="colClass">class of the column — determines display.</param>
    /// <param name="readOnly">whether the column is read only.</param>
    /// <param name="colorColumn">if true, the value of the column determines the foreground colour.</param>
    /// <param name="IDcolSQL">SQL select for the ID of the displayed column.</param>
    public Info_Column(string? colHeader, string? colSQL, Type? colClass, bool readOnly, bool colorColumn,
        string? IDcolSQL)
        : base(colHeader, colSQL, colClass, readOnly, colorColumn, IDcolSQL)
    {
    }

    /// <summary>
    /// Sets the key-pair ("ID") SQL (Java <c>setIDcolSQL</c>); forwards to
    /// <see cref="ColumnInfo.SetKeyPairColSQL"/>, so <see langword="null"/> becomes <c>""</c>.
    /// </summary>
    /// <param name="IDcolSQL">the key-pair SQL select.</param>
    public void SetIDcolSQL(string? IDcolSQL) => SetKeyPairColSQL(IDcolSQL);

    /// <summary>Returns the key-pair ("ID") SQL (Java <c>getIDcolSQL</c>).</summary>
    /// <returns>the key-pair SQL select, never <see langword="null"/>.</returns>
    public string GetIDcolSQL() => GetKeyPairColSQL();

    /// <summary>Whether a key-pair ("ID") SQL is set (Java <c>isIDcol</c>).</summary>
    /// <returns><see langword="true"/> when the key-pair SQL is not empty.</returns>
    public bool IsIDcol() => IsKeyPairCol();
}
