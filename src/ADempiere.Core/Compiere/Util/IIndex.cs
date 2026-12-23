namespace Compiere.Util;

/// <summary>
/// Index generation contract for documentation converters.
/// Port of <c>org.adam.utils.IIndex</c>.
/// </summary>
public interface IIndex
{
    /// <summary>Adds a group entry to the index.</summary>
    void AddGroup(string? title, string? name, int margin);

    /// <summary>Adds the tree definition (max depth, numbered).</summary>
    void AddTreeDefinition(int maxdepth, bool isnumbered);

    /// <summary>Adds an index entry.</summary>
    void AddIndex(string? title, string? name, string? folder, int margin);
}
