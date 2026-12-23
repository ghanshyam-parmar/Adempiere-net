using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// An intelligent mutable combo-box model that determines what can be cached.
/// Port of <c>org.compiere.model.MLookup</c>.
/// </summary>
/// <remarks>
/// <para>Substitutions from Java:</para>
/// <list type="bullet">
/// <item><description>Java's <c>MLookup</c> extends <c>Lookup</c>, which extends
/// <c>javax.swing.AbstractListModel</c> and implements <c>MutableComboBoxModel</c>; the ported base class keeps the
/// data/selection API and replaces the Swing notifications with an event (see <see cref="Lookup"/>). No Swing or
/// <c>java.awt</c> type is referenced here.</description></item>
/// <item><description>Java's inner <c>MLoader extends Thread</c> becomes the nested <see cref="MLoader"/>, which wraps a
/// <see cref="Thread"/> and exposes the same lifecycle (<c>start</c>→<see cref="MLoader.Start"/>, <c>run</c>→
/// <see cref="MLoader.Run"/>, <c>isAlive</c>→<see cref="MLoader.IsAlive"/>, <c>join</c>→<see cref="MLoader.Join"/>,
/// <c>interrupt</c>→<see cref="MLoader.Interrupt"/>). Interruption is a cooperative flag instead of
/// <see cref="Thread.Interrupt"/>: the loader polls it every 20 rows exactly where Java polls
/// <c>Thread.isInterrupted()</c>, so no <see cref="ThreadInterruptedException"/> can escape from an ADO.NET call. The
/// wrapper thread keeps .NET's default foreground mode, which matches Java's non-daemon <c>Thread</c> default (the
/// ported <see cref="Compiere.Util.Task"/> chooses a background thread for its child-process case).</description></item>
/// <item><description><c>LinkedHashMap&lt;Object,Object&gt; m_lookup</c> → <see cref="Dictionary{TKey,TValue}"/> with
/// <see cref="object"/> keys and nullable values (the type <see cref="MLookupCache"/> expects). A <c>Dictionary</c> does
/// <b>not</b> guarantee insertion order, so the combo-box order is the map's enumeration order rather than the
/// <c>SELECT</c> order Java preserved. The field stays <see langword="volatile"/> as in Java; the map itself is not
/// synchronized, exactly like the Java <c>LinkedHashMap</c>.</description></item>
/// <item><description>Java <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of the context; Java
/// <c>ArrayList</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/>.</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <c>DB.PrepareStatement(sql, parameters, trxName)</c>,
/// a <see cref="System.Data.Common.DbDataReader"/> released by <c>using</c>, and the <see cref="JdbcRead"/>
/// accessors, which reproduce JDBC's one-based ordinals translated to zero-based and its NULL coercion. The JDBC
/// <c>setInt/setString(1, …)</c> binds become the statement's positional parameter array. Java's <c>SQLException</c>
/// becomes <see cref="Exception"/>: the ADO.NET layer does not surface a JDBC exception type, exactly as in the
/// <see cref="MLookupInfo"/> port.</description></item>
/// <item><description><c>java.util.logging.Level</c> → <see cref="LogLevel"/>. Java's <c>CLogMgt.isLevelFiner()</c> has no
/// counterpart in the ported <see cref="CLogMgt"/> slice and is expressed as
/// <c>CLogMgt.IsEnabled(LogLevel.Finer)</c>, which is the same <c>level &lt;= FINER</c> test.</description></item>
/// <item><description><c>Env.parseContext</c> is not part of the ported <see cref="Env"/> slice; the exact body of
/// Java's method (it only needs <c>Env.getContext</c>) is carried as the private
/// <see cref="ParseContext"/> helper. When <see cref="Env"/> gains the method, the two call sites should use it.</description></item>
/// <item><description><c>DB.isSOTrx(TableName, whereClause)</c> is not part of the ported <see cref="DB"/> slice; the
/// private <see cref="IsSOTrx"/> helper is a line-for-line copy of the Java method (including its <c>…Line</c> header
/// fallback). It should move back to <see cref="DB"/> when that method is ported.</description></item>
/// <item><description><c>Env.setContext(ctx, Env.WINDOW_MLOOKUP, Column_ID, KeyColumn, sql)</c> (a diagnostic breadcrumb)
/// is not ported either; the same entry (<c>"1111|Column_ID|KeyColumn"</c>) is written to the context dictionary
/// directly, using the local constant <c>WINDOW_MLOOKUP</c> whose value is Java's <c>Env.WINDOW_MLOOKUP</c>.</description></item>
/// <item><description><c>dispose()</c>, <c>loadComplete()</c>, <c>removeAllElements()</c>, <c>refresh()</c>,
/// <c>isValidated()</c>, <c>getValidation()</c>, <c>hasInactive()</c>, <c>getZoom()</c>, <c>getZoom(MQuery)</c>,
/// <c>getZoomQuery()</c> and <c>getInfoFactoryClass()</c> are <c>@Override</c>s in Java, but the ported
/// <see cref="Lookup"/> base declares those members non-virtual, so they are hidden with <c>new</c> (the C# method
/// names are <see cref="Dispose"/>, <see cref="LoadComplete"/>, <see cref="RemoveAllElements"/>, <see cref="Refresh()"/>,
/// <see cref="IsValidated"/>, <see cref="GetValidation"/>, <see cref="HasInactive"/>, <see cref="GetZoom()"/>,
/// <see cref="GetZoom(MQuery)"/>, <see cref="GetZoomQuery"/> and
/// <see cref="GetInfoFactoryClass"/>). Call them through an <see cref="MLookup"/> reference; a call through a
/// <see cref="Lookup"/> reference reaches the base implementation (Java would dispatch to the override).</description></item>
/// <item><description><c>implements Serializable</c> and <c>serialVersionUID</c> are not carried over: .NET 8 formatter
/// serialization is unavailable and no serialized form of a lookup exists in the port.</description></item>
/// <item><description>Java's defensive <c>null</c> tests on <see cref="MLookupInfo"/> fields that the ported DTO declares
/// non-null (<c>KeyColumn</c>, <c>QueryDirect</c>, <c>TableName</c>) are dropped; the DTO constructor already rejects a
/// null key column and the remaining fields default to <c>""</c>.</description></item>
/// <item><description><see cref="Dictionary{TKey,TValue}"/> rejects a <see langword="null"/> key where
/// <c>HashMap</c>/<c>LinkedHashMap</c> accepted one. The two places where Java could cache under a SQL NULL
/// (<c>ContainsKey(null)</c> and a NULL <c>Value</c> column) therefore skip that entry; neither key is ever supplied to
/// a lookup, so the observable behaviour is unchanged.</description></item>
/// <item><description>The ported <see cref="NamePair"/> constructors store a <see langword="null"/> name as <c>""</c>,
/// where the Java constructors reject it; a NULL name column therefore yields an empty display instead of an
/// exception. Java string concatenation also renders <c>null</c> as <c>"null"</c>, which the inactive-name marker
/// below spells out explicitly.</description></item>
/// <item><description>Java overrides <c>equals</c> only; C# demands <see cref="GetHashCode"/> alongside
/// <see cref="Equals"/> (CS0659 is treated as an error in this port), implemented consistently with
/// <see cref="Equals"/>.</description></item>
/// </list>
/// </remarks>
public sealed class MLookup : Lookup
{
    /// <summary>Inactive marker start.</summary>
    public const string INACTIVE_S = "~";

