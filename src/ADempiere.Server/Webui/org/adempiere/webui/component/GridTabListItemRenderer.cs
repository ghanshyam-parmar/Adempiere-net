using System.Globalization;
using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.util;
using org.adempiere.webui.window;
using org.zkoss.zk.ui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.GridTabListItemRenderer</c> (Java 376 lines): the list item renderer for the
/// grid-tab list box. It renders one row (the model's value array) into a <see cref="ListItem"/> with one
/// <see cref="ListCell"/> per displayed grid field: the current editable row renders the field editor (cached per
/// <see cref="GridField"/>), other rows render read-only text (via <see cref="getDisplayText"/>, truncated to 60
/// characters with a tooltip) or a disabled check box for YesNo fields; each cell gets the double-click listener that
/// forwards the event to the owning list box. The renderer tracks its active editors (stopEditing detaches them and
/// optionally turns them back into cell labels, removing the field property-change and data-binder listeners), exposes
/// the active editors and the ZK <c>getControls()</c>/<c>newListcell</c>/<c>newListitem</c> renderer-ext hooks, keeps
/// the lookup display cache (taken at doTry, cleared at doCatch/doFinally) and the paging used for row index mapping.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>ListitemRenderer</c>/<c>ListitemRendererExt</c>/<c>RendererCtrl</c> interfaces are not ported; the
/// stand-in components (<see cref="Listbox"/>, <see cref="ListItem"/>, <see cref="ListCell"/>, <see cref="Checkbox"/>,
/// <see cref="Button"/>, <see cref="Textbox"/>, <see cref="Combobox"/>, <see cref="Datebox"/>) keep the state those ZK
/// calls set. The port keeps the Java method names (<see cref="render"/>, <see cref="stopEditing"/>,
/// <see cref="getControls"/>, <see cref="newListcell"/>, <see cref="newListitem"/>, <see cref="isInitialize"/>,
/// <see cref="getEditors"/>, <see cref="setPaging"/>, <see cref="doTry"/>, <see cref="doCatch"/>,
/// <see cref="doFinally"/>).</item>
/// <item><c>Listitem.setParent(Component)</c> adds the child to the parent's children in ZK; the stand-ins only record
/// the parent link, so the renderer also appends each cell to the item's <see cref="ListItem.Children"/> (the same
/// pairing <see cref="WListItemRenderer"/> uses) and sets the parent link on the editor component.</item>
/// <item>The ZK component parent chain is reproduced by <see cref="getParentComponent"/> over the stand-ins' parent
/// links (used for the visibility check and for <see cref="stopEditing"/>); <c>Component.detach()</c> is reproduced by
/// <see cref="detachComponent"/> (removes the component from its parent's children and clears the parent link).</item>
/// <item><c>gridField.addPropertyChangeListener(editor)</c>/<c>removePropertyChangeListener(editor)</c> become the
/// <see cref="GridField.AddPropertyChangeListener"/>/<see cref="GridField.RemovePropertyChangeListener"/> delegate
/// registrations (the handler forwards to <see cref="WEditor.propertyChange"/>), as in the sibling WAccountDialog
/// port.</item>
/// <item><c>WButtonEditor.addActionListener(windowPanel)</c> receives the window panel as an
/// <see cref="ActionListener"/> when it implements the ported interface; otherwise a small adapter delegates to
/// <see cref="AbstractADWindowPanel.actionPerformed"/>.</item>
/// <item><c>editor.getPopupMenu().addMenuListener((ContextMenuListener)editor)</c>: the ported WEditor is not a
/// <c>ContextMenuListener</c>, so the same <c>as</c> conversion as the sibling ProcessPanel port is used.</item>
/// <item><c>java.sql.Timestamp</c> is <see cref="DateTime"/> and <c>BigDecimal</c>/<c>Number</c> are converted to
/// <see cref="decimal"/> for the Java date/number formats; <c>HashMap&lt;GridField, WEditor&gt;</c> is a
/// <see cref="Dictionary{TKey, TValue}"/> and <c>HashMap&lt;Integer, Map&lt;Object, String&gt;&gt;</c> is a nested
/// dictionary.</item>
/// </list>
/// </remarks>
public class GridTabListItemRenderer
{
    /// <summary>Java <c>ListitemRendererExt.DETACH_ON_RENDER</c> (ZK constant value 1).</summary>
    public const int DETACH_ON_RENDER = 1;

