using System.Globalization;

namespace Compiere.Apps;

/// <summary>
/// Grid column edited through a date picker â€” the WinForms counterpart of Java's <c>VDate</c> field editor: the cell value is a
/// <see cref="DateTime"/> and editing opens a <see cref="DateTimePicker"/> over the cell.
/// </summary>
public sealed class DatePickerColumn : DataGridViewColumn
{
    /// <summary>Creates the column with a <see cref="DatePickerCell"/>.</summary>
    public DatePickerColumn()
        : base(new DatePickerCell())
    {
    }
}

/// <summary>The cell of a <see cref="DatePickerColumn"/> (ValueType <see cref="DateTime"/>).</summary>
public sealed class DatePickerCell : DataGridViewTextBoxCell
{
    /// <inheritdoc />
    public override Type EditType => typeof(DatePickerEditingControl);

    /// <inheritdoc />
    public override Type ValueType => typeof(DateTime);

    /// <inheritdoc />
    public override object DefaultNewRowValue => DateTime.Today;

    /// <inheritdoc />
    public override void InitializeEditingControl(int rowIndex, object? initialFormattedValue, DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);
        if (DataGridView?.EditingControl is DatePickerEditingControl picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern;
            picker.Value = Value is DateTime value ? value : DateTime.Today;
        }
    }
}

/// <summary>The editing control of a <see cref="DatePickerCell"/> (Java <c>VDate</c>'s date picker).</summary>
public sealed class DatePickerEditingControl : DateTimePicker, IDataGridViewEditingControl
{
    private DataGridView? m_grid;
    private bool m_valueChanged;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public DataGridView EditingControlDataGridView
    {
        get => m_grid!;
        set => m_grid = value;
    }

    /// <inheritdoc />
    public object EditingControlFormattedValue
    {
        get => Value.ToString("d", CultureInfo.CurrentCulture);
        set
        {
            if (value is string text && DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out var parsed))
            {
                Value = parsed;
            }
        }
    }

    /// <inheritdoc />
    public int EditingControlRowIndex { get; set; }

    /// <inheritdoc />
    public bool EditingControlValueChanged
    {
        get => m_valueChanged;
        set => m_valueChanged = value;
    }

    /// <inheritdoc />
    public bool RepositionEditingControlOnValueChange => false;

    /// <inheritdoc />
    public Cursor EditingPanelCursor => base.Cursor;

    /// <inheritdoc />
    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context) => EditingControlFormattedValue;

    /// <inheritdoc />
    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle dataGridViewCellStyle)
    {
        ArgumentNullException.ThrowIfNull(dataGridViewCellStyle);
        Font = dataGridViewCellStyle.Font;
        CalendarForeColor = dataGridViewCellStyle.ForeColor;
        CalendarMonthBackground = dataGridViewCellStyle.BackColor;
    }

    /// <inheritdoc />
    public bool EditingControlWantsInputKey(Keys keyData, bool dataGridViewWantsInputKey)
    {
        switch (keyData & Keys.KeyCode)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
                return true;
            default:
                return !dataGridViewWantsInputKey;
        }
    }

    /// <inheritdoc />
    public void PrepareEditingControlForEdit(bool selectAll)
    {
    }

    /// <inheritdoc />
    protected override void OnValueChanged(EventArgs eventargs)
    {
        base.OnValueChanged(eventargs);
        m_valueChanged = true;
        m_grid?.NotifyCurrentCellDirty(true);
    }
}