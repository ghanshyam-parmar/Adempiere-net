using System.Globalization;
using System.Text;
using Compiere.Model.Core;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// Warehouse Locator Lookup Model.
/// Port of <c>org.compiere.model.MLocatorLookup</c> (the lookup model itself is <see cref="Lookup"/>).
/// </summary>
/// <remarks>
/// <para>Substitutions from Java:</para>
/// <list type="bullet">
/// <item><description>Java's <c>MLocatorLookup extends Lookup</c> is a Swing list model
/// (<c>AbstractListModel</c>/<c>MutableComboBoxModel</c>); the ported <see cref="Lookup"/> base keeps the data/selection
/// API and replaces the Swing notifications with the <see cref="Lookup.ContentsChanged"/> event. No Swing or
/// <c>java.awt</c> type is referenced here.</description></item>
/// <item><description>Java's <c>volatile LinkedHashMap&lt;Integer,MLocator&gt;</c> becomes a
/// <see cref="Dictionary{TKey,TValue}"/> keyed by <see cref="int"/> and the field stays <c>volatile</c>. A
/// <see cref="Dictionary{TKey,TValue}"/> does <b>not</b> guarantee insertion order, so the combo-box order produced by
/// <c>getData()</c> is the map's enumeration order instead of the <c>ORDER BY</c> order Java's
/// <c>LinkedHashMap</c> preserved (the SQL itself keeps Java's Warehouse/Value ordering). Java's boxed
/// <c>Integer</c> key equality is preserved: only a boxed/int value matches a cached key, a numeric string does
/// not — exactly as <c>LinkedHashMap.get(Object)</c> behaves with an <c>Integer</c> key.</description></item>
/// <item><description>Java's inner <c>class Loader extends Thread</c> is the nested <see cref="Loader"/>, which wraps a
/// <see cref="Thread"/> and exposes the same lifecycle (<c>start</c>→<see cref="Loader.Start"/>,
/// <c>run</c>→<see cref="Loader.Run"/>, <c>isAlive</c>→<see cref="Loader.IsAlive"/>,
/// <c>join</c>→<see cref="Loader.Join"/>, <c>interrupt</c>→<see cref="Loader.Interrupt"/>). Interruption is a
/// cooperative flag instead of <see cref="Thread.Interrupt"/>: the loader polls it at the same point where Java polls
/// <c>Thread.isInterrupted()</c> (once, before executing the query), so no <see cref="ThreadInterruptedException"/> can
/// escape from an ADO.NET call. Java's dispose busy-wait (<c>while (isAlive()) interrupt()</c>) is preserved.
/// <c>InterruptedException</c> becomes <see cref="Exception"/>, because <c>Thread.Join</c> surfaces
/// <see cref="ThreadInterruptedException"/>.</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement</c> with a positional parameter
/// list built in the same order as Java's <c>setInt(index++, …)</c> binds, a
/// <see cref="System.Data.Common.DbDataReader"/> released by <c>using</c>, and the <see cref="JdbcRead"/> accessors.
/// Java's <c>finally { DB.close(rs, pstmt); }</c> is the <c>using</c> scope; Java's <c>SQLException</c> becomes
/// <see cref="Exception"/> because the ADO.NET layer does not surface a JDBC exception type.</description></item>
/// <item><description><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>MRole.getDefault(ctx, false).addAccessSQL(…,
/// MRole.SQL_NOTQUALIFIED, MRole.SQL_RO)</c> → <c>MRole.GetDefault(ctx, false).AddAccessSQL(…)</c> with the ported
/// boolean constants.</description></item>
/// <item><description>Java's <c>Collection&lt;MLocator&gt;</c> is <see cref="ICollection{T}"/>; the iterator loop of
/// the four-argument <c>getData</c> is a <c>foreach</c> over the same live view of the cache.
/// <c>ArrayList&lt;Object&gt;</c> → <see cref="List{T}"/>; Java <c>final</c> class → <see langword="sealed"/>.</description></item>
/// <item><description><c>dispose()</c>, <c>loadComplete()</c> and <c>refresh()</c> are <c>@Override</c>s in Java, but the
/// ported <see cref="Lookup"/> base declares those members non-virtual, so <c>Dispose</c>,
/// <c>LoadComplete</c> and <c>Refresh</c> hide them with <c>new</c>. Call them through an
/// <see cref="MLocatorLookup"/> reference; a call through a <see cref="Lookup"/> reference reaches the base
/// implementation (Java would dispatch to the override).</description></item>
/// <item><description>Java dereferences <c>m_loader</c> without a null test in <c>get</c>, <c>getData()</c> and the
/// four-argument <c>getData</c>; after <c>dispose()</c> that would throw
/// <c>NullPointerException</c>. The port tests for <see langword="null"/> instead, so the caller sees the same empty
/// result rather than an exception; a call after disposal is still unsupported, as in Java.</description></item>
/// <item><description>Java declares the unused local <c>int rows = 0;</c> in <see cref="Loader.Run"/>; it is omitted
/// because CS0219 ("assigned but never used") is treated as an error in this port.</description></item>
/// <item><description>Java's commented-out sort block in the four-argument <c>getData</c> (a
/// <c>Collections.sort</c> on the locators) is not reproduced: it is commented out in Java and never executes.</description></item>
/// <item><description><c>implements Serializable</c> and <c>serialVersionUID</c> (on the lookup and on the loader) are not
/// carried over: .NET 8 formatter serialization is unavailable and no serialized form of a lookup exists in the
/// port.</description></item>
/// <item><description><c>Integer.parseInt(key.toString())</c> → <c>int.Parse(key.ToString(), CultureInfo.InvariantCulture)</c>;
/// a <see cref="FormatException"/> replaces <c>NumberFormatException</c>. Java string concatenation renders
/// <see langword="null"/> as <c>"null"</c>; the port uses the same <c>"&lt;" + value + "&gt;"</c> concatenation as the
/// ported <see cref="MLookup"/>.</description></item>
/// </list>
/// </remarks>
public class MLocatorLookup : Lookup
{
    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> m_ctx;

