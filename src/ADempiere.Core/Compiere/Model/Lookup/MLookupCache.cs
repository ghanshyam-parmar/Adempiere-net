using System.Globalization;
using System.Text;
using Compiere.Util;

namespace Compiere.Model.Lookup;

/// <summary>
/// MLookup Data Cache. - not synchronized on purpose - Called from MLookup.
/// Only caches multiple use for a single window!
/// Port of <c>org.compiere.model.MLookupCache</c>.
/// </summary>
/// <remarks>
/// Substitutions from Java:
/// <list type="bullet">
/// <item><c>HashMap&lt;Object,Object&gt;</c> → <see cref="Dictionary{TKey,TValue}"/> keyed by <see cref="object"/>
/// with nullable values, matching Java's <c>Object</c> values. This is the map type expected from the <c>MLookup</c>
/// port's <c>m_lookup</c> field (Java <c>LinkedHashMap&lt;Object,Object&gt;</c>); argument matchers are positional, so
/// the two ports must agree on it.</item>
/// <item><c>s_loadedLookups.get/put/remove/size</c> → <see cref="CCache{K,V}.Get"/>, <see cref="CCache{K,V}.Put"/>,
/// <see cref="CCache{K,V}.Remove"/> and <see cref="CCache{K,V}.Size"/>. Iterators → <c>foreach</c>.</item>
/// <item><c>protected static</c> → <see langword="internal"/> <see langword="static"/>: C# has no package-private
/// access modifier, and <c>MLookup</c> lives in the same assembly (and namespace).</item>
/// <item><c>System.currentTimeMillis()</c> → <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> with the invariant
/// culture (Java's <c>String.valueOf(long)</c>).</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>, and <c>ArrayList&lt;String&gt;</c> →
/// <see cref="List{T}"/>.</item>
/// </list>
/// <para>Deliberately preserved: the cache is not synchronized (the Java class says so explicitly), and
/// <see cref="LoadEnd"/> stores the live lookup map by reference, from which <see cref="LoadFromCache"/> then copies -
/// the loading is complete at that point, so no additional entries can appear.</para>
/// </remarks>
public class MLookupCache
{
    /// <summary>Static Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MLookupCache));

    /// <summary>Static Lookup data with MLookupInfo -&gt; HashMap.</summary>
    private static readonly CCache<string, Dictionary<object, object?>> s_loadedLookups = new("MLookupCache", 50);

    /// <summary>MLookup Loader starts loading - ignore for now.</summary>
    /// <param name="info">MLookupInfo.</param>
    internal static void LoadStart(MLookupInfo info)
    {
    } //  loadStart

    /// <summary>MLookup Loader ends loading, so add it to cache.</summary>
    /// <param name="info">MLookupInfo.</param>
    /// <param name="lookup">Loaded lookup data, stored by reference.</param>
    internal static void LoadEnd(MLookupInfo info, Dictionary<object, object?> lookup)
    {
        if (info.IsValidated && lookup.Count > 0)
        {
            s_loadedLookups.Put(GetKey(info), lookup);
        }
    } //  loadEnd

    /// <summary>Get Storage Key.</summary>
    /// <param name="info">Lookup info.</param>
    /// <returns>Key.</returns>
    private static string GetKey(MLookupInfo? info)
    {
        if (info is null)
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture);
        }

        //
        var sb = new StringBuilder();
        sb.Append(info.WindowNo) // Java also had (commented out) info.Column_ID at this position
            .Append(info.KeyColumn)
            .Append(info.AD_Reference_Value_ID)
            .Append(info.Query)
            .Append(info.ValidationCode);
        //	does not include ctx
        return sb.ToString();
    } //	getKey

    /// <summary>
    /// Load from Cache if applicable. Called from MLookup constructor.
    /// </summary>
    /// <param name="info">MLookupInfo to search.</param>
    /// <param name="lookupTarget">Target HashMap.</param>
    /// <returns><see langword="true"/> if lookup found.</returns>
    /// <remarks>The cached map is copied entry by entry (Java iterates <c>cache.keySet()</c> and re-<c>get</c>s each
    /// value); a cached empty map is treated as a miss and removed from the cache, as in Java.</remarks>
    internal static bool LoadFromCache(MLookupInfo info, Dictionary<object, object?> lookupTarget)
    {
        var key = GetKey(info);
        var cache = s_loadedLookups.Get(key);
        if (cache is null)
        {
            return false;
        }

        //  Nothing cached
        if (cache.Count == 0)
        {
            s_loadedLookups.Remove(key);
            return false;
        }

        //  Copy Asynchronously to speed things up
        //	if (cache.size() > ?) copyAsync

        //  copy cache
        //  we can use iterator, as the lookup loading is complete (i.e. no additional entries)
        foreach (var entry in cache)
        {
            lookupTarget[entry.Key] = entry.Value;
        }

        s_log.Fine("#" + lookupTarget.Count);
        return true;
    } //  loadFromCache

    /// <summary>Clear Static Lookup Cache for Window.</summary>
    /// <param name="windowNo">WindowNo of Cache entries to delete.</param>
    public static void CacheReset(int windowNo)
    {
        var key = windowNo.ToString(CultureInfo.InvariantCulture) + ":";
        var startNo = s_loadedLookups.Size();
        //  find keys of Lookups to delete
        var toDelete = new List<string>();
        foreach (var info in s_loadedLookups.Keys())
        {
            if (info is not null && info.StartsWith(key, StringComparison.Ordinal))
            {
                toDelete.Add(info);
            }
        }

        //  Do the actual delete
        foreach (var item in toDelete)
        {
            s_loadedLookups.Remove(item);
        }

        var endNo = s_loadedLookups.Size();
        s_log.Fine("WindowNo=" + windowNo
            + " - " + startNo + " -> " + endNo);
    } //	cacheReset

    /**************************************************************************
     *  Private constructor
     */

    /// <summary>Private constructor: the class is a static utility.</summary>
    private MLookupCache()
    {
    } //  MLookupCache
} //  MLookupCache
