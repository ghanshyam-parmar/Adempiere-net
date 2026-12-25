using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Substitute for <c>org.adempiere.webui.editor.WEditor</c> (the editor package is a later zkwebui package): the two members the binder reads.
/// </summary>
public interface IWEditor
{
    /// <summary>Java <c>WEditor.getGridField()</c>.</summary>
    GridField? GetGridField();

    /// <summary>Java <c>WEditor.isReadWrite()</c>.</summary>
    bool IsReadWrite();
}

/// <summary>
/// Port of <c>org.adempiere.webui.util.GridTabDataBinder</c> (216 J): the ValueChangeListener that writes an editor's value into the GridTab's
/// GridTable (callout for S_ResourceAssignment_ID, multi-ID record cloning).
/// </summary>
/// <remarks>
/// Java implements <c>org.adempiere.exceptions.ValueChangeListener</c>; the port implements the ported webui <see cref="ValueChangeListener"/>
/// (same getters: getSource/getPropertyName/getNewValue/getOldValue). <c>WEditor</c> is an <see cref="IWEditor"/> (grid field + IsReadWrite).
/// </remarks>
public class GridTabDataBinder : ValueChangeListener
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(GridTabDataBinder));

    private readonly GridTab gridTab;

    /// <summary>Creates the binder for a tab (Java ctor).</summary>
    public GridTabDataBinder(GridTab gridTab)
    {
        this.gridTab = gridTab;
    }

    /// <summary>Handles a value change (Java <c>valueChange</c>).</summary>
    public void valueChange(ValueChangeEvent e)
    {
        if (gridTab.IsProcessed())       //  only active records
        {
            var source = e.getSource();
            if (source is IWEditor editor)
            {
                var gridField = editor.GetGridField();
                if (gridField is not null)
                {
                    if (!gridField.IsEditable(true))
                    {
                        Log.Config("(" + gridTab + ") " + e.getPropertyName());
                        return;
                    }
                }
                else if (!editor.IsReadWrite())
                {
                    Log.Config("(" + gridTab + ") " + e.getPropertyName());
                    return;
                }
            }
            else
            {
                Log.Config("(" + gridTab + ") " + e.getPropertyName());
                return;
            }
        }

        Log.Config("(" + gridTab + ") " + e.getPropertyName() + "=" + e.getNewValue() + " (" + e.getOldValue() + ")");

        //  Get Row/Col Info
        var mTable = gridTab.GetTableModel();
        var row = gridTab.GetCurrentRow();
        var col = mTable.FindColumn(e.getPropertyName());

        if (e.getNewValue() is null && e.getOldValue() is not null && e.getOldValue()!.ToString()!.Length > 0)
        {
            //	some editors return "" instead of null
            mTable.SetValueAt(e.getNewValue(), row, col);
        }
        else
        {
            var newValue = e.getNewValue();
            int[]? newValues = null;
            if (newValue is int[] integers)
            {
                newValues = integers;
                newValue = newValues[0];
                if (newValues.Length > 1)
                {
                    newValues = newValues.Skip(1).ToArray();
                }
                else
                {
                    newValues = null;
                }
            }
            else if (newValue is object[])
            {
                Log.Severe("Multiple values can only be processed for IDs (Integer)");
                throw new ArgumentException("Multiple Selection values not available for this field. " + e.getPropertyName());
            }

            mTable.SetValueAt(newValue, row, col);

            //  Force Callout
            if (e.getPropertyName() == "S_ResourceAssignment_ID")
            {
                var mField = gridTab.GetField(col);
                if (mField is not null && !string.IsNullOrEmpty(mField.GetCallout()))
                {
                    gridTab.ProcessFieldChange(mField);     //  Dependencies & Callout
                }
            }

            if (newValues is { Length: > 0 })
            {
                // Save data, since record need to be used for generating clones.
                if (!gridTab.DataSave(false))
                {
                    throw new InvalidOperationException("SaveError");
                }

                // Retrieve the current record ID
                var recordId = gridTab.GetKeyID(gridTab.GetCurrentRow());
                var trx = Trx.Get(Trx.CreateTrxName(), true);
                trx?.Start();
                try
                {
                    SaveMultipleRecords(Env.GetCtx(), gridTab.GetTableName(), e.getPropertyName(), recordId, newValues, trx?.TrxName);
                    trx?.Commit();
                    gridTab.DataRefreshAll();
                }
                catch (Exception exception)
                {
                    trx?.Rollback();
                    Log.Severe(exception.Message);
                    throw;
                }
                finally
                {
                    trx?.Close();
                }
            }
        }
    }

    /// <summary>Clones the record per selected ID and saves it (Java <c>saveMultipleRecords</c>).</summary>
    protected void SaveMultipleRecords(IDictionary<string, object?> ctx, string? tableName, string? columnName,
        int recordId, int[]? values, string? trxName)
    {
        if (values is null)
        {
            return;
        }

        var oldRow = gridTab.GetCurrentRow();
        var lineField = gridTab.GetField("Line");
        for (var i = 0; i < values.Length; i++)
        {
            if (!gridTab.DataNew(true))
            {
                throw new InvalidOperationException("Could not clone tab");
            }

            _ = gridTab.SetValue(columnName, values[i]);
            if (lineField is not null)
            {
                _ = gridTab.SetValue(lineField, 0);
            }

            if (!gridTab.DataSave(false))
            {
                throw new InvalidOperationException("Could not update tab");
            }

            gridTab.SetCurrentRow(oldRow);
        }
    }
}




