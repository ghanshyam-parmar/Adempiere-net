namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The selection state of a <see cref="CheckboxTree"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution (state-only).</b> Companion type that replaces <c>javax.swing.tree.TreeSelectionModel</c>. The
/// library only uses the selection mode (see <c>CheckboxTree.initialize</c>, which selects the discontiguous mode), so
/// the port keeps the mode constants, the validated get/set pair and nothing else. The Swing selection events and the
/// selected-path bookkeeping are omitted because no code in this library reads them.
/// </para>
/// <para>Java's <c>setSelectionMode</c> throws <c>IllegalArgumentException</c> for an unknown mode and this port keeps that.</para>
/// </remarks>
public sealed class TreeSelectionModel
{
    /// <summary>Exactly one path may be selected at a time (Java <c>SINGLE_TREE_SELECTION</c>).</summary>
    public const int SingleTreeSelection = 1;

    /// <summary>Only a contiguous range of paths may be selected (Java <c>CONTIGUOUS_TREE_SELECTION</c>).</summary>
    public const int ContiguousTreeSelection = 2;

    /// <summary>Any set of paths may be selected (Java <c>DISCONTIGUOUS_TREE_SELECTION</c>).</summary>
    public const int DiscontiguousTreeSelection = 4;

    private int m_selectionMode = SingleTreeSelection;

    /// <summary>The current selection mode (Java <c>getSelectionMode</c>).</summary>
    public int GetSelectionMode() => m_selectionMode;

    /// <summary>Sets the selection mode (Java <c>setSelectionMode</c>).</summary>
    /// <param name="mode">One of the three constants of this class.</param>
    public void SetSelectionMode(int mode)
    {
        if (mode != SingleTreeSelection && mode != ContiguousTreeSelection && mode != DiscontiguousTreeSelection)
        {
            throw new ArgumentException("invalid selection mode: " + mode, nameof(mode));
        }

        m_selectionMode = mode;
    }
}