    /// <summary>C_Locator_ID (Java's protected field; never assigned in Java either, always 0).</summary>
    protected int C_Locator_ID;

    /// <summary>The Data Loader.</summary>
    private Loader? m_loader;

    /// <summary>Only Warehouse.</summary>
    private int m_only_Warehouse_ID = 0;

    /// <summary>Only Product.</summary>
    private int m_only_Product_ID = 0;

    /// <summary>Storage of data MLookups.</summary>
    /// <remarks>Java uses a <c>LinkedHashMap</c>; a <see cref="Dictionary{TKey,TValue}"/> does not guarantee insertion
    /// order (documented on the type). The field mirrors Java's <c>volatile</c> modifier and is reset to
    /// <see langword="null"/> by <c>dispose()</c> exactly as in Java.</remarks>
    private volatile Dictionary<int, MLocator> m_lookup = new();

    /// <summary>Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="WindowNo">Window no.</param>
    public MLocatorLookup(IDictionary<string, object?> ctx, int WindowNo)
        : base(DisplayType.TableDir, WindowNo)
    {
        m_ctx = ctx;
        //
        var loader = new Loader(this, Log);
        m_loader = loader;
        loader.Start();
    } // MLocator

    /// <summary>Dispose.</summary>
    /// <remarks>Java overrides <c>Lookup.dispose()</c>; the ported base declares <see cref="Lookup.Dispose"/> as
    /// non-virtual, so this member hides it. Java's <c>if (m_lookup != null)</c> test is dropped because the ported field
    /// is declared non-nullable (it is only nulled here).</remarks>
    public new void Dispose()
    {
        Log.Fine("C_Locator_ID=" + C_Locator_ID);
        var loader = m_loader;
        if (loader is not null)
        {
            while (loader.IsAlive())
            {
                loader.Interrupt();
            }
        }

        m_loader = null;
        m_lookup.Clear();
        m_lookup = null!;
        //
        base.Dispose();
    } // dispose

    /// <summary>Set Warehouse restriction.</summary>
    /// <param name="only_Warehouse_ID">Warehouse.</param>
    public void SetOnly_Warehouse_ID(int only_Warehouse_ID) => m_only_Warehouse_ID = only_Warehouse_ID; // setOnly_Warehouse_ID

    /// <summary>Get Only Warehouse.</summary>
    /// <returns>Warehouse.</returns>
    public int GetOnly_Warehouse_ID() => m_only_Warehouse_ID; // getOnly_Warehouse_ID

    /// <summary>Set Product restriction.</summary>
    /// <param name="only_Product_ID">Product.</param>
    public void SetOnly_Product_ID(int only_Product_ID) => m_only_Product_ID = only_Product_ID; // setOnly_Product_ID

