using System.Collections.Generic;

namespace org.adempiere.webui.util;

/// <summary>Port of <c>org.adempiere.webui.util.ADClassNameMap</c>: a static source-name to target-name map.</summary>
public static class ADClassNameMap
{
    private static readonly Dictionary<string, string> map = [];

    /// <summary>Java <c>get(String src)</c>.</summary>
    public static string? get(string src) => map.TryGetValue(src, out var target) ? target : null;

    /// <summary>Java <c>add(String src, String target)</c>.</summary>
    public static void add(string src, string target) => map[src] = target;
}
