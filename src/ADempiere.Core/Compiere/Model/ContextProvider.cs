namespace Compiere.Model;

/// <summary>Provides a context and the ability to show a URL.</summary>
public interface ContextProvider
{
    /// <summary>The context.</summary>
    IDictionary<string, object?> GetContext();

    /// <summary>Shows a URL in a window.</summary>
    void ShowURL(string? url, string? title);
}