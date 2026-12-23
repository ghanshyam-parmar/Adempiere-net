using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Editor contract for single-row editors (also used as table-cell editors). Port of
/// <c>org.compiere.grid.ed.VEditor</c>.
/// </summary>
/// <remarks>
/// <para>Editors fire vetoable changes to report newly entered values and listen to property changes to receive new values
/// or background/editability updates — exactly the Java contract, inherited from <see cref="CEditor"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.beans.VetoableChangeListener</c> → <see cref="IVetoableChangeListener"/>; <c>ActionListener</c> →
/// <see cref="EventHandler"/>.</item>
/// <item><c>javax.swing.border.Border</c> → <see cref="Border"/>; <c>setFont</c>/<c>setForeground</c> are the WinForms
/// <see cref="Control.Font"/>/<see cref="Control.ForeColor"/> properties, which implementing controls also expose through
/// the Java-named methods below.</item>
/// <item><c>dispose</c> is the inherited <see cref="Control.Dispose()"/>.</item>
/// <item>Java's interface re-declares the <c>addVetoableChangeListener</c> and <c>getField</c> members it inherits from
/// <c>CEditor</c>; the port re-declares both (with <see langword="new"/>) so the <see cref="VEditor"/> surface matches Java's
/// exactly. They introduce no second contract — the <see cref="CEditor"/> implementations satisfy both.</item>
/// </list>
/// <para><b>Peer API verified:</b> <see cref="CEditor"/> keeps <c>SetReadWrite/IsReadWrite/SetMandatory/IsMandatory</c>,
/// <c>SetBackground(bool)</c>, <c>SetValue/GetValue/GetDisplay</c>, <c>AddVetoableChangeListener</c>,
/// <c>AddValueChangeListener</c>, <c>GetField</c> and <c>PropertyChange</c>; <see cref="IVetoableChangeListener"/> carries
/// <c>VetoableChange(PropertyChangeEvent)</c> and <see cref="PropertyChangeEvent"/> keeps
/// <see cref="PropertyChangeEvent.PropertyName"/>/<see cref="PropertyChangeEvent.OldValue"/>/
/// <see cref="PropertyChangeEvent.NewValue"/>, so the Java contract is complete in the port.</para>
/// </remarks>
public interface VEditor : CEditor
{
    /// <summary>Gets the column name (Java <c>getName</c>).</summary>
    /// <returns>the name.</returns>
    string GetName();

    /// <summary>Sets the column name (Java <c>setName</c>).</summary>
    /// <param name="columnName">the name.</param>
    void SetName(string? columnName);

    /// <summary>Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>).</summary>
    /// <remarks>
    /// Java's <see cref="VEditor"/> re-declares the member it inherits from <c>CEditor</c>; the port re-declares it too, so a
    /// <see cref="VEditor"/> reference exposes exactly the Java member set. The redeclaration adds no second contract: every
    /// implementing editor already carries the <see cref="CEditor"/> implementation, which satisfies both declarations.
    /// </remarks>
    /// <param name="listener">the listener.</param>
    new void AddVetoableChangeListener(IVetoableChangeListener listener);

    /// <summary>Removes a vetoable-change listener (Java <c>removeVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    void RemoveVetoableChangeListener(IVetoableChangeListener listener);

    /// <summary>Registers an action listener (Java <c>addActionListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    void AddActionListener(EventHandler listener);

    /// <summary>Sets the border used by table editors (Java <c>setBorder</c>).</summary>
    /// <param name="border">the border, or <see langword="null"/>.</param>
    void SetBorder(Border? border);

    /// <summary>Sets the font (Java <c>setFont</c>).</summary>
    /// <param name="font">the font.</param>
    void SetFont(Font font);

    /// <summary>Sets the foreground colour (Java <c>setForeground</c>).</summary>
    /// <param name="color">the colour.</param>
    void SetForeground(Color color);

    /// <summary>Sets the field (Java <c>setField</c>).</summary>
    /// <param name="mField">the field.</param>
    void SetField(GridField mField);

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <remarks>
    /// Java's <see cref="VEditor"/> re-declares the <c>getField</c> member it inherits from <c>CEditor</c>; the port re-declares
    /// it for the same reason (a <see cref="VEditor"/> reference exposes Java's exact member set). The implementing editors
    /// implement the <see cref="CEditor"/> member, which satisfies this declaration as well.
    /// </remarks>
    /// <returns>the field, or <see langword="null"/> when the editor has none (as <c>CButton</c> returns in Java).</returns>
    new GridField? GetField();

    /// <summary>Disposes the editor (Java <c>dispose</c>).</summary>
    void Dispose();
}
