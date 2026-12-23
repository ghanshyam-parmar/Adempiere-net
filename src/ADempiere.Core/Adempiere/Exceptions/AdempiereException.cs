namespace Adempiere.Exceptions;

/// <summary>
/// Base exception for errors in the ADempiere core.
/// Port of <c>org.adempiere.exceptions.AdempiereException</c>.
/// </summary>
/// <remarks>
/// Java overrides <c>getLocalizedMessage()</c> to run the message through <c>Msg.parseTranslation</c>; .NET has no
/// separate localized-message member, so the port exposes <see cref="GetLocalizedMessage"/> as a new method and
/// leaves <see cref="Exception.Message"/> untouched. Callers that want Adempiere's behaviour must call it
/// explicitly.
/// </remarks>
public class AdempiereException : Exception
{
    /// <summary>Creates an exception using the most recently saved logger error, or <c>UnknownError</c>.</summary>
    public AdempiereException()
        : this(Compiere.Util.CLogger.RetrieveError()?.Name ?? "UnknownError")
    {
    }

    /// <summary>Creates an exception with a message.</summary>
    public AdempiereException(string? message)
        : base(message)
    {
    }

    /// <summary>Creates an exception with a translated message for <paramref name="language"/>.</summary>
    public AdempiereException(string? language, string? message, object?[]? parameters)
        : base(Compiere.Util.Msg.GetMsg(language, message, parameters))
    {
        Language = language;
    }

    /// <summary>Creates an exception wrapping <paramref name="cause"/>.</summary>
    public AdempiereException(Exception? cause)
        : base(cause?.Message, cause)
    {
    }

    /// <summary>Creates an exception with a message and optional cause.</summary>
    public AdempiereException(string? message, Exception? cause)
        : base(message, cause)
    {
    }

    /// <summary>Language supplied to the localized constructor, if any.</summary>
    public string? Language { get; }

    /// <summary>Returns the message translated through the <c>@token@</c> dictionary.</summary>
    public virtual string GetLocalizedMessage()
        => Compiere.Util.Msg.ParseTranslation(GetCtx(), Message);

    /// <summary>Returns the context used for translation.</summary>
    protected IDictionary<string, object?> GetCtx() => Compiere.Util.Env.GetCtx();
}
