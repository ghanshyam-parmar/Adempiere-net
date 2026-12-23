namespace Adempiere.Engine;

/// <summary>
/// Cost engine registry: one <see cref="CostEngine"/> per client, with a global (client 0) engine as fallback and as
/// default.
/// Port of <c>org.adempiere.engine.CostEngineFactory</c> (34 lines).
/// </summary>
/// <remarks>
/// <para>Substitutions: <c>HashMap&lt;Integer, CostEngine&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> of
/// <see cref="int"/>/<see cref="CostEngine"/>; <c>getCostEngine</c> → <see cref="GetCostEngine"/> and
/// <c>registerCostEngine</c> → <see cref="RegisterCostEngine"/>.</para>
/// <para>Java's map is a plain <c>HashMap</c> and is not synchronized there either, so the same caveat applies: the
/// registry is not thread-safe. The semantics of the lookup are kept exactly — an engine registered for a positive
/// client id is returned, a missing one falls back to the client-0 engine, and only when that is missing too is a new
/// engine created and registered under the requested client id (which can be a positive client id, so the created
/// engine does not become the fallback for the others).</para>
/// </remarks>
public class CostEngineFactory
{
    /// <summary>Registered cost engines, keyed by client.</summary>
    private static readonly Dictionary<int, CostEngine> s_engines = new();

    /// <summary>Gets the cost engine of a client, creating and registering the default one when none exists.</summary>
    /// <param name="adClientId">Client; a positive client falls back to the client-0 engine when it has none.</param>
    /// <returns>The cost engine of the client.</returns>
    public static CostEngine GetCostEngine(int adClientId)
    {
        s_engines.TryGetValue(adClientId, out var engine);
        // Fallback to global engine
        if (engine is null && adClientId > 0)
        {
            s_engines.TryGetValue(0, out engine);
        }
        // Create Default Engine
        if (engine is null)
        {
            engine = new CostEngine();
            s_engines[adClientId] = engine;
        }

        return engine;
    }

    /// <summary>Registers a cost engine for a client, replacing the one currently registered.</summary>
    /// <param name="adClientId">Client.</param>
    /// <param name="engine">Cost engine to register.</param>
    public static void RegisterCostEngine(int adClientId, CostEngine engine)
    {
        s_engines[adClientId] = engine;
    }
}