    /// <summary>Inactive marker end.</summary>
    public const string INACTIVE_E = "~";

    /// <summary>Number of max rows to load.</summary>
    private const int MAX_ROWS = 10000;

    /// <summary>Indicator for null (Java's <c>Integer.valueOf(-1)</c>).</summary>
    /// <remarks>The boxed <see cref="object"/> keeps Java's <c>Integer.equals(Object)</c> semantics: a boxed
    /// <see cref="long"/> <c>-1</c> does not match.</remarks>
    private static readonly object MINUS_ONE = -1;

    /// <summary>WindowNo for MLookup (Java's <c>Env.WINDOW_MLOOKUP</c>).</summary>
    /// <remarks>Copied from <c>org.compiere.util.Env</c> because the ported <see cref="Env"/> slice does not expose the
    /// window-number constants.</remarks>
    private const int WINDOW_MLOOKUP = 1111;

    /// <summary>The Lookup Info Value Object.</summary>
    /// <remarks>Assigned in the constructor and reset to <see langword="null"/> by <see cref="Dispose"/> exactly as in
    /// Java; the <c>null!</c> suppression keeps the rest of the port free of null-state noise (after disposal the
    /// instance is unusable, as in Java, where the field access throws <c>NullPointerException</c>).</remarks>
    private MLookupInfo m_info = null!;

    /// <summary>Storage of data Key-NamePair.</summary>
    /// <remarks>Java uses a <c>LinkedHashMap</c>; a <see cref="Dictionary{TKey,TValue}"/> does not guarantee insertion
    /// order (documented on the type). The field mirrors Java's <c>volatile</c> modifier.</remarks>
    private volatile Dictionary<object, object?> m_lookup = new();

    /// <summary>The Data Loader.</summary>
    private MLoader? m_loader;

    /// <summary>All Data loaded.</summary>
    private bool m_allLoaded;

    /// <summary>Inactive records exists.</summary>
    private bool m_hasInactive;

    /// <summary>Refreshing - disable cashing.</summary>
    private bool m_refreshing;

    /// <summary>Next Read for Parent, in milliseconds (Java's <c>System.currentTimeMillis()</c> base).</summary>
    private long m_nextRead;

    /// <summary>Save getDirect last return value.</summary>
    private Dictionary<object, object?>? m_lookupDirect;

    /// <summary>Save last unsuccessful.</summary>
    private object? m_directNullKey;

    /// <summary>MLookup Constructor.</summary>
    /// <param name="info">Info.</param>
    /// <param name="tabNo">Tab no.</param>
    /// <remarks>As in Java, <paramref name="tabNo"/> is not used (the asynchronous loader priority is not configured);
    /// it is kept for signature compatibility with <c>MLookupFactory</c>.</remarks>
    public MLookup(MLookupInfo info, int tabNo)
        : base(info.DisplayType, info.WindowNo)
    {
        m_info = info;
        Log.Fine(m_info.KeyColumn);

        // load into local lookup, if already cached
        if (MLookupCache.LoadFromCache(m_info, m_lookup))
        {
            return;
        }

        // Don't load Search or CreatedBy/UpdatedBy
        if (m_info.DisplayType == DisplayType.Search
            || m_info.IsCreadedUpdatedBy)
        {
            return;
        }

        // Don't load Parents/Keys
        if (m_info.IsParent || m_info.IsKey)
        {
            m_hasInactive = true; // creates focus listener for dynamic loading
            return;               // required when parent needs to be selected (e.g. price from product)
        }

        //
        //m_loader = new MLoader();
        //if (TabNo != 0)
        //    m_loader.setPriority(Thread.NORM_PRIORITY - 1);
        //m_loader.start();
        //m_loader.run();       // test sync call
    } // MLookup

