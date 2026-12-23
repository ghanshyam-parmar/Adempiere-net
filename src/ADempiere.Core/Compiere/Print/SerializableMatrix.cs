namespace Compiere.Print;

/// <summary>
/// Row-matrix abstraction used by <see cref="PrintData"/>.
/// Port of <c>org.compiere.print.SerializableMatrix</c>.
/// </summary>
/// <typeparam name="T">The row element type.</typeparam>
public interface SerializableMatrix<T>
{
    /// <summary>Appends a row.</summary>
    void AddRow(List<T> data);

    /// <summary>Selects a row by index.</summary>
    bool SetRowIndex(int row);

    /// <summary>Selects the next row.</summary>
    bool SetRowNext();

    /// <summary>The number of rows.</summary>
    int GetRowCount();

    /// <summary>The current row index.</summary>
    int GetRowIndex();

    /// <summary>The current row, or <see langword="null"/>.</summary>
    List<T>? GetRowData();

    /// <summary>Replaces the current row.</summary>
    void SetRowData(List<T> data);
}
