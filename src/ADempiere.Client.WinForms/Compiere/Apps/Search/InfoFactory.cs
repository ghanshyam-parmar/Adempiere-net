namespace Compiere.Apps.Search;

/// <summary>
/// Factory contract for special search windows: a table (or a plugin-supplied class) asks an <c>InfoFactory</c> to build
/// the matching <see cref="Info"/> window instead of the generic one. Port of
/// <c>org.compiere.apps.search.InfoFactory</c>.
/// </summary>
/// <remarks>
/// <para>Java is a two-method interface whose implementations are looked up through the <c>InfoFactoryClass</c> column of
/// <c>AD_Table</c>/<c>AD_Column</c> and instantiated reflectively (see <c>Info</c> and <c>VLookup</c>). The port keeps the
/// same two factory methods and the same parameter order so such a class can be registered unchanged.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.awt.Frame</c> → <see cref="Form"/>. WinForms has one window type, so the Java <c>Frame</c> owner is the
/// port's <see cref="Form"/> owner, exactly as the ported <see cref="Compiere.Swing.CDialog"/> collapses its two owner
/// families.</item>
/// <item><c>Info create(...)</c> → <see cref="Create(Form?,bool,int,string,string,string,bool,string?)"/> and
/// <see cref="Create(Form?,bool,int,string,string,int,string,bool,string?)"/>: Java method names are Pascal-cased by the
/// house style; the parameter lists (including the <c>record_id</c> that the second overload adds) are unchanged.</item>
/// <item>Java's <c>@Deprecated</c> on the first overload is kept as <see cref="ObsoleteAttribute"/> with the same reason
/// text ("use the overload that takes <c>record_id</c>").</item>
/// <item>No Swing or graphical member is substituted: the interface declares no field and no control.</item>
/// </list>
/// <para><b>Port gaps:</b> none — the interface only names <see cref="Info"/>, which is ported in this wave.</para>
/// </remarks>
public interface InfoFactory
{
    /// <summary>
    /// Creates the search window for a table (Java <c>create(Frame, boolean, int, String, String, String, boolean,
    /// String)</c>).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the new window is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tableName">table name of the search.</param>
    /// <param name="keyColumn">key column of the search.</param>
    /// <param name="value">query value.</param>
    /// <param name="multiSelection">whether more than one row may be selected.</param>
    /// <param name="whereClause">fully qualified where clause for the search.</param>
    /// <returns>the special or general info window.</returns>
    [Obsolete("Deprecated in Java: use the overload that takes record_id.")]
    Info Create(Form? frame, bool modal, int windowNo,
        string? tableName, string? keyColumn, string? value,
        bool multiSelection, string? whereClause);

    /// <summary>
    /// Creates the search window for a table, optionally positioned on one record (Java <c>create(Frame, boolean, int,
    /// String, String, int, String, boolean, String)</c>, added by ADEMPIERE-72).
    /// </summary>
    /// <param name="frame">parent frame.</param>
    /// <param name="modal">whether the new window is modal.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="tableName">table name of the search.</param>
    /// <param name="keyColumn">key column of the search.</param>
    /// <param name="record_id">the record id to find (0 for none).</param>
    /// <param name="value">query value to find, exclusive of <paramref name="record_id"/>.</param>
    /// <param name="multiSelection">whether more than one row may be selected.</param>
    /// <param name="whereClause">fully qualified where clause for the search.</param>
    /// <returns>the special or general info window.</returns>
    Info Create(Form? frame, bool modal, int windowNo,
        string? tableName, string? keyColumn, int record_id, string? value,
        bool multiSelection, string? whereClause);
}
