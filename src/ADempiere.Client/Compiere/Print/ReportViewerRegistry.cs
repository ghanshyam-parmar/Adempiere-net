namespace Compiere.Print;

/// <summary>
/// Shared report-viewer provider registry: the single place the ported clients install the <see cref="ReportViewerProvider"/> the
/// report entry points use.
/// </summary>
/// <remarks>
/// <para>
/// Java's <c>ReportCtl</c> holds one static <c>viewerProvider</c> for the whole client. In the port <c>ReportCtl</c> lives in the
/// WinForms assembly (it references the WinForms viewer and <c>ADialog</c>), so the Avalonia client needed its own installation
/// point. This registry is the shared state both installations write to, so the WinForms <c>ReportCtl</c> and the Avalonia
/// <c>AvaloniaReportCtl</c> resolve the same installed provider.
/// </para>
/// <para>
/// Each client keeps its own default (WinForms: <c>SwingViewerProvider</c>; Avalonia: <c>AvaloniaReportViewerProvider</c>) when no
/// provider has been installed yet.
/// </para>
/// </remarks>
public static class ReportViewerRegistry
{
    private static ReportViewerProvider? s_provider;

    /// <summary>The installed provider, or <see langword="null"/> when none was installed.</summary>
    /// <returns>the provider.</returns>
    public static ReportViewerProvider? Get() => Volatile.Read(ref s_provider);

    /// <summary>Installs a provider for every report entry point.</summary>
    /// <param name="provider">the provider.</param>
    public static void Set(ReportViewerProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        Volatile.Write(ref s_provider, provider);
    }
}
