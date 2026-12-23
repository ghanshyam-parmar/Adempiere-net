using System.Globalization;

namespace Compiere.Print.Layout;

/// <summary>
/// A width/height pair.
/// Substitute for <c>java.awt.Dimension</c> (which is also a <c>Dimension2D</c> in Java).
/// </summary>
/// <remarks>
/// Java's <c>Dimension</c> exposes mutable public <c>int</c> fields <c>width</c>/<c>height</c> plus
/// <c>getWidth()</c>/<c>getHeight()</c> returning <c>double</c>. The print code only constructs dimensions and reads them
/// (or hands them to <see cref="Dimension2DImpl.AddBelow(DimensionSpec)"/>), so an immutable record struct with the same
/// accessors is used; there is no AWT geometry type in this port.
/// </remarks>
/// <param name="Width">The width (Java <c>Dimension.width</c>).</param>
/// <param name="Height">The height (Java <c>Dimension.height</c>).</param>
public readonly record struct DimensionSpec(int Width, int Height)
{
    /// <summary>The width as a <c>double</c> (Java <c>Dimension.getWidth()</c>).</summary>
    public double GetWidth() => Width;

    /// <summary>The height as a <c>double</c> (Java <c>Dimension.getHeight()</c>).</summary>
    public double GetHeight() => Height;

    /// <inheritdoc />
    public override string ToString()
        => "Dimension[w=" + Width.ToString(CultureInfo.InvariantCulture)
           + ",h=" + Height.ToString(CultureInfo.InvariantCulture) + "]";
}

/// <summary>
/// 2D dimension implementation with mutable <see cref="width"/>/<see cref="height"/>.
/// Port of <c>org.compiere.print.layout.Dimension2DImpl</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item>Java extends <c>java.awt.geom.Dimension2D</c> and implements <c>Serializable</c>; .NET has no AWT geometry
/// type and no <c>BinaryFormatter</c> (see <c>SerializableMatrixImpl</c>), so the class stands alone and is not marked
/// serializable. The Java <c>serialVersionUID</c> is therefore omitted.</item>
/// <item><c>java.awt.Dimension</c> → <see cref="DimensionSpec"/>; Java's <c>Dimension2D</c> is represented by either
/// <see cref="DimensionSpec"/> or another <see cref="Dimension2DImpl"/> in <see cref="Equals(object?)"/>.</item>
/// <item>The Java public fields <c>width</c>/<c>height</c> keep their exact (lower-case) names because
/// <c>TableElement</c>/<c>LayoutEngine</c> read them directly.</item>
/// <item>Java's implicit <c>String.valueOf(double)</c> is culture-sensitive in .NET, so formatting is explicitly
/// invariant; the shape of <see cref="ToString"/> is otherwise unchanged.</item>
/// </list>
/// </remarks>
public class Dimension2DImpl
{
    /// <summary>Width (Java <c>width</c>).</summary>
    public double width = 0;

    /// <summary>Height (Java <c>height</c>).</summary>
    public double height = 0;

    /// <summary>Constructor 0/0.</summary>
    public Dimension2DImpl()
    {
    }

    /// <summary>Constructor from a dimension.</summary>
    /// <param name="dim">The dimension (Java <c>java.awt.Dimension</c>).</param>
    public Dimension2DImpl(DimensionSpec dim)
    {
        SetSize(dim);
    }

    /// <summary>Constructor from width/height.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    public Dimension2DImpl(double Width, double Height)
    {
        SetSize(Width, Height);
    }

    /// <summary>Sets the size.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    public void SetSize(double Width, double Height)
    {
        width = Width;
        height = Height;
    }

    /// <summary>Sets the size from a dimension.</summary>
    /// <param name="dim">The dimension (Java <c>java.awt.Dimension</c>).</param>
    public void SetSize(DimensionSpec dim)
    {
        width = dim.GetWidth();
        height = dim.GetHeight();
    }

    /// <summary>Adds a size below the existing one, widening if necessary.</summary>
    /// <param name="dWidth">The width to use if it is larger than the current width.</param>
    /// <param name="dHeight">The height to add.</param>
    public void AddBelow(double dWidth, double dHeight)
    {
        if (width < dWidth)
        {
            width = dWidth;
        }

        height += dHeight;
    }

    /// <summary>Adds a dimension below the existing one.</summary>
    /// <param name="dim">The dimension to add (Java <c>java.awt.Dimension</c>).</param>
    public void AddBelow(DimensionSpec dim)
    {
        // Java reads dim.width / dim.height (the int fields), not getWidth()/getHeight().
        AddBelow(dim.Width, dim.Height);
    }

    /// <summary>Rounds the width and height up to the next integer value.</summary>
    public void RoundUp()
    {
        width = Math.Ceiling(width);
        height = Math.Ceiling(height);
    }

    /// <summary>Gets the width.</summary>
    /// <returns>The width.</returns>
    public double GetWidth() => width;

    /// <summary>Gets the height.</summary>
    /// <returns>The height.</returns>
    public double GetHeight() => height;

    /// <summary>Hash code, as in Java (the two double bit patterns combined).</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        long bits = BitConverter.DoubleToInt64Bits(width);
        bits ^= BitConverter.DoubleToInt64Bits(height) * 31;
        return (int)bits ^ (int)(bits >> 32);
    }

    /// <summary>Compares width/height with another 2D dimension.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns><see langword="true"/> when the width and height are the same.</returns>
    public override bool Equals(object? obj)
    {
        // Java tests obj instanceof Dimension2D, which covers both Dimension2DImpl and java.awt.Dimension; the port
        // represents the latter as DimensionSpec.
        if (obj is Dimension2DImpl impl)
        {
            return impl.GetWidth() == width && impl.GetHeight() == height;
        }

        if (obj is DimensionSpec spec)
        {
            return spec.GetWidth() == width && spec.GetHeight() == height;
        }

        return false;
    }

    /// <summary>String representation.</summary>
    /// <returns>The info.</returns>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("Dimension2D[w=").Append(width.ToString(CultureInfo.InvariantCulture))
            .Append(",h=").Append(height.ToString(CultureInfo.InvariantCulture)).Append(']');
        return sb.ToString();
    }
}
