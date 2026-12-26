using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Util;

namespace Compiere.Swing;

/// <summary>
/// Adempiere editor contract: the value/read-write/mandatory behaviour every field editor implements. Port of
/// <c>org.compiere.swing.CEditor</c>.
/// </summary>
/// <remarks>
/// <para>Java's interface extends <c>PropertyChangeListener</c> and declares the methods each <c>VEditor</c> implements; the
/// port keeps the same members and the same listener types (<see cref="IVetoableChangeListener"/>,
/// <see cref="ValueChangeListener"/>, <see cref="PropertyChangeEvent"/>).</para>
/// <para><b>Documented substitution:</b> <c>setVisible(boolean)</c> has no interface member here because every WinForms
/// control already exposes <see cref="Control.Visible"/>; callers use the property, which is what Java's method did.</para>
/// </remarks>
public interface CEditor
{
    /// <summary>Enables the editor (Java <c>setReadWrite</c>).</summary>
    /// <param name="readWrite">whether data can be entered.</param>
    void SetReadWrite(bool readWrite);

    /// <summary>Whether the editor accepts input (Java <c>isReadWrite</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsReadWrite();

    /// <summary>Sets the mandatory state (Java <c>setMandatory</c>).</summary>
    /// <param name="mandatory">whether a value is required.</param>
    void SetMandatory(bool mandatory);

    /// <summary>Whether a value is required (Java <c>isMandatory</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsMandatory();

    /// <summary>Sets the background according to the editable/mandatory/error state (Java <c>setBackground(boolean)</c>).</summary>
    /// <param name="error">whether the value is in error.</param>
    void SetBackground(bool error);

    /// <summary>Sets the editor value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    void SetValue(object? value);

    /// <summary>Returns the editor value (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    object? GetValue();

    /// <summary>Returns the displayed text (Java <c>getDisplay</c>).</summary>
    /// <returns>the display text.</returns>
    string GetDisplay();

    /// <summary>Registers a vetoable-change listener (Java <c>addVetoableChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    void AddVetoableChangeListener(IVetoableChangeListener listener);

    /// <summary>Registers a value-change listener (Java <c>addValueChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    void AddValueChangeListener(ValueChangeListener listener);

    /// <summary>The field this editor shows (Java <c>getField</c>).</summary>
    /// <returns>the field, or <see langword="null"/> when the editor has none (as <c>CButton</c> returns in Java).</returns>
    GridField? GetField();

    /// <summary>Receives property changes (Java <c>PropertyChangeListener.propertyChange</c>).</summary>
    /// <param name="evt">the event.</param>
    void PropertyChange(PropertyChangeEvent evt);
}