    /// <summary>Get Only Product.</summary>
    /// <returns>Product.</returns>
    public int GetOnly_Product_ID() => m_only_Product_ID; // getOnly_Product_ID

    /// <summary>Wait until async Load Complete.</summary>
    /// <remarks>Java overrides <c>Lookup.loadComplete()</c>; the ported base declares it non-virtual, so this member
    /// hides it. Java catches <c>InterruptedException</c>; the port catches <see cref="Exception"/> because
    /// <c>Thread.Join</c> surfaces <see cref="ThreadInterruptedException"/>.</remarks>
    public new void LoadComplete()
    {
        var loader = m_loader;
        if (loader is not null)
        {
            try
            {
                loader.Join();
            }
            catch (Exception ie)
            {
                Log.Log(LogLevel.Severe, "Join interrupted", ie);
            }
        }
    } // loadComplete

    /// <summary>Get value.</summary>
    /// <param name="key">Key.</param>
    /// <returns>Value, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>getDirect(key, true, null)</c> resolves to the <c>GetDirect</c>
    /// overload of this class (its third parameter is the transaction name), not to the base class's
    /// <see cref="Lookup.GetDirect"/> flag.</remarks>
    public override NamePair? Get(object? key)
    {
        if (key is null)
        {
            return null;
        }

        // try cache
        var loc = GetFromLookup(key);
        if (loc is not null)
        {
            return new KeyNamePair(loc.M_Locator_ID, loc.ToString());
        }

        // Not found and waiting for loader
        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            Log.Fine("Waiting for Loader");
            LoadComplete();
            // is most current
            loc = GetFromLookup(key);
        }

        if (loc is not null)
        {
            return new KeyNamePair(loc.M_Locator_ID, loc.ToString());
        }

