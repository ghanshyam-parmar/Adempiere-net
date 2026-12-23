using Compiere.Model;

namespace Adempiere.Eevolution.Grid;

/// <summary>
/// Browser CallOut interface for the Smart Browser grid.
/// Port of <c>org.eevolution.grid.BrowserCallOut</c> (61 Java lines); Java package <c>org.eevolution.grid</c> →
/// C# namespace <c>Adempiere.Eevolution.Grid</c> (the mapping the ported <see cref="BrowserRow"/> already documents:
/// not <c>Adempiere.Grid</c>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// its eventual home is <c>Adempiere\Eevolution\Grid\BrowserCallOut.cs</c>, next to <see cref="BrowserRow"/> and
/// <see cref="BrowserCallOutEngine"/>.</para>
/// <para><b>Contract</b>: <see cref="BrowserCallOutEngine"/> implements this interface, and <see cref="BrowserRow"/>'s
/// callout loop is the caller. Java's <c>start</c> is the browser twin of <c>org.compiere.model.Callout.start</c>: the
/// fourth argument is the <see cref="BrowserRow"/> instead of the <c>GridTab</c>, and the browser row/column indexes are
/// appended. <see cref="Convert"/> re-declares the inherited <c>CalloutEngine.convert</c> conversion rule, which the
/// implementations inherit.</para>
/// <para><b>House substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Object</c> → <see cref="object"/>?; <c>java.lang.String</c> →
/// <see cref="string"/> (the Java <c>start</c> parameter <c>method</c> may be <see langword="null"/> in Java, hence
/// <see cref="string"/>?); Java method names are kept PascalCased (<c>start</c> → <see cref="Start"/>, <c>convert</c> →
/// <see cref="Convert"/>).</para>
/// <para><b>Rebase opportunity</b>: this interface removes the reflective workaround the port currently uses. The ported
/// <see cref="BrowserRow"/> documents that <c>BrowserCallOut</c> "is not ported" and locates the callout's
/// <c>Start</c>/<c>start</c> method by reflection; once this interface is integrated the loop can cast the instance to
/// <see cref="BrowserCallOut"/> and call <see cref="Start"/> directly (the declared signature is exactly the one
/// <c>BrowserRow.InvokeBrowserCallOut</c> looks up today).</para>
/// </remarks>
public interface BrowserCallOut
{
    /// <summary>
    /// Start BrowserCallOut. Callouts are used for cross field validation and setting values in other fields; when a
    /// non-empty (error message) string is returned an exception is raised. When invoked, the browser row already has the
    /// new value.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="method">Method name (Java notation <c>Class.method</c> parsed by the browser).</param>
    /// <param name="WindowNo">Current window number.</param>
    /// <param name="mRow">Browser row.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <param name="currentRow">Current row index (browser-specific).</param>
    /// <param name="currentColumn">Current column index (browser-specific).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    string Start(IDictionary<string, object?> ctx, string? method, int WindowNo,
        BrowserRow mRow, GridField mField, object? value, object? oldValue, int currentRow, int currentColumn);

    /// <summary>
    /// Conversion rules — convert a string through a single-argument method of the callout.
    /// </summary>
    /// <param name="method">Method in the notation <c>User_Function</c>.</param>
    /// <param name="value">The value.</param>
    /// <returns>Converted string, or <see langword="null"/> if no method was found.</returns>
    string? Convert(string method, string value);
}
