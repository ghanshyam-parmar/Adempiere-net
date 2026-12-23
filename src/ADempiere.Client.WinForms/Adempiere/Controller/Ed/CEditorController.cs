using Compiere.Model;

namespace Adempiere.Controller.Ed;

/// <summary>
/// Contract of a controller for a view editor of a specific field: it manages the interaction with the model in the same
/// way across all views. Port of the <c>org.adempiere.controller.ed.CEditorController</c> interface.
/// </summary>
/// <remarks>
/// <para>The Java type is an interface, so it is ported as a C# interface. The implementation lives in
/// <c>Adempiere.Controller.Ed.CAbstractEditorController</c> in Java; this file only carries the contract.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>void dispose()</c> is the Java spelling of the .NET disposal pattern, so the interface extends
/// <see cref="IDisposable"/> and the member is <see cref="IDisposable.Dispose"/>. Callers that hold the Java type through
/// this interface call <c>Dispose()</c> exactly where Java called <c>dispose()</c>.</item>
/// <item><c>java.lang.String</c> → <see cref="string"/>; the Java return/parameters that are documented as possibly
/// <see langword="null"/> (<c>getColumnName</c>, <c>getZoomQuery</c>, <c>getLookup</c>) are nullable.</item>
/// <item><c>java.lang.Object</c> → <see cref="object"/> (<c>setValue</c>).</item>
/// <item><c>org.compiere.model.Lookup</c> → the ported <see cref="Compiere.Model.Lookup.Lookup"/>; the simple name
/// <c>Lookup</c> would otherwise bind to the namespace of that name.</item>
/// </list>
/// </remarks>
public interface CEditorController : IDisposable
{
    /// <summary>The column name the controller edits (Java <c>getColumnName</c>).</summary>
    /// <returns>the column name.</returns>
    string? GetColumnName();

    /// <summary>Sets the column name the controller edits (Java <c>setColumnName</c>).</summary>
    /// <param name="columnName">the column name.</param>
    void SetColumnName(string? columnName);

    /// <summary>Sets the grid field the controller edits (Java <c>setGridField</c>).</summary>
    /// <param name="field">the field.</param>
    void SetGridField(GridField field);

    /// <summary>The grid field the controller edits (Java <c>getGridField</c>).</summary>
    /// <returns>the field, or <see langword="null"/> when none was set.</returns>
    GridField? GetGridField();

    /// <summary>Whether the value changed since the last commit (Java <c>hasChanged</c>).</summary>
    /// <returns>the flag.</returns>
    bool HasChanged();

    /// <summary>Whether the field is mandatory (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsMandatory();

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    void SetMandatory(bool mandatory);

    /// <summary>Sets the read-only state (Java <c>setReadOnly</c>).</summary>
    /// <param name="readOnly">whether the field may not be edited.</param>
    void SetReadOnly(bool readOnly);

    /// <summary>Whether the field is read-only (Java <c>isReadOnly</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsReadOnly();

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value, or <see langword="null"/>.</param>
    void SetValue(object? value);

    /// <summary>Builds the zoom query for the current value (Java <c>generateZoomQuery</c>).</summary>
    void GenerateZoomQuery();

    /// <summary>The window id the zoom query drills into (Java <c>getZoomAD_Window_ID</c>).</summary>
    /// <returns>the <c>AD_Window_ID</c>, or <c>0</c>.</returns>
    int GetZoomAD_Window_ID();

    /// <summary>The zoom query (Java <c>getZoomQuery</c>).</summary>
    /// <returns>the query, or <see langword="null"/> when no zoom target was resolved.</returns>
    MQuery? GetZoomQuery();

    /// <summary>The window number the controller belongs to (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    int GetWindowNo();

    /// <summary>Handles the action requested by the text editor (Java <c>actionText</c>).</summary>
    void ActionText();

    /// <summary>Handles the action requested by the button editor (Java <c>actionButton</c>).</summary>
    void ActionButton();

    /// <summary>Enables/disables the controls according to the current state (Java <c>enableControls</c>).</summary>
    void EnableControls();

    /// <summary>Remembers the last display text (Java <c>setLastDisplay</c>).</summary>
    /// <param name="display">the display text.</param>
    void SetLastDisplay(string? display);

    /// <summary>The lookup of the field (Java <c>getLookup</c>).</summary>
    /// <returns>the lookup, or <see langword="null"/> when the field has none.</returns>
    /// <remarks>The type is fully qualified because <c>Compiere.Model</c> also makes <c>Lookup</c> a namespace name
    /// (the same spelling the ported <c>GridField.GetLookup</c> uses).</remarks>
    Compiere.Model.Lookup.Lookup? GetLookup();

    /// <summary>Saves the current value as the old value (Java <c>set_oldValue</c>).</summary>
    void Set_oldValue();

    /// <summary>Initialises the controller from the field (Java <c>init</c>).</summary>
    void Init();
}