    /// <summary>Maximum displayed text length (Java <c>MAX_TEXT_LENGTH</c>).</summary>
    private const int MAX_TEXT_LENGTH = 60;

    /// <summary>The grid tab (Java <c>gridTab</c>).</summary>
    private readonly GridTab gridTab;

    /// <summary>The window number (Java <c>windowNo</c>).</summary>
    private readonly int windowNo;

    /// <summary>The data binder of the grid tab (Java <c>dataBinder</c>).</summary>
    private readonly GridTabDataBinder dataBinder;

    /// <summary>The editors by grid field (Java <c>Map&lt;GridField, WEditor&gt; editors</c>).</summary>
    private readonly Dictionary<GridField, WEditor> editors = [];

    /// <summary>The property-change handlers registered on the grid fields (port-side bookkeeping to remove exactly
    /// the handler added for the editor).</summary>
    private readonly Dictionary<WEditor, EventHandler<PropertyChangeEvent>> propertyChangeHandlers = [];

    /// <summary>The paging (Java <c>paging</c>).</summary>
    private Paging? paging;

    /// <summary>Java ctor.</summary>
    public GridTabListItemRenderer(GridTab gridTab, int windowNo)
    {
        this.gridTab = gridTab;
        this.windowNo = windowNo;
        dataBinder = new GridTabDataBinder(gridTab);
    }

    /// <summary>Java <c>render(Listitem listitem, Object data)</c>: renders one row of values into the item's cells.
    /// Rows below a hidden ancestor are not rendered.</summary>
    public void render(ListItem listitem, object? data)
    {
        //	don't render if not visible
        for (var c = listitem.getParent(); c != null; c = getParentComponent(c))
        {
            if (!isVisibleComponent(c))
            {
                return;
            }
        }

        var values = data switch
        {
            object?[] array => array,
            IList<object?> list => list,
            _ => throw new InvalidCastException("GridTabListItemRenderer.render expects the row values array: " + data),
        };
        int columnCount = gridTab.GetTableModel().GetColumnCount();
        GridField[] gridField = gridTab.GetFields();
        for (int i = 0; i < columnCount; i++)
        {
            if (!(gridField[i].IsDisplayed() && gridField[i].IsDisplayedGrid()))
            {
                continue;
            }

            if (!editors.ContainsKey(gridField[i]))
            {
                editors[gridField[i]] = WebEditorFactory.getEditor(gridField[i], true);
            }

            int rowIndex = listitem.getIndex();
            if (paging != null && paging.getPageSize() > 0)
            {
                rowIndex = (paging.getActivePage() * paging.getPageSize()) + rowIndex;
            }

            ListCell cell;
            if (rowIndex == gridTab.GetCurrentRow() && gridField[i].IsEditable(true))
            {
                cell = getEditorCell(gridField[i], values[i], i);
                cell.setParent(listitem);
                listitem.appendChild(cell);
            }
            else
            {
                if (gridField[i].GetDisplayType() == DisplayType.YesNo)
                {
                    cell = new ListCell("");
                    cell.setParent(listitem);
                    listitem.appendChild(cell);
                    cell.setStyle("text-align:center");
                    createReadonlyCheckbox(values[i], cell);
                }
                else
                {
                    string text = getDisplayText(values[i], i);
                    string display = text;
                    if (text.Length > MAX_TEXT_LENGTH)
                    {
                        display = text[..(MAX_TEXT_LENGTH - 3)] + "...";
                    }

                    cell = new ListCell(display);
                    cell.setParent(listitem);
                    listitem.appendChild(cell);
                    if (text.Length > MAX_TEXT_LENGTH)
                    {
                        cell.setTooltiptext(text);
                    }

                    if (DisplayType.IsNumeric(gridField[i].GetDisplayType()))
                    {
                        cell.setStyle("text-align:right");
                    }
                    else if (gridField[i].GetDisplayType() == DisplayType.Image)
                    {
                        cell.setStyle("text-align:center");
                    }
                }
            }

            var listener = new CellListener((Listbox)listitem.getParent()!);
            cell.addEventListener(Events.ON_DOUBLE_CLICK, listener);
        }
    }

