namespace Compiere.Util;

/// <summary>
/// Source of variable values for expression evaluation.
/// Port of <c>org.compiere.util.Evaluatee</c>.
/// </summary>
/// <remarks>
/// The Java method name is <c>get_ValueAsString</c>; C# has no legal identifier with that shape, so the member is
/// <see cref="Get_ValueAsString"/> to keep the Java name recognisable.
/// </remarks>
public interface Evaluatee
{
    /// <summary>Returns the value of <paramref name="variableName"/>.</summary>
    string? Get_ValueAsString(string? variableName);
}
