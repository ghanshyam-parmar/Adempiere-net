namespace Adempiere.Exceptions;

/// <summary>
/// Exception thrown by a model validator; <see cref="IsPassOn"/> tells
/// <c>ModelValidationEngine</c> whether the exception must be passed on to the caller instead of being handled like an
/// ordinary error.
/// Port of <c>org.adempiere.exceptions.ModelValidatorException</c> (56 Java lines).
/// </summary>
/// <remarks>
/// Java extends <c>AdempiereException</c> with the <c>(language, message, params)</c> constructor; the port uses the
/// same base and delegates to its matching constructor. <c>serialVersionUID</c> is omitted (no Java serialization).
/// </remarks>
public class ModelValidatorException : AdempiereException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="language">Language (Java <c>language</c>).</param>
    /// <param name="message">Message (Java <c>message</c>).</param>
    /// <param name="parameters">Message parameters (Java <c>params</c>).</param>
    /// <param name="passOn">Whether the engine must pass the exception on (Java <c>passOn</c>).</param>
    public ModelValidatorException(string? language, string? message, object?[]? parameters, bool passOn)
        : base(language, message, parameters)
    {
        IsPassOn = passOn;
    }

    /// <summary>Whether the engine must pass the exception on (Java <c>isPassOn()</c>).</summary>
    public bool IsPassOn { get; }
}
