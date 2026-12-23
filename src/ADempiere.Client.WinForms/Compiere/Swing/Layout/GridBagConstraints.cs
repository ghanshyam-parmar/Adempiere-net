namespace Compiere.Swing.Layout;

/// <summary>
/// The constraint record of <see cref="GridBagLayout"/> (port of <c>java.awt.GridBagConstraints</c>).
/// </summary>
/// <remarks>
/// Java's public fields are kept as fields with the Java names, so a ported <c>new GridBagConstraints(0, 2, 1, 1, 0.0, 0.0, EAST, NONE, new
/// Insets(5, 12, 5, 5), 0, 0)</c> becomes the equivalent constructor here. <c>Insets</c> is a <see cref="Padding"/> and the anchor/fill values
/// keep Swing's numeric constants.
/// </remarks>
public sealed class GridBagConstraints
{
    /// <summary>Relative grid position (Java <c>GridBagConstraints.RELATIVE</c>).</summary>
    public const int RELATIVE = -1;

    /// <summary>Remainder of the grid (Java <c>GridBagConstraints.REMAINDER</c>).</summary>
    public const int REMAINDER = 0;

    /// <summary>No fill (Java <c>GridBagConstraints.NONE</c>).</summary>
    public const int NONE = 0;

    /// <summary>Fill horizontally (Java <c>HORIZONTAL</c>).</summary>
    public const int HORIZONTAL = 2;

    /// <summary>Fill both directions (Java <c>BOTH</c>).</summary>
    public const int BOTH = 1;

    /// <summary>Fill vertically (Java <c>VERTICAL</c>).</summary>
    public const int VERTICAL = 3;

    /// <summary>Center anchor (Java <c>CENTER</c>).</summary>
    public const int CENTER = 10;

    /// <summary>East anchor (Java <c>EAST</c>).</summary>
    public const int EAST = 13;

    /// <summary>West anchor (Java <c>WEST</c>).</summary>
    public const int WEST = 17;

    /// <summary>North anchor (Java <c>NORTH</c>).</summary>
    public const int NORTH = 11;

    /// <summary>South anchor (Java <c>SOUTH</c>).</summary>
    public const int SOUTH = 15;

    /// <summary>North-west anchor (Java <c>NORTHWEST</c>).</summary>
    public const int NORTHWEST = 18;

    /// <summary>North-east anchor (Java <c>NORTHEAST</c>).</summary>
    public const int NORTHEAST = 12;

    /// <summary>South-west anchor (Java <c>SOUTHWEST</c>).</summary>
    public const int SOUTHWEST = 16;

    /// <summary>South-east anchor (Java <c>SOUTHEAST</c>).</summary>
    public const int SOUTHEAST = 14;

    /// <summary>Column (Java <c>gridx</c>).</summary>
    public int gridx;

    /// <summary>Row (Java <c>gridy</c>).</summary>
    public int gridy;

    /// <summary>Column span (Java <c>gridwidth</c>).</summary>
    public int gridwidth = 1;

    /// <summary>Row span (Java <c>gridheight</c>).</summary>
    public int gridheight = 1;

    /// <summary>Horizontal weight (Java <c>weightx</c>).</summary>
    public double weightx;

    /// <summary>Vertical weight (Java <c>weighty</c>).</summary>
    public double weighty;

    /// <summary>Anchor (Java <c>anchor</c>).</summary>
    public int anchor = CENTER;

    /// <summary>Fill (Java <c>fill</c>).</summary>
    public int fill = NONE;

    /// <summary>Insets (Java <c>insets</c>).</summary>
    public Padding insets = Padding.Empty;

    /// <summary>Internal padding in x (Java <c>ipadx</c>).</summary>
    public int ipadx;

    /// <summary>Internal padding in y (Java <c>ipady</c>).</summary>
    public int ipady;

    /// <summary>Creates the default constraint (Java <c>GridBagConstraints()</c>).</summary>
    public GridBagConstraints()
    {
    }

    /// <summary>Creates a constraint (Java <c>GridBagConstraints(int, int, int, int, double, double, int, int, Insets, int, int)</c>).</summary>
    /// <param name="gridx">the column.</param>
    /// <param name="gridy">the row.</param>
    /// <param name="gridwidth">the column span.</param>
    /// <param name="gridheight">the row span.</param>
    /// <param name="weightx">the horizontal weight.</param>
    /// <param name="weighty">the vertical weight.</param>
    /// <param name="anchor">the anchor.</param>
    /// <param name="fill">the fill.</param>
    /// <param name="insets">the insets.</param>
    /// <param name="ipadx">the internal x padding.</param>
    /// <param name="ipady">the internal y padding.</param>
    public GridBagConstraints(int gridx, int gridy, int gridwidth, int gridheight, double weightx, double weighty,
        int anchor, int fill, Padding insets, int ipadx, int ipady)
    {
        this.gridx = gridx;
        this.gridy = gridy;
        this.gridwidth = gridwidth;
        this.gridheight = gridheight;
        this.weightx = weightx;
        this.weighty = weighty;
        this.anchor = anchor;
        this.fill = fill;
        this.insets = insets;
        this.ipadx = ipadx;
        this.ipady = ipady;
    }

    /// <summary>Copies a constraint (port-only helper).</summary>
    /// <returns>the copy.</returns>
    public GridBagConstraints Clone() => (GridBagConstraints)MemberwiseClone();
}
