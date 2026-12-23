using System.Collections.Generic;

namespace Compiere.Model;

/// <summary>
/// Callout interface used by <c>MTab</c> and <c>ImpFormatRow</c>.
/// Line-for-line port of <c>org.compiere.model.Callout</c> (60 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>Object</c> -&gt;
/// <see cref="object"/>?; <see cref="GridTab"/>/<see cref="GridField"/> are already ported into
/// <see cref="Compiere.Model"/>. Java method names are kept PascalCased (<c>start</c> -&gt; <c>Start</c>,
/// <c>convert</c> -&gt; <c>Convert</c>).</para>
/// </remarks>
public interface Callout
{
    /// <summary>
    /// Start callout. Callouts are used for cross field validation and setting values in other fields; when returning a
    /// non empty (error message) string, an exception is raised. When invoked, the tab model has the new value.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="method">method name.</param>
    /// <param name="WindowNo">current window no.</param>
    /// <param name="mTab">model tab.</param>
    /// <param name="mField">model field.</param>
    /// <param name="value">the new value.</param>
    /// <param name="oldValue">the old value.</param>
    /// <returns>error message or "".</returns>
    string Start(IDictionary<string, object?> ctx, string? method, int WindowNo,
        GridTab mTab, GridField mField, object? value, object? oldValue);

    /// <summary>Conversion rules - convert a string.</summary>
    /// <param name="method">in notation User_Function.</param>
    /// <param name="value">the value.</param>
    /// <returns>converted string or <see langword="null"/> if no method found.</returns>
    string? Convert(string method, string value);
}
