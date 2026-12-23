namespace Compiere.Swing;

/// <summary>
/// Field editor used inside an editable combo box. Port of <c>org.compiere.swing.CFieldEditor</c>.
/// </summary>
/// <remarks>
/// Java extends <c>JTextField</c> and implements <c>ComboBoxEditor</c>, so the combo box shows this text field as its
/// editor. The port derives from <see cref="TextBox"/> and keeps the same four operations; <c>getFormat</c> returns
/// <see langword="null"/> in Java as well (no format object is attached).
/// </remarks>
public class CFieldEditor : TextBox
{
    /// <summary>Creates the editor (Java no-op constructor).</summary>
    public CFieldEditor()
    {
    }

    /// <summary>Returns the control the combo box adds to its hierarchy (Java <c>getEditorComponent</c>).</summary>
    /// <returns>this editor.</returns>
    public Control GetEditorComponent() => this;

    /// <summary>Sets the edited item (Java <c>setItem</c>): the text of the value, or empty for <see langword="null"/>.</summary>
    /// <param name="item">the item.</param>
    public void SetItem(object? item) => Text = item?.ToString() ?? string.Empty;

    /// <summary>Returns the edited item (Java <c>getItem</c>): the current text.</summary>
    /// <returns>the text.</returns>
    public object GetItem() => Text;

    /// <summary>Returns the format information (Java <c>getFormat</c>): none.</summary>
    /// <returns><see langword="null"/>.</returns>
    public object? GetFormat() => null;
}