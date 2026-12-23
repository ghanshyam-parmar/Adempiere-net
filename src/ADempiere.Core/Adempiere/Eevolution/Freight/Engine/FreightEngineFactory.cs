namespace Adempiere.Eevolution.Freight.Engine;

/// <summary>
/// Factory of freight engines per client (falling back to the global engine 0).
/// Port of <c>org.eevolution.freight.engine.FreightEngineFactory</c> (41 Java lines).
/// </summary>
public class FreightEngineFactory
{
    private static readonly Dictionary<int, FreightEngine> Engines = [];

    /// <summary>Gets the freight engine of a client (Java <c>getFreightEngine</c>).</summary>
    /// <param name="clientId">the client id.</param>
    /// <returns>the engine.</returns>
    public static FreightEngine GetFreightEngine(int clientId)
    {
        if (!Engines.TryGetValue(clientId, out var engine))
        {
            //	Fallback to global engine.
            if (clientId > 0)
            {
                _ = Engines.TryGetValue(0, out engine);
            }

            //	Create Default Engine.
            if (engine is null)
            {
                engine = new FreightEngine();
                Engines[clientId] = engine;
            }
        }

        return engine;
    }
}
