using Compiere.Apps;

namespace Compiere.Grid;

/// <summary>
/// Application panel tab: the contract of a <c>CPanel</c> that is displayed as a tab in an <see cref="APanel"/>. Port of
/// <c>org.compiere.grid.APanelTab</c>.
/// </summary>
/// <remarks>
/// <para>Java declares a plain interface with four methods; the port reproduces the full contract with the same names
/// (load/save are called when the tab is displayed and when the user switches to another tab, and the tab registers and
/// unregisters its owning panel).</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The Java implementations live in <c>org.compiere.apps.form</c> (for example the form panels of the client); those
/// concrete types are <b>not ported yet</b>, so this slice declares the contract only — no implementation is invented
/// here.</item>
/// <item><c>APanel</c> → <see cref="APanel"/>, the ported application panel.</item>
/// </list>
/// </remarks>
public interface APanelTab
{
    /// <summary>
    /// Loads the data of the tab; called when the tab is displayed (Java <c>loadData</c>).
    /// </summary>
    void LoadData();

    /// <summary>
    /// Saves the data of the tab; called when the tab is switched to another tab (Java <c>saveData</c>).
    /// </summary>
    void SaveData();

    /// <summary>
    /// Registers the owning application panel (Java <c>registerAPanel</c>).
    /// </summary>
    /// <param name="panel">the panel.</param>
    void RegisterAPanel(APanel panel);

    /// <summary>
    /// Unregisters the application panel (Java <c>unregisterPanel</c>).
    /// </summary>
    void UnregisterPanel();
}
