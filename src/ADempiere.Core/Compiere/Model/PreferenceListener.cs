namespace Compiere.Model;

/// <summary>Listener notified after preferences are loaded.</summary>
public interface PreferenceListener
{
    /// <summary>Called after preferences have been loaded.</summary>
    void AfterLoadPreferences(IDictionary<string, object?> properties);
}