    /// <summary>Dispose.</summary>
    /// <remarks>Java overrides <c>Lookup.dispose()</c>; the ported base declares <see cref="Lookup.Dispose"/> as
    /// non-virtual, so this member hides it (call it through <see cref="MLookup"/>). The Java
    /// <c>Thread.interrupt()</c> becomes the cooperative <see cref="MLoader.Interrupt"/> flag.</remarks>
    public new void Dispose()
    {
        if (m_info != null)
        {
            Log.Fine(m_info.KeyColumn + ": dispose");
        }

        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            loader.Interrupt();
        }

        m_loader = null;
        //
        if (m_lookup != null)
        {
            m_lookup.Clear();
        }

        m_lookup = null!;
        if (m_lookupDirect != null)
        {
            m_lookupDirect.Clear();
        }

        m_lookupDirect = null;
        //
        m_info = null!;
        //
        base.Dispose();
    } // dispose

    /// <summary>Wait until async Load Complete.</summary>
    /// <remarks>Java overrides <c>Lookup.loadComplete()</c>; the ported base declares it non-virtual, so this member
    /// hides it. Java catches <c>InterruptedException</c>; the port catches <see cref="Exception"/> because
    /// <see cref="Thread.Join"/> surfaces <see cref="ThreadInterruptedException"/> and
    /// <see cref="ThreadStateException"/>.</remarks>
    public new void LoadComplete()
    {
        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            try
            {
                loader.Join();
                m_loader = null;
            }
            catch (Exception ie)
            {
                Log.Log(LogLevel.Severe, m_info.KeyColumn + ": Interrupted", ie);
            }
        }
    } // loadComplete

    /// <summary>Get value (name) for key. If not found return null.</summary>
    /// <param name="key">Key (<see cref="int"/> for keys or <see cref="string"/> for lists).</param>
    /// <returns>Value, or <see langword="null"/>.</returns>
    public override NamePair? Get(object? key)
    {
        if (key is null || MINUS_ONE.Equals(key)) // indicator for null
        {
            return null;
        }

        // auto refresh parent lookup
        if (m_info.IsParent)
        {
            if (m_nextRead > 0 && m_nextRead < NowMilliseconds())
            {
                m_lookup.Clear();
                if (m_lookupDirect is not null)
                {
                    m_lookupDirect.Clear();
                }
            }

            m_nextRead = NowMilliseconds() + 5000; // 5 sec
        }

        // try cache
        if (m_lookup.TryGetValue(key, out var cachedLookup))
        {
            var cachedValue = (NamePair?)cachedLookup;
            if (cachedValue is not null)
            {
                return cachedValue;
            }
        }

        // Not found and waiting for loader
        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            Log.Finer(m_info.KeyColumn + ": waiting for Loader");
            LoadComplete();
            // is most current
            if (m_lookup.TryGetValue(key, out cachedLookup))
            {
                var loadedValue = (NamePair?)cachedLookup;
                if (loadedValue is not null)
                {
                    return loadedValue;
                }
            }
        }

        // Always check for parents - not if we SQL was validated and completely loaded
        if (!m_info.IsParent && m_info.IsValidated && m_allLoaded)
        {
            Log.Finer(m_info.KeyColumn + ": <NULL> - " + key
                + "; Size=" + m_lookup.Count);
            // also for new values and inactive ones
            return GetDirect(key, false, true); // cache locally
        }

        Log.Finest(m_info.KeyColumn + ": " + key
            + "; Size=" + m_lookup.Count + "; Validated=" + m_info.IsValidated
            + "; All Loaded=" + m_allLoaded + "; HasInactive=" + m_hasInactive);
        // never loaded
        if (!m_allLoaded
            && m_lookup.Count == 0
            && !m_info.IsCreadedUpdatedBy
            && !m_info.IsParent
            && GetDisplayType() != DisplayType.Search)
        {
            var syncLoader = new MLoader(this, Log);
            m_loader = syncLoader;
            syncLoader.Run(); // sync!
            if (m_lookup.TryGetValue(key, out cachedLookup))
            {
                var syncValue = (NamePair?)cachedLookup;
                if (syncValue is not null)
                {
                    return syncValue;
                }
            }
        }

        // Try to get it directly
        var cacheLocal = m_info.IsValidated;
        return GetDirect(key, false, cacheLocal); // do NOT cache
    } // get

    /// <summary>Get Display value (name). If not found return key embedded in inactive signs.</summary>
    /// <param name="key">Key.</param>
    /// <returns>Value.</returns>
    public override string? GetDisplay(object? key)
    {
        if (key is null)
        {
            return "";
        }

        //
        var display = Get(key);
        if (display is null)
        {
            return "<" + key + ">";
        }

        return display.ToString();
    } // getDisplay

    /// <summary>The Lookup contains the key.</summary>
    /// <param name="key">Key.</param>
    /// <returns><see langword="true"/> if the key is known.</returns>
    /// <remarks>Java allows a null key in <c>containsKey</c> because <c>HashMap</c> does; a
    /// <see cref="Dictionary{TKey,TValue}"/> does not, so a null key short-circuits to the same
    /// <see langword="false"/> result.</remarks>
    public override bool ContainsKey(object? key)
    {
        // should check direct too
        if (key is not null && m_lookup.ContainsKey(key))
        {
            return true;
        }

        if (m_lookup.Count > 0)
        {
            return false;
        }

        return Get(key) is not null;
    } // containsKey

    /// <summary>The lookup info.</summary>
    /// <returns>The info value object.</returns>
    public MLookupInfo GetLookupInfo() => m_info;

    /// <summary>Returns a string representation of the object.</summary>
    /// <returns>String representation.</returns>
    public override string ToString()
        => "MLookup[" + m_info.KeyColumn + ",Column_ID=" + m_info.Column_ID
            + ",Size=" + m_lookup.Count + ",Validated=" + IsValidated()
            + "-" + GetValidation()
            + "]"; // toString

    /// <summary>Indicates whether some other object is "equal to" this one.</summary>
    /// <param name="obj">The reference object with which to compare.</param>
    /// <returns><see langword="true"/> when both lookups share the same <c>AD_Column_ID</c>.</returns>
    public override bool Equals(object? obj)
    {
        if (obj is MLookup ll)
        {
            if (ll.m_info.Column_ID == m_info.Column_ID)
            {
                return true;
            }
        }

        return false;
    } // equals

    /// <summary>Hash code consistent with <see cref="Equals"/>.</summary>
    /// <returns>The <c>AD_Column_ID</c>.</returns>
    /// <remarks>Java does not override <c>hashCode</c>; C# requires it whenever <see cref="Equals"/> is overridden
    /// (CS0659). The value is consistent with <see cref="Equals"/>, which is the only contract C# enforces.</remarks>
    public override int GetHashCode() => m_info.Column_ID;

    /// <summary>Return Size.</summary>
    /// <returns>Size.</returns>
    public int Size() => m_lookup.Count; // size

    /// <summary>Is it all loaded.</summary>
    /// <returns><see langword="true"/> if all rows were loaded.</returns>
    public bool IsAllLoaded() => m_allLoaded; // isAllLoaded

    /// <summary>Is the List fully Validated.</summary>
    /// <returns><see langword="true"/> if validated.</returns>
    /// <remarks>Java overrides <c>Lookup.isValidated()</c>; the ported base declares it non-virtual, so this member
    /// hides it.</remarks>
    public new bool IsValidated()
    {
        if (m_info == null)
        {
            return false;
        }

        return IsValidated(m_info);
    } // isValidated

    /// <summary>Get Validation SQL.</summary>
    /// <returns>Validation SQL.</returns>
    /// <remarks>Java overrides <c>Lookup.getValidation()</c>; the ported base declares it non-virtual, so this member
    /// hides it.</remarks>
    public new string GetValidation() => m_info.ValidationCode; // getValidation

    /// <summary>Get Reference Value.</summary>
    /// <returns>Reference value.</returns>
    public int GetAD_Reference_Value_ID() => m_info.AD_Reference_Value_ID; // getAD_Reference_Value_ID

    /// <summary>Has inactive elements in list.</summary>
    /// <returns><see langword="true"/> if the list contains inactive values.</returns>
    /// <remarks>Java overrides <c>Lookup.hasInactive()</c>; the ported base declares it non-virtual, so this member
    /// hides it.</remarks>
    public new bool HasInactive() => m_hasInactive; // hasInactive

    /// <summary>Return info as List containing Value/KeyNamePair.</summary>
    /// <param name="onlyValidated">Only validated.</param>
    /// <param name="loadParent">Get data even for parent lookups.</param>
    /// <returns>List.</returns>
    private List<object?> GetData(bool onlyValidated, bool loadParent)
    {
        var loader = m_loader;
        if (loader is not null && loader.IsAlive())
        {
            Log.Fine(m_info.KeyColumn + ": waiting for Loader");
            LoadComplete();
        }

        // Never Loaded (correctly)
        if (!m_allLoaded || m_lookup.Count == 0)
        {
            LoadData(loadParent);
        }

        // already validation included
        var validated = IsValidated(m_info);
        if (validated)
        {
            return new List<object?>(m_lookup.Values);
        }

        if (!validated && onlyValidated)
        {
            LoadData(loadParent);
            Log.Fine(m_info.KeyColumn + ": Validated - #" + m_lookup.Count);
        }

        return new List<object?>(m_lookup.Values);
    } // getData

    /// <summary>Return data as array containing Value/KeyNamePair.</summary>
    /// <param name="mandatory">If not mandatory, an additional empty value is inserted.</param>
    /// <param name="onlyValidated">Only validated.</param>
    /// <param name="onlyActive">Only active.</param>
    /// <param name="temporary">Force load for temporary display.</param>
    /// <returns>List.</returns>
    public override List<object?> GetData(bool mandatory, bool onlyValidated, bool onlyActive, bool temporary)
    {
        // create list
        var list = GetData(onlyValidated, true);

        // Remove inactive choices
        if (onlyActive && m_hasInactive)
        {
            // list from the back
            for (var i = list.Count; i > 0; i--)
            {
                var o = list[i - 1];
                if (o is not null)
                {
                    var s = o.ToString();
                    if (s is not null
                        && s.StartsWith(INACTIVE_S, StringComparison.Ordinal)
                        && s.EndsWith(INACTIVE_E, StringComparison.Ordinal))
                    {
                        list.RemoveAt(i - 1);
                    }
                }
            }
        }

        // Add Optional (empty) selection
        if (!mandatory)
        {
            NamePair p;
            if (m_info.KeyColumn.EndsWith("_ID", StringComparison.Ordinal))
            {
                p = new KeyNamePair(-1, "");
            }
            else
            {
                p = new ValueNamePair("", "");
            }

            list.Insert(0, p);
        }

        return list;
    } // getData

    /// <summary>Get Data Direct from Table.</summary>
    /// <param name="key">Key.</param>
    /// <param name="saveInCache">Save in cache for r/w.</param>
    /// <param name="cacheLocal">Cache locally for r/o.</param>
    /// <returns>Value, or <see langword="null"/>.</returns>
    /// <remarks>The JDBC bind <c>setInt/setString(1, …)</c> is the statement's positional parameter; the
    /// <c>Integer.parseInt</c> failure is caught by the same <see cref="Exception"/> handler as the SQL failure, as in
    /// Java. A NULL <c>Value</c> column is not cached because <see cref="Dictionary{TKey,TValue}"/> rejects a null key
    /// (documented on the type).</remarks>
    public override NamePair? GetDirect(object? key, bool saveInCache, bool cacheLocal)
    {
        // Nothing to query
        if (key is null || m_info.QueryDirect.Length == 0)
        {
            return null;
        }

        if (key.Equals(m_directNullKey))
        {
            return null;
        }

        //
        NamePair? directValue = null;
        if (m_lookupDirect is not null) // Lookup cache
        {
            directValue = m_lookupDirect.TryGetValue(key, out var lookupValue)
                ? (NamePair?)lookupValue
                : null;
            if (directValue is not null)
            {
                return directValue;
            }
        }

        Log.Log(LogLevel.All, m_info.KeyColumn + ": " + key
            + ", SaveInCache=" + saveInCache + ",Local=" + cacheLocal);
        var isNumber = m_info.KeyColumn.EndsWith("_ID", StringComparison.Ordinal);
        try
        {
            // SELECT Key, Value, Name FROM ...
            object? parameter = isNumber
                ? (object?)int.Parse(key.ToString()!, CultureInfo.InvariantCulture)
                : key.ToString();
            using var pstmt = DB.PrepareStatement(m_info.QueryDirect, [parameter]);
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                var name = JdbcRead.GetString(rs, 2);
                if (isNumber)
                {
                    var keyValue = JdbcRead.GetInt(rs, 0);
                    var p = new KeyNamePair(keyValue, name);
                    if (saveInCache) // save if
                    {
                        m_lookup[keyValue] = p;
                    }

                    directValue = p;
                }
                else
                {
                    var value = JdbcRead.GetString(rs, 1);
                    var p = new ValueNamePair(value, name);
                    if (saveInCache && value is not null) // save if
                    {
                        m_lookup[value] = p;
                    }

                    directValue = p;
                }

                if (rs.Read())
                {
                    Log.Log(LogLevel.Severe, m_info.KeyColumn + ": Not unique (first returned) for "
                        + key + " SQL=" + m_info.QueryDirect);
                }
            }
            else
            {
                m_directNullKey = key;
                directValue = null;
            }

            if (CLogMgt.IsLevelFinest())
            {
                Log.Finest(m_info.KeyColumn + ": " + directValue + " - " + m_info);
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, m_info.KeyColumn + ": SQL=" + m_info.QueryDirect + "; Key=" + key, e);
            directValue = null;
        }

        // Cache Local if not added to R/W cache
        if (cacheLocal && !saveInCache && directValue is not null)
        {
            if (m_lookupDirect is null)
            {
                m_lookupDirect = new Dictionary<object, object?>();
            }

            m_lookupDirect[key] = directValue;
        }

        m_hasInactive = true;
        return directValue;
    } // getDirect

    /// <summary>Get Zoom.</summary>
    /// <returns>Zoom <c>AD_Window_ID</c>.</returns>
    /// <remarks>Java overrides <c>Lookup.getZoom()</c>; the ported base declares it non-virtual, so this member hides
    /// it.</remarks>
    public new int GetZoom() => m_info.ZoomWindow; // getZoom

    /// <summary>Get Zoom.</summary>
    /// <param name="query">Query.</param>
    /// <returns>Zoom window.</returns>
    /// <remarks>Java overrides <c>Lookup.getZoom(MQuery)</c>; the ported base declares it non-virtual, so this member
    /// hides it. <c>DB.isSOTrx</c> is not in the ported <see cref="DB"/> slice, so the private <see cref="IsSOTrx"/>
    /// helper supplies it.</remarks>
    public new int GetZoom(MQuery? query)
    {
        if (m_info.ZoomWindowPO == 0 || query is null)
        {
            return m_info.ZoomWindow;
        }

        // Need to check SO/PO
        var isSOTrx = IsSOTrx(m_info.TableName, query.GetWhereClause(false));
        //
        if (!isSOTrx)
        {
            return m_info.ZoomWindowPO;
        }

        return m_info.ZoomWindow;
    } // getZoom

    /// <summary>Get Zoom Query String.</summary>
    /// <returns>Zoom SQL where clause.</returns>
    /// <remarks>Java overrides <c>Lookup.getZoomQuery()</c>; the ported base declares it non-virtual, so this member
    /// hides it.</remarks>
    public new MQuery? GetZoomQuery() => m_info.ZoomQuery; // getZoom

    /// <summary>Get underlying fully qualified Table.Column Name.</summary>
    /// <returns>Key column.</returns>
    public override string? GetColumnName() => m_info.KeyColumn; // getColumnName

    /// <summary>Refresh and return number of items read. Get data of parent lookups.</summary>
    /// <returns>Number of items read.</returns>
    /// <remarks>Java overrides <c>Lookup.refresh()</c>; the ported base declares it non-virtual, so this member hides
    /// it.</remarks>
    public new int Refresh()
    {
        if (m_refreshing)
        {
            return 0;
        }

        return Refresh(true);
    } // refresh

    /// <summary>Refresh and return number of items read.</summary>
    /// <param name="loadParent">Get data of parent lookups.</param>
    /// <returns>Number of items refreshed.</returns>
    public int Refresh(bool loadParent)
    {
        if (m_refreshing)
        {
            return 0;
        }

        if (!loadParent && m_info.IsParent)
        {
            return 0;
        }

        // Don't load Search or CreatedBy/UpdatedBy
        if (m_info.DisplayType == DisplayType.Search
            || m_info.IsCreadedUpdatedBy)
        {
            // clear direct cache
            RemoveAllElements();
            return 0;
        }

        m_refreshing = true;
        // force refresh
        m_lookup.Clear();
        FillComboBox(IsMandatory(), true, true, false);
        m_refreshing = false;
        return m_lookup.Count;
    } // refresh

    /// <summary>Do the actual loading from database.</summary>
    /// <param name="loadParent">Get data of parent lookups.</param>
    /// <returns>Number of records loaded.</returns>
    private int LoadData(bool loadParent)
    {
        if (!loadParent && m_info.IsParent)
        {
            return 0;
        }

        // Don't load Search or CreatedBy/UpdatedBy
        if (m_info.DisplayType == DisplayType.Search
            || m_info.IsCreadedUpdatedBy)
        {
            return 0;
        }

        Log.Fine(m_info.KeyColumn + ": start");

        var loader = new MLoader(this, Log);
        m_loader = loader;
        loader.Start();
        LoadComplete();
        Log.Fine(m_info.KeyColumn + ": #" + m_lookup.Count);

        return m_lookup.Count;
    } // loadData

    /// <summary>Remove all cached elements.</summary>
    /// <remarks>Java overrides <c>Lookup.removeAllElements()</c>; the ported base declares it non-virtual, so this
    /// member hides it (call it through <see cref="MLookup"/>).</remarks>
    public new void RemoveAllElements()
    {
        base.RemoveAllElements();
        m_lookup.Clear();
        if (m_lookupDirect is not null)
        {
            m_lookupDirect.Clear();
        }
    } // removeAllElements

    /// <summary>Whether the info is validated in the current context.</summary>
    /// <param name="info">Lookup info.</param>
    /// <returns><see langword="true"/> if validated.</returns>
    private bool IsValidated(MLookupInfo info)
    {
        if (info.IsValidated)
        {
            return true;
        }

        if (info.ValidationCode.Length == 0)
        {
            return true;
        }

        var validation = ParseContext(m_info.ctx, m_info.WindowNo, m_info.ValidationCode);
        if (validation == info.parsedValidationCode)
        {
            return true;
        }

        return false;
    }

    /// <summary>The info-factory class name.</summary>
    /// <returns>Class name, or <c>""</c>.</returns>
    /// <remarks>Java overrides <c>Lookup.getInfoFactoryClass()</c>; the ported base declares it non-virtual, so this
    /// member hides it.</remarks>
    public new string GetInfoFactoryClass() => m_info.InfoFactoryClass ?? "";

    /// <summary>Replaces global or window context <c>@tag@</c> tokens with their actual values.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window.</param>
    /// <param name="value">Message to be parsed.</param>
    /// <returns>The parsed string, or <c>""</c> if a token cannot be parsed.</returns>
    /// <remarks>This is a copy of <c>org.compiere.util.Env.parseContext(ctx, WindowNo, value, onlyWindow=false,
    /// ignoreUnparsable=false)</c>, which the ported <see cref="Env"/> slice does not expose. It calls
    /// <see cref="Env.GetContext"/> &mdash; the same context lookup as Java &mdash; so it can be deleted once
    /// <see cref="Env"/> gains <c>parseContext</c>. The Java <c>s_log</c> messages go to <see cref="Lookup.Log"/>.</remarks>
    private string ParseContext(IDictionary<string, object?>? ctx, int windowNo, string? value)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "").Length;
        if (instances > 0 && instances % 2 != 0) // odd - could be an email address
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..];  // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                Log.Log(LogLevel.Severe, "No second tag: " + inStr);
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow: false); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                Log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found
            }

            outStr.Append(ctxInfo); // replace context with Context

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    } // parseContext

    /// <summary>Whether the transaction of <paramref name="whereClause"/> is a sales-order transaction.</summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <returns><see langword="true"/> (default) or <see langword="false"/> if tested that it is not SO.</returns>
    /// <remarks>This is a copy of <c>org.compiere.util.DB.isSOTrx(TableName, whereClause)</c>, which the ported
    /// <see cref="DB"/> slice does not expose; it should move back there when that method is ported. As in Java, a
    /// missing <c>IsSOTrx</c> column on a <c>…Line</c> table is resolved through the header table; the Java
    /// <c>MTable.get(…).getColumn(…)</c> null check is expressed with <c>?.</c> so an unknown table degrades to "SO"
    /// instead of throwing, as Java's unguarded call would.</remarks>
    private bool IsSOTrx(string? tableName, string? whereClause)
    {
        if (string.IsNullOrEmpty(tableName))
        {
            Log.Severe("No TableName");
            return true;
        }

        if (string.IsNullOrEmpty(whereClause))
        {
            Log.Severe("No Where Clause");
            return true;
        }

        //
        var isSOTrx = true;
        var noIsSOTrxColumn = false;
        if (MTable.Get(Env.GetCtx(), tableName)?.GetColumn("IsSOTrx") is null)
        {
            noIsSOTrxColumn = true;
        }
        else
        {
            var sql = "SELECT IsSOTrx FROM " + tableName
                + " WHERE " + whereClause;
            try
            {
                isSOTrx = string.Equals(DB.GetSQLValueStringEx(null, sql), "Y", StringComparison.Ordinal);
            }
            catch (Exception)
            {
                noIsSOTrxColumn = true;
            }
        }

        if (noIsSOTrxColumn && tableName.EndsWith("Line", StringComparison.Ordinal))
        {
            noIsSOTrxColumn = false;
            var hdr = tableName[..tableName.IndexOf("Line", StringComparison.Ordinal)];
            if (MTable.Get(Env.GetCtx(), hdr)?.GetColumn("IsSOTrx") is null)
            {
                noIsSOTrxColumn = true;
            }
            else
            {
                // use IN instead of EXISTS as the subquery should be highly selective
                var sql = "SELECT IsSOTrx FROM " + hdr
                    + " h WHERE h." + hdr + "_ID IN (SELECT l." + hdr + "_ID FROM " + tableName
                    + " l WHERE " + whereClause + ")";
                try
                {
                    isSOTrx = string.Equals(DB.GetSQLValueStringEx(null, sql), "Y", StringComparison.Ordinal);
                }
                catch (Exception)
                {
                    noIsSOTrxColumn = true;
                }
            }
        }

        if (noIsSOTrxColumn)
        {
            Log.Finest(tableName + " - No SOTrx");
        }

        return isSOTrx;
    } // isSOTrx

    /// <summary>The current time in milliseconds.</summary>
    /// <returns>Milliseconds since the Unix epoch (Java's <c>System.currentTimeMillis()</c>).</returns>
    private static long NowMilliseconds() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    /// <summary>MLookup Loader.</summary>
    /// <remarks>Java's <c>MLookup.MLoader extends Thread</c>; see the type remarks for the thread/interrupt substitution.
    /// The loader body is Java's <c>run()</c>.</remarks>
    private sealed class MLoader
    {
        private readonly MLookup m_owner;
        private readonly CLogger m_log;
        private readonly Thread m_thread;
        private readonly long m_startTime;
        private volatile bool m_interrupted;

        /// <summary>MLoader Constructor.</summary>
        /// <param name="owner">Owning lookup.</param>
        /// <param name="log">Logger (the owner's <see cref="Lookup.Log"/>, as Java reuses the inherited <c>log</c>).</param>
        public MLoader(MLookup owner, CLogger log)
        {
            m_owner = owner;
            m_log = log;
            m_startTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            m_thread = new Thread(Run) { Name = "MLoader-" + owner.m_info.KeyColumn };
        } // Loader

        /// <summary>Load Lookup.</summary>
        /// <remarks>Java's <c>run()</c>; it is also invoked synchronously (without starting the thread) when a single
        /// value is requested before the lookup was loaded.</remarks>
        public void Run()
        {
            var startTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            MLookupCache.LoadStart(m_owner.m_info);
            var sql = m_owner.m_info.Query;

            // not validated
            if (!m_owner.m_info.IsValidated)
            {
                var validation = m_owner.ParseContext(m_owner.m_info.ctx, m_owner.m_info.WindowNo, m_owner.m_info.ValidationCode);
                m_owner.m_info.parsedValidationCode = validation;
                if (validation.Length == 0 && m_owner.m_info.ValidationCode.Length > 0)
                {
                    m_log.Fine(m_owner.m_info.KeyColumn + ": Loader NOT Validated: " + m_owner.m_info.ValidationCode);
                    // Bug 1843862 - Lookups not working on Report Viewer window
                    // globalqss - when called from Viewer window ignore error about not parseable context variables
                    // there is no context in report viewer windows
                    var isReportViewer = Env.GetContext(m_owner.m_info.ctx, m_owner.m_info.WindowNo, "_WinInfo_IsReportViewer") == "Y";
                    if (!isReportViewer)
                    {
                        m_owner.m_lookup.Clear();
                        return;
                    }
                }
                else
                {
                    m_log.Fine(m_owner.m_info.KeyColumn + ": Loader Validated: " + validation);
                    var posFrom = sql.LastIndexOf(" FROM ", StringComparison.Ordinal);
                    // Java's indexOf(value, fromIndex) treats a negative fromIndex as 0
                    var hasWhere = sql.IndexOf(" WHERE ", Math.Max(posFrom, 0), StringComparison.Ordinal) != -1;
                    //
                    var posOrder = sql.LastIndexOf(" ORDER BY ", StringComparison.Ordinal);
                    if (posOrder != -1)
                    {
                        sql = sql[..posOrder]
                            + (hasWhere ? " AND " : " WHERE ")
                            + validation
                            + sql[posOrder..];
                    }
                    else
                    {
                        sql += (hasWhere ? " AND " : " WHERE ")
                            + validation;
                    }

                    if (CLogMgt.IsLevelFinest())
                    {
                        m_log.Fine(m_owner.m_info.KeyColumn + ": Validation=" + validation);
                    }
                }
            }

            // check
            if (IsInterrupted())
            {
                m_log.Log(LogLevel.Warning, m_owner.m_info.KeyColumn + ": Loader interrupted");
                return;
            }

            //
            var lookupContext = m_owner.m_info.ctx;
            if (CLogMgt.IsEnabled(LogLevel.Finer) && lookupContext is not null)
            {
                // Java: Env.setContext(ctx, Env.WINDOW_MLOOKUP, Column_ID, KeyColumn, sql) - see the type remarks
                lookupContext[WINDOW_MLOOKUP + "|" + m_owner.m_info.Column_ID + "|" + m_owner.m_info.KeyColumn] = sql;
            }

            if (CLogMgt.IsLevelFinest())
            {
                m_log.Fine(m_owner.m_info.KeyColumn + ": " + sql);
            }

            // Reset
            m_owner.m_lookup.Clear();
            var isNumber = m_owner.m_info.KeyColumn.EndsWith("_ID", StringComparison.Ordinal);
            m_owner.m_hasInactive = false;
            var rows = 0;
            try
            {
                using var pstmt = DB.PrepareStatement(sql, parameters: null);
                // SELECT Key, Value, Name, IsActive FROM ...

                // Get first ... rows
                m_owner.m_allLoaded = true;
                using var rs = pstmt.ExecuteReader();
                while (rs.Read())
                {
                    if (rows++ > MAX_ROWS)
                    {
                        m_log.Warning(m_owner.m_info.KeyColumn + ": Loader - Too many records");
                        m_owner.m_allLoaded = false;
                        break;
                    }

                    // check for interrupted every 10 rows
                    if (rows % 20 == 0 && IsInterrupted())
                    {
                        break;
                    }

                    // load data
                    var name = JdbcRead.GetString(rs, 2);
                    var isActive = JdbcRead.GetYesNo(rs, 3);
                    if (!isActive)
                    {
                        name = INACTIVE_S + (name ?? "null") + INACTIVE_E;
                        m_owner.m_hasInactive = true;
                    }

                    if (isNumber)
                    {
                        var key = JdbcRead.GetInt(rs, 0);
                        var p = new KeyNamePair(key, name);
                        m_owner.m_lookup[key] = p;
                    }
                    else
                    {
                        var value = JdbcRead.GetString(rs, 1);
                        var p = new ValueNamePair(value, name);
                        // Dictionary rejects a null key (Java's LinkedHashMap accepted it) - see the type remarks
                        if (value is not null)
                        {
                            m_owner.m_lookup[value] = p;
                        }
                    }

                    // log.fine(m_info.KeyColumn + ": " + name);
                }
            }
            catch (Exception e)
            {
                m_log.Log(LogLevel.Severe, m_owner.m_info.KeyColumn + ", " + m_owner.m_info.Column_ID + " : Loader - " + sql, e);
            }

            var size = m_owner.m_lookup.Count;
            m_log.Finer(m_owner.m_info.KeyColumn
                + " (" + m_owner.m_info.Column_ID + "):"
                + " - Loader complete #" + size + " - all=" + m_owner.m_allLoaded
                + " - ms=" + (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - m_startTime)
                + " (" + (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - startTime) + ")");
            MLookupCache.LoadEnd(m_owner.m_info, m_owner.m_lookup);
        } // run

        /// <summary>Starts the loader thread.</summary>
        public void Start() => m_thread.Start();

        /// <summary>Whether the loader thread is running.</summary>
        /// <returns><see langword="true"/> while the thread is alive.</returns>
        public bool IsAlive() => m_thread.IsAlive;

        /// <summary>Requests interruption; the loader polls this flag every 20 rows.</summary>
        public void Interrupt() => m_interrupted = true;

        /// <summary>Whether interruption was requested.</summary>
        /// <returns><see langword="true"/> after <see cref="Interrupt"/>.</returns>
        public bool IsInterrupted() => m_interrupted;

        /// <summary>Waits for the loader thread to finish.</summary>
        public void Join() => m_thread.Join();
    } // Loader

    /// <summary>The table name of the lookup.</summary>
    /// <returns>Table name, or <see langword="null"/>.</returns>
    public string? GetTableName() => m_info.TableName;

    /// <summary>Whether this lookup belongs to an alert.</summary>
    /// <returns>The alert flag.</returns>
    public bool IsAlert() => m_info.IsAlert;
} // MLookup
