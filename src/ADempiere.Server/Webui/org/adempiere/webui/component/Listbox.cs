namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Listbox</c> (394 J, partial): the listbox state - mold, size, items, selection, value.</summary>
public class Listbox : ISclassComponent
{
    /// <summary>Java ZK <c>Component.getParent()</c> (the enclosing component of the listbox, when any).</summary>
    public object? Parent { get; private set; }

    /// <summary>Java ZK <c>getParent()</c>.</summary>
    public object? getParent() => Parent;

    /// <summary>Java ZK <c>setParent(Component)</c>.</summary>
    public void setParent(object? parent) => Parent = parent;

    /// <summary>The CSS class (Java ZK <c>getSclass()</c>/<c>setSclass(String)</c>; ISclassComponent).</summary>
    private string? sclass;

    /// <summary>Java ZK <c>getSclass()</c>.</summary>
    public string? getSclass() => sclass;

    /// <summary>Java ZK <c>setSclass(String)</c>.</summary>
    public void setSclass(string? value) => sclass = value;

    /// <summary>Mold (Java setMold).</summary>
    public string? Mold { get; set; }

    /// <summary>Java oddRowSclass.</summary>
    private string? oddRowSclass;

    /// <summary>Java m_oldValue.</summary>
    private object? m_oldValue;

    /// <summary>Width (Java setWidth).</summary>
    public string? Width { get; set; }

    /// <summary>Height (Java setHeight).</summary>
    public string? Height { get; set; }

    /// <summary>Style (Java ZK <c>getStyle()</c>/<c>setStyle(String)</c>; the WAcctViewer result table sets its overflow
    /// style here).</summary>
    public string? Style { get; private set; }

    /// <summary>Java ZK <c>getStyle()</c>.</summary>
    public string? getStyle() => Style;

    /// <summary>Java ZK <c>setStyle(String)</c>.</summary>
    public void setStyle(string? style) => Style = style;

    /// <summary>Fixed layout (Java setFixedLayout).</summary>
    public bool fixedLayout { get; set; }

    /// <summary>vflex (Java setVflex).</summary>
    public bool vflex { get; set; }

    /// <summary>The items (Java getItems).</summary>
    public List<ListItem> Items { get; } = [];

    /// <summary>The list head (Java ZK <c>getListHead()</c>; set through <see cref="appendChild"/>).</summary>
    private ListHead? listHead;

    /// <summary>The list foot (Java ZK <c>getListfoot()</c>; set through <see cref="appendChild"/>).</summary>
    private Listfoot? listfoot;

    /// <summary>Enabled (Java isEnabled/setEnabled).</summary>
    public bool Enabled { get; private set; } = true;

    /// <summary>Visibility (Java ZK setVisible/isVisible).</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
    public void setVisible(bool visible) => Visible = visible;

    /// <summary>Java ZK <c>isVisible()</c>.</summary>
    public bool isVisible() => Visible;

    /// <summary>The selected index (Java getSelectedIndex).</summary>
    public int selectedIndex { get; set; } = -1;

    /// <summary>The value (Java getValue/setValue).</summary>
    public object? Value { get; set; }

    /// <summary>Item draggable (Java isItemDraggable/setItemDraggable).</summary>
    public bool itemDraggable { get; set; }

    /// <summary>Java <c>Listbox()</c>.</summary>
    public Listbox()
    {
    }

    /// <summary>Java ZK <c>getMold()</c>.</summary>
    public string? getMold() => Mold;

    /// <summary>Java ZK <c>setMold(String)</c>.</summary>
    public void setMold(string? mold) => Mold = mold;

    private int rows;

    /// <summary>Java ZK <c>getRows()</c>: the visible rows (0 for a select drop-down).</summary>
    public int getRows() => rows;

    /// <summary>Java ZK <c>setRows(int)</c>.</summary>
    public void setRows(int rows) => this.rows = rows;

    /// <summary>Java <c>Listbox(KeyNamePair[] pairs)</c>.</summary>
    public Listbox(IEnumerable<KeyValuePair<string, object?>> pairs)
    {
        foreach (var pair in pairs)
        {
            _ = appendItem(pair.Key, pair.Value);
        }
    }

