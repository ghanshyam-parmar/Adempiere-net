using System.Text;

namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// An immutable path from the root of a tree down to a node.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> This is the companion type that replaces <c>javax.swing.tree.TreePath</c> (a Swing
/// type that cannot be referenced). It is declared in this folder because the checking model, the checking modes,
/// the renderer and the tree all exchange paths.
/// </para>
/// <para>
/// Java semantics are preserved where they are observable by the checking algorithms: a path is a sequence of plain
/// <see cref="object"/> node references, equality is element-wise (Java <c>TreePath.equals</c>), and the hash code is
/// cached so a <see cref="HashSet{T}"/> of paths behaves exactly like the Java <c>HashSet&lt;TreePath&gt;</c> used by
/// <see cref="DefaultTreeCheckingModel"/>.
/// </para>
/// <para>
/// Omitted Java members: <c>isDescendant</c> and the deprecated constructors' extra guards. Nothing in this library
/// uses them.
/// </para>
/// </remarks>
public sealed class TreePath : IEquatable<TreePath>
{
    private readonly object?[] m_path;
    private readonly int m_hashCode;

    /// <summary>
    /// Creates a path with a single component, usually the root of a tree (Java <c>TreePath(Object)</c>). Java throws
    /// <c>IllegalArgumentException</c> for a null component, so this constructor throws as well.
    /// </summary>
    /// <param name="lastPathComponent">The only component of the path.</param>
    public TreePath(object? lastPathComponent)
    {
        if (lastPathComponent is null)
        {
            throw new ArgumentException("path in TreePath must be non null.", nameof(lastPathComponent));
        }

        m_path = [lastPathComponent];
        m_hashCode = ComputeHashCode();
    }

    /// <summary>Creates a path from an ordered component array (Java <c>TreePath(Object[])</c>).</summary>
    /// <param name="path">The components, root first; the array is copied.</param>
    public TreePath(object?[] path)
    {
        ArgumentNullException.ThrowIfNull(path);
        m_path = (object?[])path.Clone();
        m_hashCode = ComputeHashCode();
    }

    /// <summary>Creates a path by appending a child to a parent path (Java <c>TreePath(TreePath, Object)</c>).</summary>
    /// <param name="parent">The parent path.</param>
    /// <param name="child">The child component to append.</param>
    public TreePath(TreePath parent, object? child)
    {
        ArgumentNullException.ThrowIfNull(parent);
        m_path = new object?[parent.m_path.Length + 1];
        Array.Copy(parent.m_path, m_path, parent.m_path.Length);
        m_path[^1] = child;
        m_hashCode = ComputeHashCode();
    }

    /// <summary>The node the path ends at (Java <c>getLastPathComponent</c>).</summary>
    public object? GetLastPathComponent() => m_path[^1];

    /// <summary>The number of components, i.e. the depth of the node below the root (Java <c>getPathCount</c>).</summary>
    public int GetPathCount() => m_path.Length;

    /// <summary>The component at an index, root first (Java <c>getPathComponent</c>).</summary>
    public object? GetPathComponent(int index) => m_path[index];

    /// <summary>The ordered components as a defensive copy (Java <c>getPath</c>).</summary>
    public object?[] GetPath() => (object?[])m_path.Clone();

    /// <summary>The path of the parent node, or <c>null</c> for the root (Java <c>getParentPath</c>).</summary>
    public TreePath? GetParentPath()
    {
        if (m_path.Length <= 1)
        {
            return null;
        }

        var parent = new object?[m_path.Length - 1];
        Array.Copy(m_path, parent, parent.Length);
        return new TreePath(parent);
    }

    /// <summary>Appends a child component and returns the new path (Java <c>pathByAddingChild</c>).</summary>
    /// <param name="child">The child component.</param>
    public TreePath PathByAddingChild(object? child) => new(this, child);

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is TreePath other && Equals(other);

    /// <summary>Element-wise equality, exactly Java's <c>TreePath.equals</c>.</summary>
    /// <param name="other">The other path.</param>
    public bool Equals(TreePath? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (m_path.Length != other.m_path.Length)
        {
            return false;
        }

        for (int i = 0; i < m_path.Length; i++)
        {
            if (!EqualityComparer<object?>.Default.Equals(m_path[i], other.m_path[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public override int GetHashCode() => m_hashCode;

    /// <inheritdoc />
    public override string ToString()
    {
        if (m_path.Length == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        builder.Append(m_path[0]?.ToString());
        for (int i = 1; i < m_path.Length; i++)
        {
            builder.Append(", ");
            builder.Append(m_path[i]?.ToString());
        }

        return builder.ToString();
    }

    private int ComputeHashCode()
    {
        var hash = new HashCode();
        foreach (object? component in m_path)
        {
            hash.Add(component);
        }

        return hash.ToHashCode();
    }
}
