namespace Compiere.Util;

/// <summary>
/// Listener registry for bound properties (port of <c>java.beans.PropertyChangeSupport</c>, the subset ADempiere uses).
/// </summary>
/// <remarks>
/// <para><b>Why it matters.</b> Swing's <c>firePropertyChange(name, oldValue, newValue)</c> does <b>nothing</b> when the old and new values are
/// equal (`oldValue == null ? newValue == null : oldValue.equals(newValue)`). Several ADempiere classes rely on that suppression — the menu tree
/// fired <c>NODE_SELECTION</c> from both its selection listener and its mouse listener, and only Swing's equality rule kept the menu from
/// launching the same item twice; the port reproduced that rule ad hoc in <c>VTreePanel</c> and <c>GridField</c>. This class is the shared,
/// Java-faithful implementation.</para>
/// <para><b>Mapping.</b> <c>PropertyChangeSupport(Object sourceBean)</c> keeps its constructor;
/// <c>addPropertyChangeListener</c>/<c>removePropertyChangeListener</c> become methods taking the port's
/// <see cref="EventHandler{TEventArgs}"/> of <see cref="PropertyChangeEvent"/>, and <c>firePropertyChange</c> keeps Java's suppression rule.</para>
/// </remarks>
public sealed class PropertyChangeSupport
{
    /// <summary>The bean the events are attributed to (Java <c>source</c>).</summary>
    private readonly object m_source;

    /// <summary>The registered listeners (Java <c>PropertyChangeListenerMap</c>).</summary>
    private readonly List<EventHandler<PropertyChangeEvent>> m_listeners = new();

    /// <summary>Creates the support for <paramref name="sourceBean"/> (Java <c>PropertyChangeSupport(Object)</c>).</summary>
    /// <param name="sourceBean">the bean that fires the events.</param>
    public PropertyChangeSupport(object sourceBean)
    {
        m_source = sourceBean ?? throw new ArgumentNullException(nameof(sourceBean));
    }

    /// <summary>Whether any listener is registered (Java <c>hasListeners</c>).</summary>
    public bool HasListeners => m_listeners.Count > 0;

    /// <summary>Adds a listener (Java <c>addPropertyChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void AddPropertyChangeListener(EventHandler<PropertyChangeEvent> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        lock (m_listeners)
        {
            m_listeners.Add(listener);
        }
    }

    /// <summary>Removes a listener (Java <c>removePropertyChangeListener</c>).</summary>
    /// <param name="listener">the listener.</param>
    public void RemovePropertyChangeListener(EventHandler<PropertyChangeEvent> listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        lock (m_listeners)
        {
            _ = m_listeners.Remove(listener);
        }
    }

    /// <summary>
    /// Fires the change, suppressed when <paramref name="oldValue"/> and <paramref name="newValue"/> are equal
    /// (Java <c>firePropertyChange(String, Object, Object)</c>).
    /// </summary>
    /// <param name="propertyName">the property name.</param>
    /// <param name="oldValue">the previous value.</param>
    /// <param name="newValue">the new value.</param>
    public void FirePropertyChange(string propertyName, object? oldValue, object? newValue)
    {
        //	Java: `if (oldValue == null ? newValue == null : oldValue.equals(newValue)) return;`
        if (oldValue is null ? newValue is null : oldValue.Equals(newValue))
        {
            return;
        }

        EventHandler<PropertyChangeEvent>[] listeners;
        lock (m_listeners)
        {
            if (m_listeners.Count == 0)
            {
                return;
            }

            listeners = m_listeners.ToArray();
        }

        var evt = new PropertyChangeEvent(m_source, propertyName, oldValue, newValue);
        foreach (var listener in listeners)
        {
            listener(m_source, evt);
        }
    }
}
