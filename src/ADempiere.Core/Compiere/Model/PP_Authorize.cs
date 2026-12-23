namespace Compiere.Model;

/// <summary>
/// Authorize.net payment processor services.
/// Line-for-line port of <c>org.compiere.model.PP_Authorize</c> (58 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para><b>Java -&gt; C# substitutions</b>: <c>java.io.Serializable</c> is not implemented (no Java serialization in
/// the port); <c>serialVersionUID</c> is therefore omitted. <c>PaymentProcessor</c> is already ported into
/// <see cref="Compiere.Model"/> and declares the same two abstract methods (<c>ProcessCC</c>/<c>IsProcessedOK</c>),
/// which this class overrides. The Java <c>throws IllegalArgumentException</c> clause has no C# counterpart (no checked
/// exceptions).</para>
/// </remarks>
public class PP_Authorize : PaymentProcessor
{
    /// <summary>Status (Java <c>m_ok</c>).</summary>
    private bool m_ok = false;

    /// <summary>Process CC.</summary>
    /// <returns>processed ok.</returns>
    public override bool ProcessCC()
    {
        SetEncoded(true);
        return m_ok;
    }

    /// <summary>Is processed OK.</summary>
    /// <returns>true if OK.</returns>
    public override bool IsProcessedOK()
    {
        return m_ok;
    }
}
