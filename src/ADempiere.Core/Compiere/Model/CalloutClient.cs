namespace Compiere.Model;

/// <summary>
/// Client Callout — warns when the attachment/archive storage method is changed
/// (Java <c>org.compiere.model.CalloutClient</c>, 58 Java lines; Java package <c>org.compiere.model</c> → C# namespace
/// <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>storeAttachmentOnFileSystem</c>/<c>storeArchiveOnFileSystem</c> methods defined by the <c>AD_Client.Callout</c>
/// strings dispatch to <see cref="StoreAttachmentOnFileSystem"/>/<see cref="StoreArchiveOnFileSystem"/>.</para>
/// <para>Both Java methods ignore their arguments and return a message key, which <c>GridTab.ProcessCallout</c> turns
/// into the user warning; there is no state to port and no Java member is omitted.</para>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Stage20</c> and then flattened by the
/// workspace's stage integration into <c>Compiere/Model</c>, so this file is part of the compiled project.</para>
/// </remarks>
public class CalloutClient : CalloutEngine
{
    /// <summary>
    /// Shows a warning message if the attachment storing method is changed (Java
    /// <c>storeAttachmentOnFileSystem</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns>The message key <c>StoreAttachmentWarning</c>.</returns>
    public string StoreAttachmentOnFileSystem(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        return "StoreAttachmentWarning";
    }

    /// <summary>
    /// Shows a warning message if the archive storing method is changed (Java
    /// <c>storeArchiveOnFileSystem</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="mTab">Tab.</param>
    /// <param name="mField">Field.</param>
    /// <param name="value">Value.</param>
    /// <returns>The message key <c>StoreArchiveWarning</c>.</returns>
    public string StoreArchiveOnFileSystem(IDictionary<string, object?> ctx, int windowNo, GridTab mTab,
        GridField mField, object? value)
    {
        return "StoreArchiveWarning";
    }
}
