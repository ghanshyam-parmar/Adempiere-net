using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Base class of the lookup (combo-box / search) implementations.
/// Port of <c>org.compiere.model.Lookup</c>.
/// </summary>
/// <remarks>
/// Documented substitutions: Java extends <c>javax.swing.AbstractListModel</c> and implements
/// <c>MutableComboBoxModel</c>; the port keeps the same data/selection API but replaces the Swing notifications
/// (<c>fireContentsChanged</c>/<c>fireIntervalAdded</c>/<c>fireIntervalRemoved</c>) with the
/// <see cref="ContentsChanged"/> event. No Swing types are referenced.
/// </remarks>
public abstract class Lookup
{
    /// <summary>The data of the lookup.</summary>
    protected List<object?> p_data = [];

    private object? m_selectedObject;
    private object?[]? m_tempData;
    private readonly int m_displayType;
    private readonly int m_WindowNo;
    private bool m_mandatory;
    private bool m_loaded;

    /// <summary>The logger.</summary>
    protected readonly CLogger Log = CLogger.GetCLogger(typeof(Lookup));

    /// <summary>Creates a lookup.</summary>
    protected Lookup(int displayType, int windowNo)
    {
        m_displayType = displayType;
        m_WindowNo = windowNo;
    }

    /// <summary>Raised when the lookup contents change (Swing list-model notification substitute).</summary>
    public event EventHandler? ContentsChanged;

    /// <summary>The display type.</summary>
    public int GetDisplayType() => m_displayType;

    /// <summary>The window number.</summary>
    public int GetWindowNo() => m_WindowNo;

    /// <summary>Selects an item (only when it is part of the data).</summary>
    public void SetSelectedItem(object? anObject)
    {
        if ((m_selectedObject is not null && !m_selectedObject.Equals(anObject))
            || (m_selectedObject is null && anObject is not null))
        {
            if (p_data.Contains(anObject) || anObject is null)
            {
                m_selectedObject = anObject;
            }
            else
            {
                m_selectedObject = null;
                Log.Fine(GetColumnName() + ": setSelectedItem - Set to NULL");
            }

            FireContentsChanged();
        }
    }

    /// <summary>The selected item.</summary>
    public object? GetSelectedItem() => m_selectedObject;

    /// <summary>The number of elements.</summary>
    public int GetSize() => p_data.Count;

    /// <summary>The element at an index.</summary>
    public object? GetElementAt(int index) => p_data[index];

    /// <summary>The index of an element, or -1.</summary>
    public int GetIndexOf(object? anObject) => p_data.IndexOf(anObject!);

    /// <summary>Appends an element.</summary>
    public void AddElement(object? anObject)
    {
        p_data.Add(anObject);
        FireIntervalAdded();
        if (p_data.Count == 1 && m_selectedObject is null && anObject is not null)
        {
            SetSelectedItem(anObject);
        }
    }

    /// <summary>Inserts an element at an index.</summary>
    public void InsertElementAt(object? anObject, int index)
    {
        p_data.Insert(index, anObject);
        FireIntervalAdded();
    }

    /// <summary>Removes the element at an index, moving the selection as Java does.</summary>
    public void RemoveElementAt(int index)
    {
        if (ReferenceEquals(GetElementAt(index), m_selectedObject))
        {
            if (index == 0)
            {
                SetSelectedItem(GetSize() == 1 ? null : GetElementAt(index + 1));
            }
            else
            {
                SetSelectedItem(GetElementAt(index - 1));
            }
        }

        p_data.RemoveAt(index);
        FireIntervalRemoved();
    }

    /// <summary>Removes an element.</summary>
    public void RemoveElement(object? anObject)
    {
        var index = p_data.IndexOf(anObject!);
        if (index != -1)
        {
            RemoveElementAt(index);
        }
    }

    /// <summary>Removes all elements.</summary>
    public void RemoveAllElements()
    {
        if (p_data.Count > 0)
        {
            p_data.Clear();
            m_selectedObject = null;
            FireIntervalRemoved();
        }

        m_loaded = false;
    }

    /// <summary>Appends a value/name pair.</summary>
    public void Put(string? key, string? value) => AddElement(new ValueNamePair(key, value));

    /// <summary>Appends a key/name pair.</summary>
    public void Put(int key, string? value) => AddElement(new KeyNamePair(key, value));

