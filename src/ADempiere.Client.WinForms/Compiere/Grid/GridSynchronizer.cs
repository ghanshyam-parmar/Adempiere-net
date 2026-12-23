using Compiere.Model;
using Compiere.Model.Core;

namespace Compiere.Grid;

/// <summary>
/// Keeps the grid controller of an included (detail) tab in step with its parent tab: whenever the parent row changes or
/// the parent tab state changes, the child grid is re-queried and activated.
/// Port of <c>org.compiere.grid.GridSynchronizer</c> (79 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java event contracts → the ported listener model (no Swing, AWT or <c>java.beans</c> type is referenced):</b></para>
/// <list type="bullet">
/// <item><description><c>implements PropertyChangeListener</c> listening to the parent <c>GridTab</c>: the ported
/// <see cref="GridTab"/> raises a typed <see cref="GridTab.PropertyChange"/> event with
/// <see cref="PropertyChangeEventArgs"/>, subscribed through the Java-named
/// <see cref="GridTab.AddPropertyChangeListener(EventHandler{PropertyChangeEventArgs})"/>. Java's
/// <c>propertyChange(PropertyChangeEvent)</c> therefore becomes <see cref="PropertyChange"/><c>(object?, PropertyChangeEventArgs)</c>
/// so it matches the ported event's delegate; the Java property name (<c>CurrentRow</c>) and values are carried unchanged
/// and are not otherwise used, exactly as in Java.</description></item>
/// <item><description><c>implements StateChangeListener</c>: the ported <see cref="Compiere.Model.StateChangeListener"/> is the
/// same contract (<see cref="StateChange"/><c>(StateChangeEvent)</c>), registered through
/// <see cref="GridTab.AddStateChangeListener"/>.</description></item>
/// <item><description><c>MRole.getDefault()</c> → <see cref="MRole.GetDefault()"/>; <c>role.getMaxQueryRecords()</c> →
/// <see cref="MRole.MaxQueryRecords"/> (the ported <see cref="MRole"/> exposes the column as a property and declares no
/// <c>getMaxQueryRecords</c> method).</description></item>
/// <item><description><c>child.query(onlyCurrentRows, onlyCurrentDays, maxRows)</c> →
/// <see cref="GridController.Query(bool,int,int)"/>; <c>window.initTab(window.getTabIndex(child.getMTab()))</c> →
/// <see cref="GridWindow.InitTab"/>/<see cref="GridWindow.GetTabIndex"/>. The ported
/// <see cref="GridController.GetMTab"/> is nullable (the controller has no tab before its first
/// <c>InitGrid</c>), so the two parent-tab registrations of the constructor and the child lookups guard it; Java
/// dereferenced them unconditionally because a synchronizer is only built after both controllers were initialised.</description></item>
/// <item><description><c>java.io.Serializable</c>/<c>serialVersionUID</c>: the Java class declares neither, so nothing is
/// dropped.</description></item>
/// </list>
/// <para><b>Kept detail:</b> the class has no logger and no other state in Java — the three fields
/// (<c>parent</c>/<c>child</c>/<c>window</c>) and the four methods are reproduced one-to-one.</para>
/// </remarks>
public class GridSynchronizer : StateChangeListener
{
    /// <summary>The parent grid controller (Java <c>parent</c>).</summary>
    private readonly GridController parent;

    /// <summary>The included (detail) grid controller (Java <c>child</c>).</summary>
    private readonly GridController child;

    /// <summary>The window model the two tabs belong to (Java <c>window</c>).</summary>
    private readonly GridWindow window;

    /// <summary>
    /// The handler registered on the parent tab's <see cref="GridTab.PropertyChange"/> event (port-only: Java passed
    /// <c>this</c> as the <c>PropertyChangeListener</c>, while a .NET event needs a delegate instance to add <i>and</i>
    /// remove).
    /// </summary>
    private readonly EventHandler<PropertyChangeEventArgs> m_propertyChangeHandler;

    /// <summary>
    /// Creates the synchronizer and registers it on the parent tab (Java <c>GridSynchronizer(GridWindow, GridController,
    /// GridController)</c>).
    /// </summary>
    /// <param name="window">the window model.</param>
    /// <param name="parent">the parent grid controller.</param>
    /// <param name="child">the included (detail) grid controller.</param>
    public GridSynchronizer(GridWindow window, GridController parent, GridController child)
    {
        this.window = window;
        this.parent = parent;
        this.child = child;

        m_propertyChangeHandler = PropertyChange;
        //	Java: parent.getMTab().addPropertyChangeListener(this); (the ported tab is nullable before its first InitGrid).
        if (parent.GetMTab() is { } parentTab)
        {
            parentTab.AddPropertyChangeListener(m_propertyChangeHandler);
            parentTab.AddStateChangeListener(this);
        }
    }

    /// <summary>
    /// Re-queries the child grid when a bound property of the parent tab changes (Java <c>propertyChange(PropertyChangeEvent)</c>).
    /// </summary>
    /// <param name="sender">the parent tab.</param>
    /// <param name="evt">the property change.</param>
    public void PropertyChange(object? sender, PropertyChangeEventArgs evt)
    {
        _ = sender;
        _ = evt;
        var role = MRole.GetDefault();
        child.Query(false, 0, role.MaxQueryRecords);
    }

    /// <summary>
    /// Re-queries the child grid when the state of the parent tab changes (Java <c>stateChange(StateChangeEvent)</c>).
    /// </summary>
    /// <param name="e">the state change event.</param>
    public void StateChange(StateChangeEvent e)
    {
        _ = e;
        var role = MRole.GetDefault();
        child.Query(false, 0, role.MaxQueryRecords);
    }

    /// <summary>
    /// Triggers the child when the parent grid controller is activated (Java <c>activateChild</c>): the child tab is
    /// initialised in the window, activated and queried.
    /// </summary>
    public void ActivateChild()
    {
        //	Java: window.initTab(window.getTabIndex(child.getMTab())) — both lookups need the child's tab.
        if (child.GetMTab() is { } childTab)
        {
            window.InitTab(window.GetTabIndex(childTab));
        }

        child.Activate();
        var role = MRole.GetDefault();
        child.Query(false, 0, role.MaxQueryRecords);
    }

    /// <summary>The included (detail) grid controller (Java <c>getChild</c>).</summary>
    /// <returns>the child grid controller.</returns>
    public GridController GetChild() => child;

    /// <summary>The parent grid controller (port-only accessor; Java kept <c>parent</c> private with no getter).</summary>
    /// <returns>the parent grid controller.</returns>
    public GridController GetParent() => parent;

    /// <summary>The window model (port-only accessor; Java kept <c>window</c> private with no getter).</summary>
    /// <returns>the window model.</returns>
    public GridWindow GetWindow() => window;

    /// <summary>
    /// Removes the synchronizer from the parent tab (port-only counterpart of the Java weak registration: Java never
    /// unregistered, the port offers the operation so a disposed controller drops its listeners).
    /// </summary>
    public void Dispose()
    {
        if (parent.GetMTab() is { } parentTab)
        {
            parentTab.RemovePropertyChangeListener(m_propertyChangeHandler);
            parentTab.RemoveStateChangeListener(this);
        }
    }

    /// <inheritdoc />
    public override string ToString() => "GridSynchronizer[" + child + "]";
}
