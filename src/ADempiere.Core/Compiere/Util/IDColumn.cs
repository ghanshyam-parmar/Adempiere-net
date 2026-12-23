namespace Compiere.Util;

/// <summary>
/// Selectable record id (grid selection column).
/// Port of <c>org.compiere.minigrid.IDColumn</c>.
/// </summary>
public class IDColumn
{
    private bool m_selected;
    private int? m_record_ID;

    /// <summary>Creates a selectable id.</summary>
    public IDColumn(int recordId)
    {
        SetRecord_ID(recordId);
        SetSelected(false);
    }

    /// <summary>Creates a selectable id from a nullable one.</summary>
    public IDColumn(int? recordId)
    {
        SetRecord_ID(recordId);
        SetSelected(false);
    }

    /// <summary>Sets the selected flag.</summary>
    public void SetSelected(bool selected) => m_selected = selected;

    /// <summary>Whether the row is selected.</summary>
    public bool IsSelected() => m_selected;

    /// <summary>Sets the record id.</summary>
    public void SetRecord_ID(int? recordId) => m_record_ID = recordId;

    /// <summary>The record id.</summary>
    public int? GetRecord_ID() => m_record_ID;

    /// <inheritdoc />
    public override string ToString() => "IDColumn[ID=" + m_record_ID + ",Selected=" + m_selected + "]";
}
