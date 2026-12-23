using Adempiere.Spin.Util;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Adempiere printer selection combo box: lists the available printer queues and selects the configured one.
/// Port of <c>org.compiere.print.CPrinter</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JComboBox</c> → the ported <see cref="CComboBox"/>; the Java superclass constructor
/// <c>CComboBox(PrinterUtil.getPrinterNames())</c> becomes the <see cref="CComboBox(object?[])"/> constructor with the
/// same names.</item>
/// <item><c>Activate the listener with <c>this.addActionListener(this)</c> → the <see cref="ListControl.SelectedIndexChanged"/>
/// event wired to <see cref="ActionPerformed"/>, which keeps the Java method (its Java body is empty).</item>
/// <item><c>javax.print.PrintServiceLookup</c> (through <c>org.spin.util.PrinterUtil</c>) → the ported
/// <see cref="Adempiere.Spin.Util.PrinterUtil"/>, which enumerates the operating system's print queues.</item>
/// <item><c>javax.swing.DefaultComboBoxModel</c> → <see cref="CComboBox.SetModel(object?[])"/>; the Java
/// <c>setSelectedIndex(int)</c> loop becomes the <see cref="ListControl.SelectedIndex"/> assignment (the Java loop keeps
/// scanning after a match and the port keeps that).</item>
/// <item><c>refresh()</c> → <see cref="Refresh"/> declared <c>new</c>, because <see cref="Control.Refresh"/> already exists
/// in WinForms (it forces a repaint). The Java name and its printer-list behaviour are preserved; the inherited repaint
/// method is shadowed.</item>
/// <item>The commented-out Java <c>getPrinterNames()</c>/<c>getPrinterJob(...)</c> blocks are not carried over (they are
/// dead code in the upstream class; the live implementations are the ported <see cref="PrinterUtil"/> members).</item>
/// </list>
/// </remarks>
public class CPrinter : CComboBox
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -6366208617152587573L;

    /// <summary>
    /// Creates the printer combo box, fills it with the available printer names and selects the configured printer
    /// (Java <c>CPrinter()</c>).
    /// </summary>
    public CPrinter()
        : base(PrinterUtil.GetPrinterNames())
    {
        //	Set Default.
        SetValue(Ini.GetProperty(Ini.P_PRINTER));
        //	Java: this.addActionListener(this).
        SelectedIndexChanged += (_, e) => ActionPerformed(e);
    }

    /// <summary>Action listener (Java <c>actionPerformed(ActionEvent)</c>; empty there and here).</summary>
    /// <param name="e">the event.</param>
    public void ActionPerformed(EventArgs e) => _ = e;

    /// <summary>
    /// Refreshes the printer list, keeping the current selection when it still exists (Java <c>refresh()</c>).
    /// </summary>
    /// <remarks>Declared <c>new</c> to shadow <see cref="Control.Refresh"/> (see the class remarks).</remarks>
    public new void Refresh()
    {
        var current = SelectedItem as string;
        RemoveAllItems();
        SetModel(PrinterUtil.GetPrinterNames());
        if (current is not null)
        {
            for (var i = 0; i < GetItemCount(); i++)
            {
                if (GetItemAt(i) is string item && item.Equals(current, StringComparison.Ordinal))
                {
                    SelectedIndex = i;
                }
            }
        }
    }
}
