namespace Compiere.Model;

/// <summary>Document action customisation contract.</summary>
/// <remarks>Port of <c>org.compiere.model.DocOptions</c>.</remarks>
public interface DocOptions
{
    /// <summary>Customises the valid document actions, returning the new option count.</summary>
    int CustomizeValidActions(string? docStatus, object? processing, string? orderType, string? isSoTrx,
        int adTableId, string?[]? docAction, string?[]? options, int index);
}