    /// <summary>Fills the lookup data.</summary>
    public void FillComboBox(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        var startTime = Environment.TickCount64;
        m_loaded = false;
        // Save current data.
        if (temporary)
        {
            var size = p_data.Count;
            m_tempData = new object?[size];
            p_data.CopyTo(m_tempData);
        }

        var obj = m_selectedObject;
        p_data.Clear();

        // May cause delay *** the actual work ***.
        p_data = GetData(mandatory, onlyValidated, onlyActive, temporary);

        // Selected object changed.
        if (!Equals(obj, m_selectedObject))
        {
            Log.Finest(GetColumnName() + ": SelectedValue Changed=" + obj + "->" + m_selectedObject);
            obj = m_selectedObject;
        }

        // Commented out in Java because of bug [ 2053140 ] Mandatory lookup fields autofilled (badly).
        m_loaded = true;
        FireContentsChanged();
        if (p_data.Count == 0)
        {
            Log.Fine(GetColumnName() + ": #0 - ms=" + (Environment.TickCount64 - startTime));
        }
        else
        {
            Log.Fine(GetColumnName() + ": #" + p_data.Count + " - ms=" + (Environment.TickCount64 - startTime));
        }
    }

    /// <summary>Fills the lookup data, optionally restoring the previously saved data.</summary>
    public void FillComboBox(bool restore)
    {
        if (restore && m_tempData is not null)
        {
            var obj = m_selectedObject;
            p_data.Clear();
            // Restore old data.
            p_data = new List<object?>(m_tempData.Length);
            foreach (var temp in m_tempData)
            {
                p_data.Add(temp);
            }

            m_tempData = null;

            // If nothing selected, select first.
            obj ??= p_data.Count > 0 ? p_data[0] : null;
            SetSelectedItem(obj);

            FireContentsChanged();
            return;
        }

        FillComboBox(IsMandatory(), true, true, false);
    }

    /// <summary>The display string of a key.</summary>
    public abstract string? GetDisplay(object? key);

    /// <summary>The key/name pair of a key.</summary>
    public abstract NamePair? Get(object? key);

    /// <summary>The lookup data.</summary>
    public abstract List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary);

    /// <summary>The (key) column name.</summary>
    public abstract string? GetColumnName();

    /// <summary>Whether a key is present.</summary>
    public abstract bool ContainsKey(object? key);

    /// <summary>Refreshes the lookup (0 in the base class).</summary>
    public int Refresh() => 0;

    /// <summary>Whether the lookup is validated.</summary>
    public bool IsValidated() => true;

    /// <summary>The validation message.</summary>
    public string GetValidation() => "";

    /// <summary>Whether the lookup contains inactive records.</summary>
    public bool HasInactive() => false;

    /// <summary>The zoom target (0 in the base class).</summary>
    public int GetZoom() => 0;

    /// <summary>The zoom target for a query (0 in the base class).</summary>
    public int GetZoom(MQuery? query) => 0;

    /// <summary>The zoom query (null in the base class).</summary>
    public MQuery? GetZoomQuery() => null;

    /// <summary>Direct (uncached) lookup of a key.</summary>
    public virtual NamePair? GetDirect(object? key, bool saveInCache, bool cacheLocal) => Get(key);

    /// <summary>Disposes the lookup data.</summary>
    public void Dispose()
    {
        p_data.Clear();
        p_data = null!;
        m_selectedObject = null;
        m_tempData = null;
        m_loaded = false;
    }

    /// <summary>Called when loading completes.</summary>
    public void LoadComplete()
    {
    }

    /// <summary>Sets the mandatory flag.</summary>
    public void SetMandatory(bool flag) => m_mandatory = flag;

    /// <summary>Whether the lookup is mandatory.</summary>
    public bool IsMandatory() => m_mandatory;

    /// <summary>Whether the lookup has been loaded.</summary>
    public bool IsLoaded() => m_loaded;

    /// <summary>The info-factory class name.</summary>
    public string GetInfoFactoryClass() => "";

    /// <summary>The info-panel factory class name.</summary>
    public string GetInfoPanelFactoryClass() => "";

    private void FireContentsChanged() => ContentsChanged?.Invoke(this, EventArgs.Empty);

    private void FireIntervalAdded() => ContentsChanged?.Invoke(this, EventArgs.Empty);

    private void FireIntervalRemoved() => ContentsChanged?.Invoke(this, EventArgs.Empty);
}
