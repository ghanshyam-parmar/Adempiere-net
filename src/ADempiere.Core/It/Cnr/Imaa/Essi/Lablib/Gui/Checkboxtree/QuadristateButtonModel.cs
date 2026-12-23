namespace It.Cnr.Imaa.Essi.Lablib.Gui.Checkboxtree;

/// <summary>
/// The model for a quadristate checkbox; the available states are UNCHECKED, CHECKED, GREY_CHECKED and GREY_UNCHECKED.
/// </summary>
/// <remarks>
/// <para>
/// <b>Swing substitution.</b> Port of <c>it.cnr.imaa.essi.lablib.gui.checkboxtree.QuadristateButtonModel</c>. Java extends
/// <c>javax.swing.DefaultButtonModel</c>; the port keeps the three boolean flags the state machine actually uses
/// (<c>armed</c>, <c>pressed</c>, <c>selected</c>) plus the filter that makes the public <see cref="SetArmed"/> a no-op,
/// and drops the rest of the Swing button-model surface (enabled/rollover, mnemonics, change listeners, action commands)
/// because nothing in this library reads it.
/// </para>
/// <para>
/// The state is not stored as a field: like Java, it is embedded in the selection/armed flags, so
/// <see cref="GetState"/> derives it and can never disagree with <see cref="IsSelected"/>/<see cref="IsArmed"/>.
/// </para>
/// </remarks>
public class QuadristateButtonModel
{
    /// <summary>The four available states (Java nested enum <c>QuadristateButtonModel.State</c>).</summary>
    public enum State
    {
        /// <summary>Deselected and not armed.</summary>
        Unchecked,

        /// <summary>Selected and not armed.</summary>
        Checked,

        /// <summary>Selected and armed, drawn greyed.</summary>
        GreyChecked,

        /// <summary>Deselected and armed, drawn greyed.</summary>
        GreyUnchecked,
    }

    private bool m_armed;
    private bool m_pressed;
    private bool m_selected;

    /// <summary>Creates the model in the <see cref="State.Unchecked"/> state.</summary>
    public QuadristateButtonModel() => SetState(State.Unchecked);

    /// <summary>Filter: no one may change the armed status except this model, so the public call is ignored (Java override).</summary>
    /// <param name="b">Ignored.</param>
    public void SetArmed(bool b)
    {
    }

    /// <summary>Sets one of the four states by driving the selection/armed flags (Java <c>setState</c>).</summary>
    /// <param name="state">The new state.</param>
    public void SetState(State state)
    {
        switch (state)
        {
            case State.Unchecked:
                SetArmedInternal(false);
                SetPressed(false);
                SetSelected(false);
                break;
            case State.Checked:
                SetArmedInternal(false);
                SetPressed(false);
                SetSelected(true);
                break;
            case State.GreyUnchecked:
                SetArmedInternal(true);
                SetPressed(true);
                SetSelected(false);
                break;
            case State.GreyChecked:
                SetArmedInternal(true);
                SetPressed(true);
                SetSelected(true);
                break;
        }
    }

    /// <summary>
    /// The current state, derived from the selection/armed flags: CHECKED when selected but not armed, GREY_CHECKED when
    /// selected and armed (greyed), GREY_UNCHECKED when deselected and armed, UNCHECKED otherwise (Java <c>getState</c>).
    /// </summary>
    public State GetState()
    {
        if (IsSelected() && !IsArmed())
        {
            return State.Checked;
        }

        if (IsSelected() && IsArmed())
        {
            return State.GreyChecked;
        }

        if (!IsSelected() && IsArmed())
        {
            return State.GreyUnchecked;
        }

        return State.Unchecked;
    }

    /// <summary>Rotates between UNCHECKED, CHECKED, GREY_UNCHECKED and GREY_CHECKED (Java <c>nextState</c>).</summary>
    public void NextState()
    {
        switch (GetState())
        {
            case State.Unchecked:
                SetState(State.Checked);
                break;
            case State.Checked:
                SetState(State.GreyUnchecked);
                break;
            case State.GreyUnchecked:
                SetState(State.GreyChecked);
                break;
            case State.GreyChecked:
                SetState(State.Unchecked);
                break;
        }
    }

    /// <summary>Whether the model is armed (Java <c>isArmed</c>).</summary>
    public bool IsArmed() => m_armed;

    /// <summary>Whether the model is pressed (Java <c>isPressed</c>).</summary>
    public bool IsPressed() => m_pressed;

    /// <summary>Whether the model is selected (Java <c>isSelected</c>).</summary>
    public bool IsSelected() => m_selected;

    /// <summary>Sets the pressed flag (Java <c>setPressed</c>).</summary>
    /// <param name="b">The new pressed state.</param>
    public void SetPressed(bool b) => m_pressed = b;

    /// <summary>Sets the selected flag (Java <c>setSelected</c>).</summary>
    /// <param name="b">The new selected state.</param>
    public void SetSelected(bool b) => m_selected = b;

    /// <summary>Sets the armed flag, bypassing the public filter (Java's <c>super.setArmed</c>).</summary>
    /// <param name="b">The new armed state.</param>
    private void SetArmedInternal(bool b) => m_armed = b;
}