        // Try to get it directly
        return GetDirect(key, true, null);
    } // get

    /// <summary>Get Display value.</summary>
    /// <param name="value">Value.</param>
    /// <returns>String to display.</returns>
    public override string? GetDisplay(object? value)
    {
        if (value is null)
        {
            return "";
        }

        //
        var display = Get(value);
        if (display is null)
        {
            return "<" + value + ">";
        }

        return display.ToString();
    } // getDisplay

    /// <summary>The Lookup contains the key.</summary>
    /// <param name="key">Key.</param>
    /// <returns><see langword="true"/>, if lookup contains key.</returns>
    /// <remarks>Java's <c>m_lookup.containsKey(key)</c> with boxed <c>Integer</c> keys becomes a test on a boxed/int key;
    /// a numeric string does not match, exactly as in Java.</remarks>
    public override bool ContainsKey(object? key)
        => key is int locatorId && m_lookup.ContainsKey(locatorId); // containsKey

    /// <summary>Get Data Direct from Table.</summary>
    /// <param name="keyValue">Integer key value.</param>
    /// <param name="saveInCache">Save in cache.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Object directly loaded, or <see langword="null"/>.</returns>
    /// <remarks>This is Java's three-argument overload (third parameter is the transaction name); the ported
    /// <see cref="Lookup"/> base declares <see cref="Lookup.GetDirect"/> with a <c>cacheLocal</c> third parameter, which
    /// this overload does not replace.</remarks>
    public NamePair? GetDirect(object? keyValue, bool saveInCache, string? trxName)
    {
        var loc = GetMLocator(keyValue, trxName);
        if (loc is null)
        {
            return null;
        }

        //
        var key = loc.M_Locator_ID;
        if (saveInCache)
        {
            m_lookup[key] = loc;
        }

        return new KeyNamePair(key, loc.ToString());
    } // getDirect

    /// <summary>Get Data Direct from Table.</summary>
    /// <param name="keyValue">Integer key value.</param>
    /// <param name="trxName">Transaction.</param>
    /// <returns>Object directly loaded, or <see langword="null"/>.</returns>
    public MLocator? GetMLocator(object? keyValue, string? trxName)
    {
        // log.fine( "MLocatorLookup.getDirect " + keyValue.getClass() + "=" + keyValue);
        var M_Locator_ID = -1;
        try
        {
            M_Locator_ID = int.Parse(keyValue!.ToString()!, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            // as in Java: any parse failure (including a null key) leaves the id at -1
        }

        if (M_Locator_ID == -1)
        {
            Log.Log(LogLevel.Severe, "Invalid key=" + keyValue);
            return null;
        }

        //
        return new MLocator(m_ctx, M_Locator_ID, trxName);
    } // getMLocator

    /// <summary>Returns a string representation of the object.</summary>
    /// <returns>String representation.</returns>
    public override string ToString() => "MLocatorLookup[Size=" + m_lookup.Count + "]"; // toString

    /// <summary>Is Locator with key valid (Warehouse).</summary>
    /// <param name="key">Key.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValid(object? key)
    {
        if (key is null)
        {
            return true;
        }

        // try cache
        var loc = GetFromLookup(key);
        loc ??= GetMLocator(key, null);
        return IsValid(loc);
    } // isValid

    /// <summary>Is Locator with key valid (Warehouse).</summary>
    /// <param name="locator">Locator.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsValid(MLocator? locator)
    {
        if (locator is null || GetOnly_Warehouse_ID() == 0)
        {
            return true;
        }

        // Warehouse OK - Product check
        if (GetOnly_Warehouse_ID() == locator.M_Warehouse_ID)
        {
            return locator.IsCanStoreProduct(GetOnly_Product_ID());
        }

        return false;
    } // isValid

    /// <summary>Return info as ArrayList containing Locator, waits for the loader to finish.</summary>
    /// <returns>Collection of lookup values.</returns>
    /// <remarks>Java returns <c>m_lookup.values()</c> (the live collection view); the port returns the dictionary's
    /// <c>ValueCollection</c>, which is the same live view. Java's
    /// <c>log.severe("Join interrupted - " + ie.getMessage())</c> is <see cref="CLogger.Severe"/>.</remarks>
    public ICollection<MLocator> GetData()
    {
        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            Log.Fine("Waiting for Loader");
            try
            {
                loader.Join();
            }
            catch (Exception ie)
            {
                Log.Severe("Join interrupted - " + ie.Message);
            }
        }

        return m_lookup.Values;
    } // getData

    /// <summary>Return data as sorted ArrayList.</summary>
    /// <param name="mandatory">Mandatory.</param>
    /// <param name="onlyValidated">Only validated (ignored, as in Java).</param>
    /// <param name="onlyActive">Only active (ignored, as in Java).</param>
    /// <param name="temporary">Force load for temporary display (ignored, as in Java).</param>
    /// <returns><see cref="List{T}"/> of lookup values.</returns>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        // create list
        var collection = GetData();
        var list = new List<object?>(collection.Count);
        foreach (var loc in collection)
        {
            if (IsValid(loc)) // only valid warehouses
            {
                list.Add(loc);
            }
        }

        //	Sort Data (commented out in Java)
        //	MLocator l = new MLocator (m_ctx, 0);
        //	if (!mandatory)
        //		list.add (l);
        //	Collections.sort (list, l);
        return list;
    } // getArray

    /// <summary>Refresh Values.</summary>
    /// <returns>New size of lookup.</returns>
    /// <remarks>Java overrides <c>Lookup.refresh()</c>; the ported base declares it non-virtual, so this member hides
    /// it. Java's empty <c>catch (InterruptedException ie)</c> is the same empty catch here.</remarks>
    public new int Refresh()
    {
        Log.Fine("start");
        var loader = new Loader(this, Log);
        m_loader = loader;
        loader.Start();
        try
        {
            loader.Join();
        }
        catch (Exception)
        {
            // as in Java: the interrupted join is ignored
        }

        Log.Info("#" + m_lookup.Count);
        return m_lookup.Count;
    } // refresh

    /// <summary>Get underlying fully qualified Table.Column Name.</summary>
    /// <returns>Table.ColumnName.</returns>
    public override string? GetColumnName() => "M_Locator.M_Locator_ID"; // getColumnName

    /// <summary>Returns the cached locator for a boxed/int key.</summary>
    /// <param name="key">Key.</param>
    /// <returns>The cached locator, or <see langword="null"/>.</returns>
    /// <remarks>Java's <c>(MLocator) m_lookup.get(key)</c>: only an <c>Integer</c> key matches a cache entry, which is
    /// what <c>key is int</c> reproduces for the ported <see cref="int"/>-keyed map.</remarks>
    private MLocator? GetFromLookup(object? key)
        => key is int locatorId && m_lookup.TryGetValue(locatorId, out var loc) ? loc : null;

    /// <summary>Loader.</summary>
    /// <remarks>Java's <c>class Loader extends Thread implements Serializable</c>; see the type remarks for the
    /// thread/interrupt substitution. The loader body is Java's <c>run()</c>. It keeps Java's non-static inner-class
    /// access to the owning lookup's private cache and context.</remarks>
    private sealed class Loader
    {
        private readonly MLocatorLookup m_owner;
        private readonly CLogger m_log;
        private readonly Thread m_thread;
        private volatile bool m_interrupted;

        /// <summary>Loader.</summary>
        /// <param name="owner">Owning lookup.</param>
        /// <param name="log">Logger (the owner's <see cref="Lookup.Log"/>, as Java reuses the inherited <c>log</c>).</param>
        public Loader(MLocatorLookup owner, CLogger log)
        {
            m_owner = owner;
            m_log = log;
            m_thread = new Thread(Run) { Name = "MLocatorLookup" };
        } // Loader

        /// <summary>Load Lookup.</summary>
        public void Run()
        {
            // log.config("MLocatorLookup Loader.run " + m_AD_Column_ID);
            // Set Info - see VLocator.actionText
            var local_only_warehouse_id = m_owner.GetOnly_Warehouse_ID(); // [ 1674891 ] MLocatorLookup - weird error
            var local_only_product_id = m_owner.GetOnly_Product_ID();

            var sql = new StringBuilder("SELECT * FROM M_Locator ");
            sql.Append(" WHERE IsActive='Y'");

            if (local_only_warehouse_id != 0)
            {
                sql.Append(" AND M_Warehouse_ID=?");
            }

            if (local_only_product_id != 0)
            {
                sql.Append(" AND (IsDefault='Y' ") // Default Locator
                    .Append("OR EXISTS (SELECT * FROM M_Product p ") // Product Locator
                    .Append("WHERE p.M_Locator_ID=M_Locator.M_Locator_ID AND p.M_Product_ID=?)")
                    .Append("OR EXISTS (SELECT * FROM M_Storage s ") // Storage Locator
                    .Append("WHERE s.M_Locator_ID=M_Locator.M_Locator_ID AND s.M_Product_ID=?))");
            }

            sql.Append(" ORDER BY ");
            if (local_only_warehouse_id == 0)
            {
                sql.Append("(SELECT wh.Name FROM M_Warehouse wh WHERE wh.M_Warehouse_ID=M_Locator.M_Warehouse_ID),");
            }

            sql.Append("M_Locator.Value");
            var finalSql = MRole.GetDefault(m_owner.m_ctx, false).AddAccessSQL(
                sql.ToString(), "M_Locator", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
            if (IsInterrupted())
            {
                m_log.Log(LogLevel.Severe, "Interrupted");
                return;
            }

            // Reset
            m_owner.m_lookup.Clear();

            // Java binds with setInt(index++, ...) in the same order as the '?' placeholders
            var parameters = new List<object?>();
            if (local_only_warehouse_id != 0)
            {
                parameters.Add(m_owner.GetOnly_Warehouse_ID());
            }

            if (local_only_product_id != 0)
            {
                parameters.Add(m_owner.GetOnly_Product_ID());
                parameters.Add(m_owner.GetOnly_Product_ID());
            }

            try
            {
                using var pstmt = DB.PrepareStatement(finalSql, parameters);
                using var rs = pstmt.ExecuteReader();
                //
                while (rs.Read())
                {
                    var loc = new MLocator(m_owner.m_ctx, rs, null);
                    var M_Locator_ID = loc.M_Locator_ID;
                    m_owner.m_lookup[M_Locator_ID] = loc;
                }
            }
            catch (Exception e)
            {
                m_log.Log(LogLevel.Severe, finalSql, e);
            }

            m_log.Fine("Complete #" + m_owner.m_lookup.Count);
            if (m_owner.m_lookup.Count == 0)
            {
                m_log.Finer(finalSql);
            }
        } // run

        /// <summary>Starts the loader thread.</summary>
        public void Start() => m_thread.Start();

        /// <summary>Whether the loader thread is running.</summary>
        /// <returns><see langword="true"/> while the thread is alive.</returns>
        public bool IsAlive() => m_thread.IsAlive;

        /// <summary>Requests interruption; the loader polls this flag at the same point as Java's
        /// <c>Thread.isInterrupted()</c>.</summary>
        public void Interrupt() => m_interrupted = true;

        /// <summary>Whether interruption was requested.</summary>
        /// <returns><see langword="true"/> after <see cref="Interrupt"/>.</returns>
        public bool IsInterrupted() => m_interrupted;

        /// <summary>Waits for the loader thread to finish.</summary>
        public void Join() => m_thread.Join();
    } // Loader
} // MLocatorLookup
