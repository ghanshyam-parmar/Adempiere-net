using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// Column descriptor for the mini-grid (header, SQL expression, value type, key-pair SQL).
/// Port of <c>org.compiere.minigrid.ColumnInfo</c>.
/// </summary>
/// <remarks>
/// Substitutions: <c>Class&lt;?&gt;</c> → <see cref="Type"/>, and the Swing <c>GridField</c> attachment is typed
/// <see cref="object"/> because <c>GridField</c> is not ported.
/// </remarks>
public class ColumnInfo
{
    private string? m_colHeader;
    private string? m_colSQL;
    private Type? m_colClass;
    private bool m_readOnly;
    private bool m_colorColumn;
    private string m_keyPairColSQL = "";
    private int m_DisplayType;
    private bool m_isVisible;
    private int m_colWidth = -1;
    private object? m_gridField;

    /// <summary>Creates a read-only column.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass)
        : this(colHeader, colSQL, colClass, true, false, null)
    {
    }

    /// <summary>Creates a column.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, bool readOnly)
        : this(colHeader, colSQL, colClass, readOnly, false, null)
    {
    }

    /// <summary>Creates a read-only column with a key-pair SQL.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, string? keyPairColSQL)
        : this(colHeader, colSQL, colClass, true, false, keyPairColSQL)
    {
    }

    /// <summary>Creates a column with a key-pair SQL.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, string? keyPairColSQL, bool readOnly)
        : this(colHeader, colSQL, colClass, readOnly, false, keyPairColSQL)
    {
    }

    /// <summary>Creates a column.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, bool readOnly, bool colorColumn,
        string? keyPairColSQL)
        : this(colHeader, colSQL, colClass, 0, readOnly, colorColumn, keyPairColSQL, true)
    {
    }

    /// <summary>Creates a column with a display type.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, int displayType, bool readOnly,
        bool colorColumn, string? keyPairColSQL)
        : this(colHeader, colSQL, colClass, displayType, readOnly, colorColumn, keyPairColSQL, true)
    {
    }

    /// <summary>Creates a column with a display type and visibility.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, int displayType, bool readOnly,
        bool colorColumn, string? keyPairColSQL, bool visible)
    {
        SetColHeader(colHeader);
        SetColSQL(colSQL);
        SetColClass(colClass);
        SetReadOnly(readOnly);
        SetColorColumn(colorColumn);
        SetKeyPairColSQL(keyPairColSQL);
        SetDisplayType(displayType);
        SetVisibility(visible);
    }

    /// <summary>Creates a column with an explicit width.</summary>
    public ColumnInfo(string? colHeader, string? colSQL, Type? colClass, bool readOnly, bool colorColumn,
        string? keyPairColSQL, int colWidth)
    {
        SetColHeader(colHeader);
        SetColSQL(colSQL);
        SetColClass(colClass);
        SetReadOnly(readOnly);
        SetColorColumn(colorColumn);
        SetKeyPairColSQL(keyPairColSQL);
        m_colWidth = colWidth;
    }

    /// <summary>The configured column width, or -1.</summary>
    public int GetColWidth() => m_colWidth;

    /// <summary>Sets the column width.</summary>
    public void SetColWidth(int colWidth) => m_colWidth = colWidth;

    /// <summary>The value type.</summary>
    public Type? GetColClass() => m_colClass;

    /// <summary>The header text.</summary>
    public string? GetColHeader() => m_colHeader;

    /// <summary>The SQL expression.</summary>
    public string? GetColSQL() => m_colSQL;

    /// <summary>Whether the column is read-only.</summary>
    public bool IsReadOnly() => m_readOnly;

    /// <summary>Sets the value type.</summary>
    public void SetColClass(Type? colClass) => m_colClass = colClass;

    /// <summary>Sets the header (removing a single '&amp;' mnemonic marker, as Java does).</summary>
    public void SetColHeader(string? colHeader)
    {
        m_colHeader = colHeader;
        if (colHeader is not null)
        {
            var index = colHeader.IndexOf('&');
            if (index != -1)
            {
                m_colHeader = colHeader[..index] + colHeader[(index + 1)..];
            }
        }
    }

    /// <summary>Sets the SQL expression.</summary>
    public void SetColSQL(string? colSQL) => m_colSQL = colSQL;

    /// <summary>Sets whether the column is read-only.</summary>
    public void SetReadOnly(bool readOnly) => m_readOnly = readOnly;

    /// <summary>Sets whether this is the colour column.</summary>
    public void SetColorColumn(bool colorColumn) => m_colorColumn = colorColumn;

    /// <summary>Whether this is the colour column.</summary>
    public bool IsColorColumn() => m_colorColumn;

    /// <summary>Sets the key-pair SQL.</summary>
    public void SetKeyPairColSQL(string? keyPairColSQL) => m_keyPairColSQL = keyPairColSQL ?? "";

    /// <summary>The key-pair SQL.</summary>
    public string GetKeyPairColSQL() => m_keyPairColSQL;

    /// <summary>Whether the column has a key-pair SQL.</summary>
    public bool IsKeyPairCol() => m_keyPairColSQL.Length > 0;

    /// <summary>Sets the display type.</summary>
    public void SetDisplayType(int displayType) => m_DisplayType = displayType;

    /// <summary>The display type.</summary>
    public int GetDisplayType() => m_DisplayType;

    /// <summary>Sets the visibility.</summary>
    public void SetVisibility(bool isVisible) => m_isVisible = isVisible;

    /// <summary>The visibility.</summary>
    public bool GetVisibility() => m_isVisible;

    /// <summary>The attached grid field (Swing type not ported).</summary>
    public object? GetGridField() => m_gridField;

    /// <summary>Attaches a grid field.</summary>
    public void SetGridField(object? gridField) => m_gridField = gridField;
}
