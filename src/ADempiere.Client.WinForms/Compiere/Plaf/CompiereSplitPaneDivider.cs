namespace Compiere.Plaf;

/// <summary>
/// Split-pane divider: the band between the two panes, without the default divider border. Port of
/// <c>org.compiere.plaf.CompiereSplitPaneDivider</c>.
/// </summary>
/// <remarks>
/// <para>Java is a package-private subclass of <c>BasicSplitPaneDivider</c> (a <c>Container</c>) that clears its border in the
/// constructor and again at the start of every <c>paint</c>, because <c>BasicBorders$SplitPaneDividerBorder</c> paints a
/// light-gray bar on the divider's top/bottom. The divider's background, its drag highlight and its position are painted and
/// maintained by <c>BasicSplitPaneDivider</c> itself.</para>
/// <para>WinForms has no split-pane UI: a <see cref="SplitContainer"/> lays out its two panels and paints its splitter
/// natively, so there is no divider component to install. The port keeps the class as the divider <b>component</b>
/// (<c>Container</c> → <see cref="Panel"/>, the mapping the port uses for Swing components) whose default painting is exactly
/// what Java's base class paints for the divider band, and documents the two border statements it cannot reproduce: a
/// <see cref="Panel"/> paints no border unless the port's <c>BorderSupport</c> is attached, and the port attaches none here —
/// which is the effect the Java <c>setBorder(null)</c> calls achieved.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BasicSplitPaneDivider</c>/<c>BasicSplitPaneUI</c> → no counterpart (no fake base type); the port derives from
/// <see cref="Panel"/> as the component equivalent, not from a UI delegate base.</item>
/// <item><c>serialVersionUID</c> → <see cref="SerialVersionUid"/> (there is no Java serialization in .NET).</item>
/// <item>the constructor's <c>super(ui)</c> → the <see cref="CompiereSplitPaneUI"/> argument, validated and otherwise unused:
/// Java's base class asks the UI for the split pane's orientation and the divider size, while a WinForms splitter is laid
/// out by its <see cref="SplitContainer"/>.</item>
/// <item><c>setBorder(null)</c> in the constructor and in <c>paint</c> → no statement: the port paints no divider border (see
/// above); <c>super.paint(g)</c> → the panel's own default painting, which is the divider band.</item>
/// <item>The class is package-private in Java → <see langword="internal"/> here; <see cref="CompiereSplitPaneUI"/>'s factory
/// is <see langword="internal"/> for the same reason (C# cannot return a less accessible type from a public member).</item>
/// </list>
/// </remarks>
internal class CompiereSplitPaneDivider : Panel
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 8912837390203690804L;

    /// <summary>Creates the divider for a split-pane UI (Java <c>CompiereSplitPaneDivider(BasicSplitPaneUI)</c>).</summary>
    /// <param name="ui">the split-pane UI that owns the divider.</param>
    public CompiereSplitPaneDivider(CompiereSplitPaneUI ui)
    {
        ArgumentNullException.ThrowIfNull(ui);

        //	Java: super(ui) — the base class stores the UI and asks it for the divider size; a WinForms splitter is laid out
        //	by its SplitContainer. Java: setBorder(null) — the port has no divider border to clear (see the class remarks).
    }

    /// <summary>
    /// Paints the divider (Java <c>paint(Graphics)</c>): the border is cleared so
    /// <c>BasicBorders$SplitPaneDividerBorder</c> cannot paint its light-gray bar, then the base painting runs.
    /// </summary>
    /// <remarks>
    /// A WinForms <see cref="Panel"/> paints no border unless the port's <c>BorderSupport</c> is attached, and the port
    /// attaches none, so the Java <c>setBorder(null)</c> has no statement here; the base painting is the divider band, which
    /// is what <c>BasicSplitPaneDivider.paint</c>'s <c>super.paint(g)</c> leaves.
    /// </remarks>
    /// <param name="e">the paint event arguments.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        //	Java: setBorder(null); — no WinForms divider border exists to clear.
        base.OnPaint(e);
    }
}
