namespace Adempiere.Base;

/// <summary>A persistable object.</summary>
/// <remarks>Port of <c>org.adempiere.base.I_Persistent</c>.</remarks>
public interface I_Persistent
{
    /// <summary>Saves the object.</summary>
    bool Save();
}
