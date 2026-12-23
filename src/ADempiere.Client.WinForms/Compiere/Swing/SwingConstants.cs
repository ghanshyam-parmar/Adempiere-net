namespace Compiere.Swing;

/// <summary>
/// Swing's shared direction/position constants. Port of <c>javax.swing.SwingConstants</c>.
/// </summary>
/// <remarks>
/// <para>Java defines these as an interface that components and layouts implement. The port keeps them as a static class
/// with the <b>same integer values</b>, because those values are persisted: <c>CompiereColor</c> stores the gradient start
/// point as a number, and a database written by the Java client must render identically here.</para>
/// <para><c>LEADING</c>/<c>TRAILING</c> keep their numeric values; WinForms expresses the same idea through
/// <see cref="System.Windows.Forms.RightToLeft"/>.</para>
/// </remarks>
public static class SwingConstants
{
    /// <summary>Box-orientation constant used to specify the center of a box (Java <c>CENTER</c>).</summary>
    public const int CENTER = 0;

    /// <summary>Box-orientation constant used to specify the top of a box (Java <c>TOP</c>).</summary>
    public const int TOP = 1;

    /// <summary>Box-orientation constant used to specify the left side of a box (Java <c>LEFT</c>).</summary>
    public const int LEFT = 2;

    /// <summary>Box-orientation constant used to specify the bottom of a box (Java <c>BOTTOM</c>).</summary>
    public const int BOTTOM = 3;

    /// <summary>Box-orientation constant used to specify the right side of a box (Java <c>RIGHT</c>).</summary>
    public const int RIGHT = 4;

    /// <summary>Compass-direction constant for north (Java <c>NORTH</c>, value 1).</summary>
    public const int NORTH = 1;

    /// <summary>Compass-direction constant for north-east (Java <c>NORTH_EAST</c>, value 2).</summary>
    public const int NORTH_EAST = 2;

    /// <summary>Compass-direction constant for east (Java <c>EAST</c>, value 3).</summary>
    public const int EAST = 3;

    /// <summary>Compass-direction constant for south-east (Java <c>SOUTH_EAST</c>, value 4).</summary>
    public const int SOUTH_EAST = 4;

    /// <summary>Compass-direction constant for south (Java <c>SOUTH</c>, value 5).</summary>
    public const int SOUTH = 5;

    /// <summary>Compass-direction constant for south-west (Java <c>SOUTH_WEST</c>, value 6).</summary>
    public const int SOUTH_WEST = 6;

    /// <summary>Compass-direction constant for west (Java <c>WEST</c>, value 7).</summary>
    public const int WEST = 7;

    /// <summary>Compass-direction constant for north-west (Java <c>NORTH_WEST</c>, value 8).</summary>
    public const int NORTH_WEST = 8;

    /// <summary>Orientation constant for horizontal (Java <c>HORIZONTAL</c>, value 0).</summary>
    public const int HORIZONTAL = 0;

    /// <summary>Orientation constant for vertical (Java <c>VERTICAL</c>, value 1).</summary>
    public const int VERTICAL = 1;

    /// <summary>Identifies the leading edge of a component for text and graphics (Java <c>LEADING</c>, value 10).</summary>
    public const int LEADING = 10;

    /// <summary>Identifies the trailing edge of a component for text and graphics (Java <c>TRAILING</c>, value 11).</summary>
    public const int TRAILING = 11;

    /// <summary>Identifies the next direction in a sequence (Java <c>NEXT</c>, value 12).</summary>
    public const int NEXT = 12;

    /// <summary>Identifies the previous direction in a sequence (Java <c>PREVIOUS</c>, value 13).</summary>
    public const int PREVIOUS = 13;
}
