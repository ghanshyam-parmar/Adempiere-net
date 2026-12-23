namespace Compiere.Util;

/// <summary>
/// Extended variable source used by change-detection logic.
/// Port of <c>org.compiere.util.Evaluatee2</c>.
/// </summary>
/// <remarks>
/// Note the Java contract: when an implementation is not sure whether a variable exists, <see cref="Has_Variable"/>
/// should return <see langword="true"/>.
/// </remarks>
public interface Evaluatee2 : Evaluatee
{
    /// <summary>Returns whether <paramref name="variableName"/> exists.</summary>
    bool Has_Variable(string? variableName);

    /// <summary>Returns the previous value of <paramref name="variableName"/>.</summary>
    string? Get_ValueOldAsString(string? variableName);
}
