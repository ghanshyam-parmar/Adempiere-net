using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.editor;

/// <summary>Port of <c>org.adempiere.webui.editor.WSearchEditor</c> (1206 J, partial): the search (lookup) editor.</summary>
public class WSearchEditor : WEditor
{
    private object? value;

    /// <summary>Java Object m_oldValue.</summary>
    private object? m_oldValue;

    /// <summary>Java boolean m_isSOTrx (default true).</summary>
    private bool m_isSOTrx = true;

    /// <summary>Java boolean m_isSOTrxEnvOverride.</summary>
    private bool m_isSOTrxEnvOverride;

    /// <summary>Java InfoPanel infoPanel (the open info window).</summary>
    public object? infoPanel { get; private set; }

    /// <summary>Java String m_tableName.</summary>
    public string? m_tableName { get; private set; }

    /// <summary>Java String m_keyColumnName.</summary>
    public string? m_keyColumnName { get; private set; }

    /// <summary>Java String m_columnName.</summary>
    public string? m_columnName { get; private set; }

    /// <summary>The Searchbox component (Java getComponent).</summary>
    public Component.Searchbox component { get; } = new();

    /// <summary>The action listeners (Java addActionListener).</summary>
    public List<org.adempiere.webui.@event.ActionListener> ActionListeners { get; } = [];

    /// <summary>Java <c>WSearchEditor(GridField)</c>.</summary>
    public WSearchEditor(GridField GridField) : base(GridField)
    {
    }

    /// <summary>Java <c>getComponent()</c>.</summary>
    public override Component.Searchbox getComponent() => component;

    /// <summary>Java <c>getPopupMenu()</c>.</summary>
    public override WEditorPopupMenu? getPopupMenu() => null;

    /// <summary>Java <c>setValue(Object)</c>: store the value and show the lookup display text (leading '_' stripped).</summary>
    public override void setValue(object? newValue)
    {
        value = newValue;
        var lookup = gridField?.GetLookup();
        if (newValue is not null && newValue.ToString() is { Length: > 0 })
        {
            var text = lookup?.GetDisplay(newValue) ?? newValue.ToString();
            if (text is not null && text.StartsWith("_", StringComparison.Ordinal))
            {
                text = text[1..];
            }

            getComponent().setText(text);
        }
        else
        {
            getComponent().setText(string.Empty);
        }
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public override object? getValue() => value;

    /// <summary>Java <c>getDisplay()</c>: the component text.</summary>
    public override string getDisplay() => getComponent().getText() ?? string.Empty;

    /// <summary>Java <c>addActionListener</c>.</summary>
    public void addActionListener(org.adempiere.webui.@event.ActionListener listener) => ActionListeners.Add(listener);

    /// <summary>Java <c>actionZoom()</c>: AEnv.actionZoom(m_lookup, getValue()).</summary>
    public void actionZoom() => org.adempiere.webui.apps.AEnv.actionZoom(gridField?.GetLookup(), getValue());

    /// <summary>Java LISTENER_EVENTS.</summary>
    public static readonly string[] LISTENER_EVENTS = ["onClick", "onChange", "onOK"];

    /// <summary>Java <c>getEvents()</c>.</summary>
    public override string[] getEvents() => LISTENER_EVENTS;

    /// <summary>Java <c>isReadWrite()</c>: getComponent().isEnabled().</summary>
    public override bool isReadWrite() => getComponent().isEnabled();

    /// <summary>Java <c>setReadWrite(boolean readWrite)</c>: getComponent().setEnabled(readWrite).</summary>
    public override void setReadWrite(bool readWrite) => getComponent().setEnabled(readWrite);

    /// <summary>Java <c>set_oldValue()</c>.</summary>
    public override void set_oldValue() => m_oldValue = getValue();

    /// <summary>Java <c>get_oldValue()</c>.</summary>
    public override object? get_oldValue() => m_oldValue;

    /// <summary>Java <c>hasChanged()</c>: true when the current value differs from the stored old value.</summary>
    public override bool hasChanged()
    {
        var current = getValue();
        if (current is not null)
        {
            return m_oldValue is null || !m_oldValue.Equals(current);
        }

        return m_oldValue is not null;
    }

    /// <summary>Java <c>isShowingDialog()</c>: an info panel is open.</summary>
    public bool isShowingDialog() => infoPanel is not null;

    /// <summary>Java <c>setIsSOTrx(boolean override, boolean trx)</c>: the SO/Trx flag for the partner info panel.</summary>
    public void setIsSOTrx(bool @override, bool trx)
    {
        m_isSOTrxEnvOverride = @override;
        if (m_isSOTrxEnvOverride)
        {
            m_isSOTrx = trx;
        }
        else
        {
            var windowNo = gridField?.GetWindowNo() ?? 0;
            m_isSOTrx = !string.Equals(Compiere.Util.Env.GetContext(Compiere.Util.Env.GetCtx(), windowNo, "IsSOTrx"), "N", StringComparison.Ordinal);
        }
    }

    /// <summary>Java <c>actionRefresh(Object value)</c>: AEnv.actionRefresh(lookup, value, isMandatory()).</summary>
    private void actionRefresh(object? value) => org.adempiere.webui.apps.AEnv.actionRefresh(gridField?.GetLookup(), value, isMandatory());

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>: "zoom" property zooms; otherwise the new value opens the action
    /// combo (not ported).</summary>
    public void valueChange(org.adempiere.webui.@event.ValueChangeEvent evt)
    {
        if ("zoom".Equals(evt.getPropertyName()))
        {
            actionZoom();
        }
        else if (evt.getNewValue() is not null)
        {
            //	Java: actionCombo(evt.getNewValue()) - the combo action dispatch is not ported
        }
    }

    /// <summary>Java <c>propertyChange(PropertyChangeEvent evt)</c>: a "FieldValue" change refreshes the lookup.</summary>
    public override void propertyChange(object? evt)
    {
        if (evt is System.ComponentModel.PropertyChangedEventArgs args && args.PropertyName == "FieldValue")
        {
            actionRefresh(null);
        }
    }

    /// <summary>Java <c>onMenu(ContextMenuEvent evt)</c>: requery / zoom / value preference actions of the editor context menu.</summary>
    public void onMenu(org.adempiere.webui.@event.ContextMenuEvent evt)
    {
        var contextEvent = evt.getContextEvent();
        if (WEditorPopupMenu.REQUERY_EVENT.Equals(contextEvent))
        {
            actionRefresh(getValue());
        }
        else if (WEditorPopupMenu.ZOOM_EVENT.Equals(contextEvent))
        {
            actionZoom();
        }
        else if (WEditorPopupMenu.PREFERENCE_EVENT.Equals(contextEvent))
        {
            ValuePreference.start(getGridField(), getValue());
        }
    }
}

