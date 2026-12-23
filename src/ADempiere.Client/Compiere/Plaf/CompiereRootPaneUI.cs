namespace Compiere.Plaf;

/// <summary>
/// Root-pane UI. Port of <c>org.compiere.plaf.CompiereRootPaneUI</c>.
/// </summary>
/// <remarks>
/// Java's class is empty on purpose: it only exists so the look-and-feel can install it, because the title pane (layout and
/// painting of the window frame including the system menu bar) lives in the JDK's <c>MetalRootPaneUI</c> and its
/// <c>titlePane</c> field is private. In the port the window frame is the native WinForms window, so the class carries the
/// same documented emptiness — it is a complete port, not a stub.
/// </remarks>
public class CompiereRootPaneUI
{
}