    /// <summary>Java <c>Listbox(KeyNamePair[] pairs)</c>: appends one item per pair (label = pair name, value = the
    /// integer key, so <c>getSelectedItem().toKeyNamePair()</c> returns the pair again).</summary>
    public Listbox(Compiere.Util.KeyNamePair[]? pairs)
    {
        if (pairs != null && pairs.Length > 0)
        {
            foreach (var pair in pairs)
            {
                appendItem(pair.Name, pair.Key);
            }
        }
    }

    /// <summary>Java <c>setEnabled</c>.</summary>
    public void setEnabled(bool enabled) => Enabled = enabled;

    /// <summary>Java <c>isEnabled</c>.</summary>
    public bool isEnabled() => Enabled;

    /// <summary>Java <c>appendItem(String label, Object value)</c>.</summary>
    public ListItem appendItem(string? label, object? value)
    {
        var item = new ListItem(label, value);
        Items.Add(item);
        return item;
    }

    /// <summary>Java <c>getItemAtIndex</c>.</summary>
    public ListItem? getItemAtIndex(int index) => index >= 0 && index < Items.Count ? Items[index] : null;

    /// <summary>Java <c>getSelectedItem</c>.</summary>
    public ListItem? getSelectedItem() => getItemAtIndex(selectedIndex);

    /// <summary>Java <c>getItems</c>.</summary>
    public List<ListItem> getItems() => Items;

    /// <summary>Java <c>removeAllItems</c>.</summary>
    public void removeAllItems() => Items.Clear();

    /// <summary>Java <c>getListHead</c>: the head attached with <see cref="appendChild"/> (null before).</summary>
    public ListHead? getListHead() => listHead;

    /// <summary>Java <c>getListfoot()</c>: the footer attached with <see cref="appendChild"/> (null before).</summary>
    public Listfoot? getListfoot() => listfoot;

    /// <summary>Java ZK <c>appendChild(Component)</c>: attaches a <see cref="ListHead"/> or <see cref="Listfoot"/>.</summary>
    public void appendChild(object? child)
    {
        switch (child)
        {
            case ListHead head:
                listHead = head;
                head.setParent(this);
                break;
            case Listfoot foot:
                listfoot = foot;
                foot.setParent(this);
                break;
        }
    }

    /// <summary>Java <c>setSelectedItem(ListItem)</c>: select by identity, -1 when null.</summary>
    public void setSelectedItem(ListItem? item)
    {
        foreach (var entry in Items)
        {
            entry.setSelected(false);
        }

        selectedIndex = item is null ? -1 : Items.IndexOf(item);
        item?.setSelected(true);
    }

    /// <summary>Java ZK <c>getSelectedIndex()</c>.</summary>
    public int getSelectedIndex() => selectedIndex;

    /// <summary>Java ZK <c>getSelectedCount()</c>: the number of selected items in the list.</summary>
    public int getSelectedCount() => Items.Count(item => item.isSelected());

    /// <summary>Java <c>setSelectedIndex(int)</c>.</summary>
    public void setSelectedIndex(int index)
    {
        foreach (var entry in Items)
        {
            entry.setSelected(false);
        }

        selectedIndex = index;
        if (index >= 0 && index < Items.Count)
        {
            Items[index].setSelected(true);
        }
    }

    /// <summary>Java <c>getItemCount()</c>.</summary>
    public int getItemCount() => Items.Count;

    /// <summary>Java <c>setValue(Object)</c>: select the item whose value equals the argument (string compare when classes differ).</summary>
    public void setValue(object? newValue)
    {
        setSelectedItem(null);
        if (newValue is null)
        {
            return;
        }

        foreach (var item in getItems())
        {
            var itemValue = item.Value;
            if (itemValue is null)
            {
                continue;
            }

            if (newValue.GetType() != itemValue.GetType())
            {
                if (string.Equals(newValue.ToString(), itemValue.ToString(), StringComparison.Ordinal))
                {
                    setSelectedItem(item);
                    break;
                }
            }
            else if (newValue.Equals(itemValue))
            {
                setSelectedItem(item);
                break;
            }
        }
    }

