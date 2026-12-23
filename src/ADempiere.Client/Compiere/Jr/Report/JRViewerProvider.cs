namespace Compiere.Jr.Report;

/// <summary>
/// Contract for a component that opens a JasperReports print in a viewer (the Swing client, the web client, ...).
/// Port of <c>org.compiere.jr.report.JRViewerProvider</c>.
/// </summary>
/// <remarks>
/// <para><b>Absent library — JasperReports.</b> The Java interface declares
/// <c>void openViewer(JasperPrint jasperPrint, String title) throws JRException</c>, where <c>JasperPrint</c> and
/// <c>JRException</c> are <c>net.sf.jasperreports.engine</c> types. JasperReports is a third-party Java library that is
/// not part of this repository and has no .NET counterpart, so neither type exists in the port and none is invented (the
/// port's absent-library policy, applied to icepdf/JFreeChart/Jasper everywhere else). The parameter keeps Java's untyped
/// position as <see cref="object"/>?: it is the opaque report handle produced by the Jasper engine, exactly as
/// <see cref="Compiere.Print.ReportViewerProvider"/> keeps the absent <c>java.awt</c> desktop handle as
/// <see cref="object"/>?. The <c>throws JRException</c> clause has no C# counterpart (no checked exceptions).</para>
/// <para><b>What is NOT reproduced:</b> the contract is a compile-time surface only — no class in this port creates a
/// <c>JasperPrint</c> (the <c>ReportStarter</c> Jasper process is a documented gap of
/// <c>Compiere.Process.ServerProcessCtl</c>/<c>ProcessUtil</c>, which resolve it by reflection and report it as not
/// ported), so an implementation is only reachable when a caller supplies its own opaque handle.</para>
/// </remarks>
public interface JRViewerProvider
{
    /// <summary>
    /// Opens the given JasperReports print in a viewer (Java <c>openViewer(JasperPrint, String)</c>).
    /// </summary>
    /// <param name="jasperPrint">the opaque JasperReports print handle (Java <c>JasperPrint</c>; the type does not exist in
    /// this port, see the remarks).</param>
    /// <param name="title">the viewer title.</param>
    void OpenViewer(object? jasperPrint, string? title);
}
