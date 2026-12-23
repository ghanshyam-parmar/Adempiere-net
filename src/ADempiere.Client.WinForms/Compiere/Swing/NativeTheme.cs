using System.Runtime.InteropServices;
using System.Text;

namespace Compiere.Swing;

/// <summary>
/// Win32 theming helpers for the windowed parts a WinForms control paints itself (port-only; Swing painted every pixel).
/// </summary>
/// <remarks>
/// <para>
/// Java's look-and-feel paints the scrollbars (Metal's <c>MetalScrollBarUI</c>: light grey body, arrow buttons and the
/// bump texture). WinForms scrollbars are native window-class controls that ignore colours; the closest reproduction
/// available without replacing every scroll container is the classic (non-visual-style) scrollbar, whose grey body and 3D
/// arrows match Metal's shape and are themed by the Windows colour settings.
/// </para>
/// <para>
/// The scrollbar child windows are created lazily (only when a container overflows), so <see cref="Apply"/> is invoked
/// from the control's handle/layout events by <see cref="UIManager.ApplyControlDefaults"/> rather than once.
/// </para>
/// </remarks>
internal static class NativeTheme
{
    private const uint GwChild = 5;
    private const uint GwHwndNext = 2;
    private const int WmThemeChanged = 0x031A;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? subAppName, string? subIdList);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr hWnd, uint command);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    /// <summary>
    /// Switches every <c>ScrollBar</c> child of the control to the classic (look-and-feel painted) style, so it shows the
    /// grey 3D scrollbar Metal uses instead of the modern visual-style bar.
    /// </summary>
    /// <param name="control">the control whose scrollbars are themed.</param>
    public static void Apply(Control? control)
    {
        if (control is null || !control.IsHandleCreated || control.IsDisposed)
        {
            return;
        }

        ApplyToChildren(control.Handle, 0);
    }

    private static void ApplyToChildren(IntPtr parent, int depth)
    {
        if (depth > 4)
        {
            return;	//	containers nest a couple of levels; a deeper walk cannot find scrollbars
        }

        for (var child = GetWindow(parent, GwChild); child != IntPtr.Zero; child = GetWindow(child, GwHwndNext))
        {
            var name = new StringBuilder(64);
            _ = GetClassName(child, name, name.Capacity);
            var className = name.ToString();
            if (className.Equals("ScrollBar", StringComparison.Ordinal))
            {
                //	" " disables the visual style for the bar; the classic renderer draws the theme's 3D scrollbar.
                _ = SetWindowTheme(child, " ", " ");
                _ = SendMessage(child, WmThemeChanged, IntPtr.Zero, IntPtr.Zero);
                continue;
            }

            ApplyToChildren(child, depth + 1);
        }
    }
}