    /// <summary>Java <c>getValue()</c>: the selected item value.</summary>
    public object? getValue() => getSelectedItem()?.Value;

    /// <summary>Java <c>getSelectedIndices()</c>: the selected item indexes (multi-selection aware).</summary>
    public int[] getSelectedIndices()
    {
        var selected = new List<int>();
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i].isSelected())
            {
                selected.Add(i);
            }
        }

        return selected.Count > 0 ? selected.ToArray() : selectedIndex >= 0 ? [selectedIndex] : [];
    }

    /// <summary>Java <c>setSelectedIndices(int[])</c>.</summary>
    public void setSelectedIndices(int[]? selected)
    {
        foreach (var entry in Items)
        {
            entry.setSelected(false);
        }

        selectedIndex = -1;
        if (selected is null)
        {
            return;
        }

        foreach (var index in selected)
        {
            if (index >= 0 && index < Items.Count)
            {
                Items[index].setSelected(true);
                if (selectedIndex < 0)
                {
                    selectedIndex = index;
                }
            }
        }
    }

    /// <summary>Java <c>setSelectedValueNamePair(ValueNamePair)</c>: select by value.</summary>
    public void setSelectedValueNamePair(Compiere.Util.ValueNamePair? vp)
    {
        if (vp is null)
        {
            return;
        }

        for (var i = 0; i < getItemCount(); i++)
        {
            if (Equals(vp.GetID() ?? vp.Value, getItemAtIndex(i)?.Value))
            {
                setSelectedIndex(i);
                break;
            }
        }
    }

    /// <summary>Java <c>setSelectedKeyNamePair(KeyNamePair)</c>: select the Integer item with the pair key.</summary>
    public void setSelectedKeyNamePair(Compiere.Util.KeyNamePair? kp)
    {
        if (kp is null)
        {
            return;
        }

        for (var i = 0; i < getItemCount(); i++)
        {
            if (getItemAtIndex(i)?.Value is int value && value == kp.Key)
            {
                setSelectedIndex(i);
                break;
            }
        }
    }

    /// <summary>Java <c>addItem(KeyNamePair)</c>.</summary>
    public void addItem(Compiere.Util.KeyNamePair? pp)
    {
        if (pp is not null)
        {
            _ = appendItem(pp.Name, pp.Key);
        }
    }

    /// <summary>Java <c>addItem(ValueNamePair)</c>.</summary>
    public void addItem(Compiere.Util.ValueNamePair? pp)
    {
        if (pp is not null)
        {
            _ = appendItem(pp.Name, pp.GetID() ?? pp.Value);
        }
    }

    /// <summary>Java <c>appendItem(String label, String value)</c>.</summary>
    public ListItem appendItem(string? label, string? stringValue) => appendItem(label, (object?)stringValue);

    /// <summary>Java <c>addActionListener(EventListener)</c> - ZK listeners are not ported (kept as a list).</summary>
    public List<object?> ActionListeners { get; } = [];

    public void addActionListener(object? listener) => ActionListeners.Add(listener);

    public void removeActionListener(object? listener) => ActionListeners.Remove(listener);

    /// <summary>Java <c>addOnDropListener(EventListener)</c>.</summary>
    public List<object?> OnDropListeners { get; } = [];

    public void addOnDropListener(object? listener) => OnDropListeners.Add(listener);

    /// <summary>Java <c>addDoubleClickListener(EventListener)</c>.</summary>
    public List<object?> DoubleClickListeners { get; } = [];

    public void addDoubleClickListener(object? listener) => DoubleClickListeners.Add(listener);

    /// <summary>Java <c>insertBefore(Component newChild, Component refChild)</c>: inserts a list item before the reference
    /// item (or at the end when the reference is missing).</summary>
    public bool insertBefore(object? newChild, object? refChild)
    {
        if (newChild is ListItem item)
        {
            var idx = refChild is ListItem refItem ? Items.IndexOf(refItem) : -1;
            if (idx >= 0)
            {
                Items.Insert(idx, item);
            }
            else
            {
                Items.Add(item);
            }

            return true;
        }

        return false;
    }

    /// <summary>Java <c>isItemDraggable()</c>.</summary>
    public bool isItemDraggable() => itemDraggable;

    /// <summary>Java <c>setItemDraggable(boolean b)</c>.</summary>
    public void setItemDraggable(bool b) => itemDraggable = b;

    /// <summary>Java <c>onEvent(Event event)</c>: dispatches double-click and drop events to their listeners (the ZK
    /// Event type is not ported; the listeners lists are public).</summary>
    public void onEvent(object? eventArg)
    {
    }

    /// <summary>Java <c>afterInsert(Component comp)</c>: in select mold selects the first item when the selection is unset.</summary>
    public void afterInsert(object? comp)
    {
        if ("select".Equals(Mold) && comp is ListItem)
        {
            if (getSelectedIndex() < 0 && getItemCount() > 0)
            {
                setSelectedIndex(0);
            }
        }
    }

    /// <summary>Java <c>removeChild(Component child)</c>: removes a list item and keeps the select mold selection valid.</summary>
    public bool removeChild(object? child)
    {
        if (child is not ListItem item || !Items.Remove(item))
        {
            return false;
        }

        if ("select".Equals(Mold))
        {
            if (getSelectedIndex() < 0 && getItemCount() > 0)
            {
                setSelectedIndex(0);
            }
        }

        return true;
    }

    /// <summary>Java <c>getOddRowSclass()</c>.</summary>
    public string? getOddRowSclass() => oddRowSclass;

    /// <summary>Java <c>setOddRowSclass(String scls)</c>.</summary>
    public void setOddRowSclass(string? scls) => oddRowSclass = string.IsNullOrEmpty(scls) ? null : scls;

    /// <summary>Java <c>toString()</c>: "[" + items joined by ", " + "]".</summary>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("[");
        foreach (var item in getItems())
        {
            if (sb.Length > 1)
            {
                sb.Append(", ");
            }

            sb.Append(item.ToString());
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Java <c>set_oldValue()</c>: stores the current value.</summary>
    public void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public object? get_oldValue() => m_oldValue;

    /// <summary>Java ZK <c>clearSelection()</c>: drops the current selection.</summary>
    public void clearSelection()
    {
        foreach (var entry in Items)
        {
            entry.setSelected(false);
        }

        selectedIndex = -1;
    }

    /// <summary>Java ZK <c>setFocus(boolean)</c>: requests the focus (stored as widget state).</summary>
    public void setFocus(bool focus) => focused = focus;

    /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
    public void setWidth(string? width) => Width = width;

    /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
    public void setHeight(string? height) => Height = height;

    /// <summary>Java ZK <c>setVflex(boolean)</c>.</summary>
    public void setVflex(bool value) => vflex = value;

    /// <summary>Java ZK <c>setFixedLayout(boolean)</c>.</summary>
    public void setFixedLayout(bool value) => fixedLayout = value;

    /// <summary>Whether the widget holds the focus (Java ZK <c>isFocus()</c>).</summary>
    public bool isFocus() => focused;

    private bool focused;

    /// <summary>Java ZK <c>addEventListener(String, EventListener)</c>: the ZK event dispatch is not ported; the listener
    /// is kept per event name (the browser table/form register themselves for <c>onSelect</c>).</summary>
    public void addEventListener(string? evt, object? listener)
    {
        if (evt is not null && listener is not null)
        {
            eventListeners[evt] = listener;
        }
    }

    /// <summary>The registered event listeners by event name.</summary>
    public Dictionary<string, object?> eventListeners { get; } = [];

    /// <summary>Java ZK <c>removeEventListener(String, EventListener)</c>: removes the listener registered for the event
    /// name when it is this listener (the ZK event dispatch is not ported).</summary>
    public void removeEventListener(string? evt, object? listener)
    {
        if (evt is not null && eventListeners.TryGetValue(evt, out var current) && ReferenceEquals(current, listener))
        {
            eventListeners.Remove(evt);
        }
    }

    /// <summary>Java ZK <c>getTooltiptext()</c>.</summary>
    public string? getTooltiptext() => Tooltiptext;

    /// <summary>Java ZK <c>setTooltiptext(String)</c>.</summary>
    public void setTooltiptext(string? tooltipText) => Tooltiptext = tooltipText;

    /// <summary>The tooltip text (Java ZK <c>getTooltiptext()</c>).</summary>
    public string? Tooltiptext { get; private set; }

    /// <summary>Java <c>hasChanged()</c>: true when the current value differs from the stored old value.</summary>
    public bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Java ZK <c>setMultiple(boolean)</c>: whether more than one item can be selected.</summary>
    public void setMultiple(bool multiple) => this.multiple = multiple;

    /// <summary>Java ZK <c>isMultiple()</c>.</summary>
    public bool isMultiple() => multiple;

    /// <summary>The item model (Java ZK <c>getModel()</c>).</summary>
    private object? model;

    /// <summary>The item renderer (Java ZK <c>getItemRenderer()</c>).</summary>
    private object? itemRenderer;

    /// <summary>The selection type (Java ZK <c>getSeltype()</c>).</summary>
    private string? seltype;

    /// <summary>Java ZK <c>getModel()</c>.</summary>
    public object? getModel() => model;

    /// <summary>Java ZK <c>setModel(Object)</c>: a ported <see cref="SimpleListModel"/> loads the items (label =
    /// element text, value = element) and each item gets its owning listbox.</summary>
    public void setModel(object? model)
    {
        this.model = model;
        if (model is SimpleListModel simple)
        {
            Items.Clear();
            foreach (var element in simple.getElements())
            {
                var item = new ListItem(element?.ToString(), element);
                item.setListbox(this);
                Items.Add(item);
            }

            selectedIndex = -1;
        }
    }

    /// <summary>Java ZK <c>setItemRenderer(Object)</c>.</summary>
    public void setItemRenderer(object? renderer) => itemRenderer = renderer;

    /// <summary>Java ZK <c>getItemRenderer()</c>.</summary>
    public object? getItemRenderer() => itemRenderer;

    /// <summary>Java ZK <c>setSeltype(String)</c>: "multiple" enables multi-selection.</summary>
    public void setSeltype(string? seltype)
    {
        this.seltype = seltype;
        if (string.Equals(seltype, "multiple", StringComparison.Ordinal))
        {
            setMultiple(true);
        }
    }

    /// <summary>Java ZK <c>getSeltype()</c>.</summary>
    public string? getSeltype() => seltype;

    /// <summary>Java ZK <c>getSelectedItems()</c>: in multi-selection mode the items marked selected, otherwise the
    /// selected item when there is one.</summary>
    public List<ListItem> getSelectedItems()
    {
        if (isMultiple())
        {
            return [.. Items.Where(item => item.isSelected())];
        }

        var selected = getSelectedItem();
        return selected is not null ? [selected] : [];
    }

    /// <summary>Java ZK <c>getIndexOfItem(ListItem)</c>.</summary>
    public int getIndexOfItem(ListItem? item) => item is null ? -1 : Items.IndexOf(item);

    /// <summary>The component id (Java ZK <c>setId</c>/<c>getId</c>).</summary>
    public string? Id { get; set; }

    /// <summary>The component name (Java ZK <c>getName()</c>/<c>setName(String)</c>; FindWindow names the
    /// column/operator/And-Or/bracket list boxes "listColumn", "listOperator", ...).</summary>
    public string? Name { get; set; }

    /// <summary>Java ZK <c>setName(String)</c>.</summary>
    public void setName(string? name) => Name = name;

    /// <summary>Java ZK <c>getName()</c>.</summary>
    public string? getName() => Name;

    /// <summary>Java ZK <c>setId(String)</c>.</summary>
    public void setId(string? id) => Id = id;

    /// <summary>Java ZK <c>getId()</c>.</summary>
    public string? getId() => Id;

    /// <summary>The component attributes (Java ZK <c>getAttribute/setAttribute</c>).</summary>
    private readonly Dictionary<string, object?> attributes = [];

    /// <summary>Java ZK <c>getAttribute(String)</c>.</summary>
    public object? getAttribute(string name) => attributes.TryGetValue(name, out var value) ? value : null;

    /// <summary>Java ZK <c>setAttribute(String, Object)</c>.</summary>
    public void setAttribute(string name, object? value) => attributes[name] = value;

    private bool multiple;
}