    /// <summary>Java <c>createReadonlyCheckbox(Object value, Listcell cell)</c>: a disabled check box checked when the
    /// value is the string "true" (case-insensitive).</summary>
    private void createReadonlyCheckbox(object? value, ListCell cell)
    {
        var checkBox = new Checkbox();
        if (value != null && "true".Equals(value.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            checkBox.setChecked(true);
        }
        else
        {
            checkBox.setChecked(false);
        }

        checkBox.setDisabled(true);
        checkBox.setParent(cell);
        cell.appendChild(checkBox);
    }

    /// <summary>Java <c>getEditorCell(GridField gridField, Object object, int i)</c>: the list cell holding the field
    /// editor (the button editor gets the window panel as action listener; other editors get the data binder); the
    /// popup menu is appended and the editor stretched horizontally.</summary>
    private ListCell getEditorCell(GridField gridField, object? value, int i)
    {
        _ = value;
        _ = i;
        var cell = new ListCell("");
        if (editors.TryGetValue(gridField, out var editor) && editor != null)
        {
            if (editor is WButtonEditor buttonEditor)
            {
                object? window = null;
                if (SessionManager.getAppDesktop() is IDesktop desktop)
                {
                    window = desktop.findWindow(windowNo);
                }

                if (window is ADWindow adWindow)
                {
                    var windowPanel = adWindow.getADWindowPanel();
                    if (windowPanel is ActionListener actionListener)
                    {
                        buttonEditor.addActionListener(actionListener);
                    }
                    else if (windowPanel is AbstractADWindowPanel panel)
                    {
                        buttonEditor.addActionListener(new WindowPanelActionListener(panel));
                    }
                }
            }
            else
            {
                editor.addValueChangeListener(dataBinder);
            }

            var component = editor.getComponent();
            cell.appendChild(component);
            setComponentParent(component, cell);
            if (component is Checkbox or Image)
            {
                cell.setStyle("text-align:center");
            }
            else if (DisplayType.IsNumeric(gridField.GetDisplayType()))
            {
                cell.setStyle("text-align:right");
            }

            EventHandler<PropertyChangeEvent> handler = (_, e) => editor.propertyChange(e);
            gridField.AddPropertyChangeListener(handler);
            propertyChangeHandlers[editor] = handler;
            editor.setValue(gridField.GetValue());
            WEditorPopupMenu? popupMenu = editor.getPopupMenu();
            if (popupMenu != null)
            {
                popupMenu.addMenuListener(editor as ContextMenuListener);
                cell.appendChild(popupMenu);
            }

            //	stretch component to fill grid cell
            editor.fillHorizontal();
        }

        return cell;
    }

    /// <summary>Java <c>stopEditing(boolean updateCellLabel)</c>: detaches all editors and optionally writes the
    /// current editor value back as the cell label (a check box for YesNo fields).</summary>
    public void stopEditing(bool updateCellLabel)
    {
        foreach (var entry in editors)
        {
            var component = entry.Value.getComponent();
            if (getParentComponent(component) == null)
            {
                continue;
            }

            if (updateCellLabel && getParentComponent(component) is ListCell cell)
            {
                if (entry.Key.GetDisplayType() == DisplayType.YesNo)
                {
                    cell.setLabel("");
                    createReadonlyCheckbox(entry.Value.getValue(), cell);
                }
                else
                {
                    cell.setLabel(getDisplayText(entry.Value.getValue(), getColumnIndex(entry.Key)));
                }
            }

            detachComponent(component);
            if (propertyChangeHandlers.Remove(entry.Value, out var handler))
            {
                entry.Key.RemovePropertyChangeListener(handler);
            }

            entry.Value.removeValuechangeListener(dataBinder);
        }
    }

    /// <summary>Java <c>getColumnIndex(GridField field)</c>: the index of the field in the grid tab's fields (0 when
    /// not found).</summary>
    private int getColumnIndex(GridField field)
    {
        GridField[] fields = gridTab.GetFields();
        for (int i = 0; i < fields.Length; i++)
        {
            if (ReferenceEquals(fields[i], field))
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>Java <c>getControls()</c>: DETACH_ON_RENDER.</summary>
    public int getControls() => DETACH_ON_RENDER;

    /// <summary>Java <c>newListcell(Listitem item)</c>: a new ListCell whose properties are applied and whose parent is
    /// the item.</summary>
    public ListCell newListcell(ListItem item)
    {
        var listCell = new ListCell();
        listCell.applyProperties();
        listCell.setParent(item);
        return listCell;
    }

    /// <summary>Java <c>newListitem(Listbox listbox)</c>: a new ListItem with applied properties.</summary>
    public ListItem newListitem(Listbox listbox)
    {
        var item = new ListItem();
        item.applyProperties();
        return item;
    }

    /// <summary>Java <c>lookupCache</c>: per-column cache of lookup display texts (taken at doTry, cleared at
    /// doCatch/doFinally).</summary>
    private Dictionary<int, Dictionary<object, string>>? lookupCache;

    /// <summary>Java <c>getDisplayText(Object value, int columnIndex)</c>: the display text of a cell value - empty for
    /// null; "********" for encrypted fields; the lookup's name (through the lookup cache) for lookup fields; the date
    /// format for Timestamp columns; the number format for numeric fields; empty for Button; "" or "..." for Image
    /// values; otherwise the value's string.</summary>
    private string getDisplayText(object? value, int columnIndex)
    {
        if (value == null)
        {
            return "";
        }

        GridField[] gridField = gridTab.GetFields();
        if (gridField[columnIndex].IsEncryptedField())
        {
            return "********";
        }
        else if (gridField[columnIndex].IsLookup())
        {
            if (lookupCache != null)
            {
                if (lookupCache.TryGetValue(columnIndex, out var cache) && cache.Count > 0 && cache.TryGetValue(value, out var cached))
                {
                    return cached;
                }
            }

            NamePair? namepair = gridField[columnIndex].GetLookup()?.Get(value);
            if (namepair != null)
            {
                string text = namepair.Name;
                if (lookupCache != null)
                {
                    if (!lookupCache.TryGetValue(columnIndex, out var cache))
                    {
                        cache = [];
                        lookupCache[columnIndex] = cache;
                    }

                    cache[value] = text;
                }

                return text;
            }
            else
            {
                return "";
            }
        }
        else if (gridTab.GetTableModel().GetColumnClass(columnIndex) == typeof(DateTime))
        {
            SimpleDateFormat dateFormat = DisplayType.GetDateFormat(DisplayType.Date);
            return dateFormat.Format((DateTime)value);
        }
        else if (DisplayType.IsNumeric(gridField[columnIndex].GetDisplayType()))
        {
            return DisplayType.GetNumberFormat(gridField[columnIndex].GetDisplayType()).Format(toDecimal(value));
        }
        else if (DisplayType.Button == gridField[columnIndex].GetDisplayType())
        {
            return "";
        }
        else if (DisplayType.Image == gridField[columnIndex].GetDisplayType())
        {
            if (value is int imageId && imageId <= 0)
            {
                return "";
            }
            else
            {
                return "...";
            }
        }
        else
        {
            return value.ToString() ?? "";
        }
    }

    /// <summary>Converts a grid value to the <see cref="decimal"/> the ported number format takes (Java
    /// <c>Number</c>).</summary>
    private static decimal toDecimal(object? value)
    {
        if (value is decimal d)
        {
            return d;
        }

        if (value is IConvertible convertible)
        {
            return convertible.ToDecimal(CultureInfo.InvariantCulture);
        }

        return 0m;
    }

    /// <summary>Java inner class <c>CellListener</c>: forwards a cell double-click to the owning list box by sending
    /// the same <c>onDoubleClick</c> event on the list box.</summary>
    public class CellListener
    {
        /// <summary>The list box (Java <c>_listbox</c>).</summary>
        private readonly Listbox _listbox;

        /// <summary>Java ctor.</summary>
        public CellListener(Listbox listbox) => _listbox = listbox;

        /// <summary>Java <c>onEvent(Event event)</c>: on a double-click sends a new onDoubleClick event to the list
        /// box.</summary>
        public void onEvent(object? e)
        {
            string? name = e switch
            {
                Event zkEvent => zkEvent.getName(),
                ZkEvent adempiereEvent => adempiereEvent.getName(),
                _ => null,
            };
            if (Events.ON_DOUBLE_CLICK.Equals(name))
            {
                var evt = new Event(Events.ON_DOUBLE_CLICK, _listbox);
                Events.sendEvent(_listbox, evt);
            }
        }
    }

    /// <summary>Adapter that delivers <see cref="ActionListener.actionPerformed"/> to a window panel that does not
    /// declare the interface in the port.</summary>
    private sealed class WindowPanelActionListener : ActionListener
    {
        private readonly AbstractADWindowPanel panel;

        public WindowPanelActionListener(AbstractADWindowPanel panel) => this.panel = panel;

        public void actionPerformed(org.adempiere.webui.@event.ActionEvent e) => panel.actionPerformed(e);
    }

    /// <summary>Java <c>isInitialize()</c>: true when editors have been created.</summary>
    public bool isInitialize() => editors.Count > 0;

    /// <summary>Java <c>getEditors()</c>: the active editors.</summary>
    public List<WEditor> getEditors() => [.. editors.Values];

    /// <summary>Java <c>setPaging(Paging paging)</c>.</summary>
    public void setPaging(Paging? paging) => this.paging = paging;

    /// <summary>Java <c>doCatch(Throwable ex)</c>: clears the lookup cache.</summary>
    public void doCatch(object? ex)
    {
        _ = ex;
        lookupCache = null;
    }

    /// <summary>Java <c>doFinally()</c>: clears the lookup cache.</summary>
    public void doFinally() => lookupCache = null;

    /// <summary>Java <c>doTry()</c>: creates the lookup cache.</summary>
    public void doTry() => lookupCache = [];

    /// <summary>The parent component of a stand-in component (Java ZK <c>Component.getParent()</c>).</summary>
    private static object? getParentComponent(object? component) => component switch
    {
        HtmlBasedComponent html => html.getParent(),
        ListCell cell => cell.getParent(),
        ListItem item => item.getParent(),
        Listbox listbox => listbox.getParent(),
        Textbox textbox => textbox.getParent(),
        Checkbox checkbox => checkbox.getParent(),
        Combobox combobox => combobox.getParent(),
        Datebox datebox => datebox.getParent(),
        Button button => button.getParent(),
        _ => null,
    };

    /// <summary>Sets the parent link of a stand-in component (Java ZK <c>setParent(Component)</c>).</summary>
    private static void setComponentParent(object? component, object? parent)
    {
        switch (component)
        {
            case HtmlBasedComponent html:
                html.setParent(parent);
                break;
            case ListCell cell:
                cell.setParent(parent);
                break;
            case ListItem item:
                item.setParent(parent);
                break;
            case Listbox listbox:
                listbox.setParent(parent);
                break;
            case Textbox textbox:
                textbox.setParent(parent);
                break;
            case Checkbox checkbox:
                checkbox.setParent(parent);
                break;
            case Combobox combobox:
                combobox.setParent(parent);
                break;
            case Datebox datebox:
                datebox.setParent(parent);
                break;
            case Button button:
                button.setParent(parent);
                break;
        }
    }

    /// <summary>Whether a stand-in component is visible (Java ZK <c>Component.isVisible()</c>; components without a
    /// visibility flag are visible).</summary>
    private static bool isVisibleComponent(object component) => component switch
    {
        HtmlBasedComponent html => html.isVisible(),
        Listbox listbox => listbox.isVisible(),
        _ => true,
    };

    /// <summary>Detaches a stand-in component from its parent (Java ZK <c>Component.detach()</c>): removes it from the
    /// parent's children and clears the parent link.</summary>
    private static void detachComponent(object? component)
    {
        var parent = getParentComponent(component);
        if (parent != null)
        {
            switch (parent)
            {
                case ListCell cell:
                    cell.Children.Remove(component);
                    break;
                case ListItem item:
                    item.Children.Remove(component);
                    break;
                case HtmlBasedComponent html:
                    html.Children.Remove(component);
                    break;
            }
        }

        setComponentParent(component, null);
    }
}
