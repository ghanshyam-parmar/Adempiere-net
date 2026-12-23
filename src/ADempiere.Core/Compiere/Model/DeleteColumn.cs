namespace Compiere.Model;

/// <summary>
/// Selectable record id used by delete dialogs.
/// Port of <c>org.compiere.minigrid.DeleteColumn</c>.
/// </summary>
public class DeleteColumn
{
    private bool m_selected;
    private int m_record_ID;

    /// <summary>Creates a selectable id.</summary>
    public DeleteColumn(int recordId)
        : this((int?)recordId)
    {
    }

    /// <summary>Creates a selectable id from a nullable value.</summary>
    public DeleteColumn(int? recordId)
    {
        SetRecord_ID(recordId ?? 0);
        SetSelected(false);
    }

    /// <summary>Sets the selected flag.</summary>
    public void SetSelected(bool selected) => m_selected = selected;

    /// <summary>Whether the row is selected.</summary>
    public bool IsSelected() => m_selected;

    /// <summary>Sets the record id.</summary>
    public void SetRecord_ID(int recordId) => m_record_ID = recordId;

    /// <summary>The record id.</summary>
    public int GetRecord_ID() => m_record_ID;

    /// <inheritdoc />
    public override string ToString() => "DeleteColumn - ID=" + m_record_ID + ", Selected=" + m_selected;
}
