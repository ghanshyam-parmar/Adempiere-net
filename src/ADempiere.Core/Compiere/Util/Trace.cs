using System.Diagnostics;

namespace Compiere.Util;

/// <summary>
/// Stack-trace inspection helpers.
/// Port of <c>org.compiere.util.Trace</c>.
/// </summary>
/// <remarks>
/// Java filters frames by class name (<c>org.compiere.util.Trace</c>, <c>java.lang.Throwable</c>); the port filters
/// the corresponding <c>Compiere.Util.Trace</c> frames. <see cref="GetCallerClass"/> keeps Java's bounds check
/// (<c>array.length &lt; nestLevel</c> rather than <c>&lt;=</c>), so requesting exactly one level past the end
/// throws instead of returning <c>""</c>.
/// </remarks>
public static class Trace
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Trace));

    /// <summary>Returns the calling class names, optionally limited to <paramref name="maxNestLevel"/> frames.</summary>
    public static string[] GetCallerClasses(Exception? caller, int maxNestLevel)
    {
        var nestLevel = maxNestLevel;
        if (nestLevel < 1)
        {
            nestLevel = 99;
        }

        var list = new List<string>();
        var trace = caller is null ? new StackTrace(fNeedFileInfo: true) : new StackTrace(caller, fNeedFileInfo: true);

        var frames = trace.GetFrames() ?? [];
        for (var i = 0; i < frames.Length && list.Count <= maxNestLevel; i++)
        {
            var className = frames[i].GetMethod()?.DeclaringType?.FullName ?? "";
            if (!className.StartsWith("Compiere.Util.Trace", StringComparison.Ordinal))
            {
                list.Add(className);
            }
        }

        return [.. list];
    }

    /// <summary>Returns the class name at <paramref name="nestLevel"/> (0 = calling method).</summary>
    public static string GetCallerClass(int nestLevel)
    {
        var array = GetCallerClasses(null, nestLevel);
        if (array.Length < nestLevel)
        {
            return "";
        }

        return array[nestLevel];
    }

    /// <summary>Returns whether the caller is the class mentioned.</summary>
    public static bool IsCalledFrom(string? className)
    {
        if (string.IsNullOrEmpty(className))
        {
            return false;
        }

        return GetCallerClass(1).Contains(className!, StringComparison.Ordinal);
    }

    /// <summary>Prints the stack, ADempiere frames only, first nine frames.</summary>
    public static void PrintStack() => PrintStack(adempiereOnly: true, first9Only: true);

    /// <summary>Prints the stack trace.</summary>
    public static void PrintStack(bool adempiereOnly, bool first9Only)
    {
        var trace = new StackTrace(fNeedFileInfo: true);
        var frames = trace.GetFrames() ?? [];

        var counter = 0;
        for (var i = 1; i < frames.Length; i++)
        {
            var className = frames[i].GetMethod()?.DeclaringType?.FullName ?? "";
            if (className.Contains("Util.Trace", StringComparison.Ordinal))
            {
                continue;
            }

            if (!adempiereOnly || className.StartsWith("Compiere", StringComparison.Ordinal))
            {
                Log.Fine(i + ": " + frames[i]);
                if (first9Only && ++counter > 8)
                {
                    break;
                }
            }
        }
    }
}
