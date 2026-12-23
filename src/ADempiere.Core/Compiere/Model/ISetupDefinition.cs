namespace Compiere.Model;

/// <summary>A setup definition that performs a step and returns a result message.</summary>
public interface ISetupDefinition
{
    /// <summary>Runs the definition.</summary>
    string? DoIt(IDictionary<string, object?> context, string? transactionName);
}