namespace Compiere.Swing;

/// <summary>
/// Adempiere external field-popup contract. Port of <c>org.compiere.swing.CFieldPopup</c>.
/// </summary>
/// <remarks>
/// <para>Java declares the contract as an interface whose implementations must be a <c>JDialog</c>; the port keeps the same
/// five members. A WinForms implementation must derive from <see cref="Form"/>.</para>
/// <para><b>Documented substitution:</b> <c>show()</c> is the Java <c>Window.show</c>; WinForms spells it
/// <see cref="Control.Show"/> on the form, so an implementation satisfies this by exposing/forwarding
/// <see cref="Control.Show()"/>. The <c>Object</c> value/format members are <see cref="object"/> and
/// <see cref="object"/>?</para>
/// </remarks>
public interface CFieldPopup
{
    /// <summary>Shows the popup (Java <c>show</c>).</summary>
    void Show();

    /// <summary>Sets the value (Java <c>setValue</c>).</summary>
    /// <param name="value">the value.</param>
    void SetValue(object? value);

    /// <summary>The value (Java <c>getValue</c>).</summary>
    /// <returns>the value.</returns>
    object? GetValue();

    /// <summary>Sets the format (Java <c>setFormat</c>).</summary>
    /// <param name="format">the format.</param>
    void SetFormat(object? format);

    /// <summary>The format (Java <c>getFormat</c>).</summary>
    /// <returns>the format.</returns>
    object? GetFormat();
}
