using Compiere.Print.Layout;

namespace Adempiere.Spin.Util;

/// <summary>
/// Interface to define a view loader.
/// Port of <c>org.spin.util.ILayoutView</c> (49 Java lines).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: the interface methods keep Java's contract in PascalCase —
/// <c>loadView</c> → <see cref="LoadView"/>, <c>reloadVew</c> → <see cref="ReloadVew"/> (the Java spelling is
/// preserved verbatim), <c>isLoaded</c> → <see cref="IsLoaded"/>, <c>isDisplayable</c> →
/// <see cref="IsDisplayable"/> — and <c>LayoutEngine</c> is the ported
/// <see cref="Compiere.Print.Layout.LayoutEngine"/>.</para>
/// </remarks>
public interface ILayoutView
{
    /// <summary>
    /// Load default view.
    /// </summary>
    /// <param name="layoutEngine">Layout engine to load the view from.</param>
    void LoadView(LayoutEngine layoutEngine);

    /// <summary>
    /// Reload current view.
    /// </summary>
    void ReloadVew();

    /// <summary>
    /// Validate if a view is already loaded.
    /// </summary>
    /// <returns><see langword="true"/> when a view is loaded.</returns>
    bool IsLoaded();

    /// <summary>
    /// Validate if is displayable this view.
    /// </summary>
    /// <returns><see langword="true"/> when the view can be displayed.</returns>
    bool IsDisplayable();
}
