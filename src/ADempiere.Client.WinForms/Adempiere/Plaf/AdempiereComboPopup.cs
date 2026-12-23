using Compiere.Plaf;
using Compiere.Swing;

namespace Adempiere.Plaf;

/// <summary>
/// Adempiere combo-box popup that can refuse to show the list, and that sizes itself to the number of rows actually shown.
/// Port of <c>org.adempiere.plaf.AdempiereComboPopup</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>BasicComboPopup</c> (the popup component that holds the list) and overrides <c>show()</c> so that a
/// <see cref="CComboBox"/> or <see cref="CField"/> can replace the drop-down with its own action: the popup asks
/// <c>displayPopup()</c> before it appears. It also overrides <c>getPopupHeightForRowCount</c> so the list is sized for the
/// amount of data displayed. WinForms combo boxes open their own drop-down list and the look-and-feel installs no delegates
/// (see <see cref="CompiereLookAndFeel"/>), so the port keeps both behaviours as the popup's <b>decisions</b>:
/// <see cref="Show"/> returns whether the list may be shown (the caller acts on it instead of a popup component being
/// shown) and <see cref="GetPopupHeightForRowCount"/> returns the drop-down height Java would have set.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicComboPopup</c>/<c>ComboPopup</c>/<c>JPopupMenu</c> → no counterpart (no fake base type); the class derives
/// from nothing, because there is no popup component to derive from and no list to host.</item>
/// <item><c>JComboBox</c> → <see cref="ComboBox"/>; the Java base class's protected <c>comboBox</c> field is declared here
/// as <c>m_comboBox</c> because the port has no base class to hold it.</item>
/// <item><c>show()</c> returns <see langword="void"/> in Java and calls <c>super.show()</c>; the port has no popup to show
/// (the combo box draws its own list), so it returns the answer the caller needs — <see langword="true"/> when Java would
/// have shown the popup. This is the same substitution the port's <see cref="CompiereComboPopup"/> makes.</item>
/// <item><c>comboBox instanceof CComboBox</c> → <see cref="CComboBox"/>; <c>comboBox instanceof CField</c> →
/// <see cref="CField"/>. In C# <c>CField.DisplayPopup</c> hides the non-virtual <c>CComboBox.DisplayPopup</c> (a
/// <see langword="new"/> member), so the port dispatches on the runtime type inside <see cref="DisplayPopup(CComboBox)"/>
/// to reproduce Java's virtual dispatch. <see cref="CField"/> extends <see cref="CComboBox"/>, so — exactly as in Java —
/// the second check is unreachable; it is kept for parity.</item>
/// <item><c>getItemCount()</c> → <see cref="CComboBox.GetItemCount"/> (the visible/filtered count, which is what the Swing
/// model held) with <see cref="ComboBox.Items"/><c>.Count</c> as the fallback for a plain combo box;
/// <c>getMaximumRowCount()</c> → <see cref="ComboBox.MaxDropDownItems"/> (the WinForms property with the same meaning and
/// the same default of 8).</item>
/// <item><c>super.getPopupHeightForRowCount(1)</c> (the height of one row, computed from the list cell renderer) →
/// <see cref="ComboBox.ItemHeight"/>, the height WinForms gives one list row. <c>protected</c> in Java → public here,
/// because the port class is not a popup component and the caller sizes the drop-down itself.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// </list>
/// <para><b>Port gap (documented):</b> the Java source's <c>hide()</c> override is commented out (and would not compile —
/// unbalanced parentheses); it intended to inform the combo box/field that the popup had been hidden. There is nothing
/// executable to port, and the port neither invents a hide path nor the missing <c>hidingPopup</c> calls.</para>
/// </remarks>
public class AdempiereComboPopup
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 274215317393292721L;

    /// <summary>The combo box the popup belongs to (the Java base class's protected <c>comboBox</c> field).</summary>
    private readonly ComboBox m_comboBox;

    /// <summary>Creates the popup for a combo box (Java <c>AdempiereComboPopup(JComboBox)</c>).</summary>
    /// <param name="combo">the combo box.</param>
    public AdempiereComboPopup(ComboBox combo)
    {
        ArgumentNullException.ThrowIfNull(combo);
        m_comboBox = combo;
    }

    /// <summary>
    /// Conditionally shows the popup (Java <c>show()</c>): when the combo box is a <see cref="CComboBox"/> or
    /// <see cref="CField"/>, its <c>DisplayPopup()</c> decides whether the list is displayed.
    /// </summary>
    /// <remarks>
    /// Java calls <c>super.show()</c> when both checks allow it; a WinForms combo box opens its own list, so the port returns
    /// that decision (<see langword="true"/> = Java would have called <c>super.show()</c>) and leaves opening the list to the
    /// caller.
    /// </remarks>
    /// <returns><see langword="true"/> when the popup may be displayed.</returns>
    public bool Show()
    {
        //	Check ComboBox if popup should be displayed.
        if (m_comboBox is CComboBox comboBox && !DisplayPopup(comboBox))
        {
            return false;
        }

        //	Check Field if popup should be displayed. A CField is a CComboBox, so — as in Java — the first check already
        //	handled it; the branch is kept for parity with the Java source.
        if (m_comboBox is CField field && !field.DisplayPopup())
        {
            return false;
        }

        //	Java: super.show() — WinForms shows the drop-down list itself.
        return true;
    }

    /// <summary>
    /// The drop-down height the popup would have (Java <c>getPopupHeightForRowCount(int maxRowCount)</c>): the number of
    /// rows actually displayed — the smaller of the item count and the maximum row count, at least 1 — multiplied by the
    /// height of one row.
    /// </summary>
    /// <param name="maxRowCount">the maximum number of rows the popup may show.</param>
    /// <returns>the height in pixels.</returns>
    public int GetPopupHeightForRowCount(int maxRowCount)
    {
        //	Ensure the combo box is sized for the amount of data to be displayed.
        var itemCount = GetItemCount();
        var maximumRowCount = GetMaximumRowCount();
        var rows = itemCount < maximumRowCount ? itemCount : maximumRowCount;

        if (rows <= 0)
        {
            rows = 1;
        }

        //	Java: super.getPopupHeightForRowCount(1) * rows — one row is the list row height.
        return GetRowHeight() * rows;
    }

    /// <summary>
    /// The item count of the combo box (Java <c>comboBox.getItemCount()</c>): the ported combo box answers with its visible
    /// list, a plain WinForms combo box with its item collection.
    /// </summary>
    /// <returns>the count.</returns>
    private int GetItemCount() => m_comboBox is CComboBox comboBox ? comboBox.GetItemCount() : m_comboBox.Items.Count;

    /// <summary>The maximum number of drop-down rows (Java <c>comboBox.getMaximumRowCount()</c>).</summary>
    /// <returns>the count.</returns>
    private int GetMaximumRowCount() => m_comboBox.MaxDropDownItems;

    /// <summary>The height of one drop-down row (the port's stand-in for <c>BasicComboPopup.getPopupHeightForRowCount(1)</c>).</summary>
    /// <returns>the height in pixels.</returns>
    private int GetRowHeight() => m_comboBox.ItemHeight > 0 ? m_comboBox.ItemHeight : m_comboBox.Height;

    /// <summary>
    /// Calls <c>displayPopup()</c> on the combo box with the dispatch Java's virtual call had: the non-virtual
    /// <c>CComboBox.DisplayPopup</c> answers <see langword="true"/> while the hiding <c>CField.DisplayPopup</c> answers
    /// <see langword="false"/> (its popup class is never assigned).
    /// </summary>
    /// <param name="comboBox">the combo box.</param>
    /// <returns>whether the popup should be displayed.</returns>
    private static bool DisplayPopup(CComboBox comboBox)
        => comboBox is CField field ? field.DisplayPopup() : comboBox.DisplayPopup();

    /// <summary>
    /// The combo box the popup belongs to (port-only read accessor for the Java base class's protected <c>comboBox</c>
    /// field).
    /// </summary>
    /// <returns>the combo box.</returns>
    public ComboBox GetComboBox() => m_comboBox;
}
