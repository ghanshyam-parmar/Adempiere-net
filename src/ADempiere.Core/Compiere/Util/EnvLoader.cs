using System.Collections;

namespace Compiere.Util;

/// <summary>
/// Loads environment variables (optionally by prefix) into process configuration.
/// Port of <c>org.compiere.util.EnvLoader</c>.
/// </summary>
/// <remarks>
/// Java shells out to <c>cmd /c set</c> (or <c>set</c>) and parses the output, then calls
/// <c>System.setProperty</c>. The port enumerates <see cref="Environment.GetEnvironmentVariables()"/> directly and writes
/// with <see cref="Environment.SetEnvironmentVariable(string, string?, EnvironmentVariableTarget)"/> for the current
/// process â€” same data, without spawning a shell.
/// </remarks>
public static class EnvLoader
{
    private static readonly bool DEBUG = false;

    /// <summary>Loads the environment variables with the given prefix into the process environment.</summary>
    public static bool Load(string? prefix)
    {
        var prop = GetEnv(prefix);
        if (prop is null)
        {
            return false;
        }

        // Load.
        foreach (DictionaryEntry entry in prop)
        {
            var key = entry.Key?.ToString();
            var value = entry.Value?.ToString();
            if (key is not null)
            {
                Environment.SetEnvironmentVariable(key, value, EnvironmentVariableTarget.Process);
            }
        }

        return true;
    }

    /// <summary>The environment variables with the given prefix, or <see langword="null"/>.</summary>
    public static Hashtable? GetEnv(string? prefix)
    {
        var result = ExecCommand(string.Empty);
        if (string.IsNullOrEmpty(result))
        {
            return null;
        }

        return ParseEnv(result, prefix ?? "");
    }

    /// <summary>Returns the current environment as KEY=VALUE lines (Java runs <c>set</c> instead).</summary>
    private static string? ExecCommand(string command)
    {
        try
        {
            var buf = new System.Text.StringBuilder();
            foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
            {
                buf.Append(entry.Key).Append('=').Append(entry.Value).Append('\n');
            }

            if (DEBUG)
            {
                Console.WriteLine("** Command executed: " + command);
                Console.WriteLine("** Command result: " + buf);
            }

            return buf.ToString();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("-- Error reading environment: " + ex);
            return null;
        }
    }

    /// <summary>Parses KEY=VALUE lines, prefixing each key.</summary>
    private static Hashtable ParseEnv(string input, string prefix)
    {
        var prop = new Hashtable();
        var separator = Environment.NewLine;
        var tokens = input.Split([separator], StringSplitOptions.RemoveEmptyEntries);

        foreach (var s in tokens)
        {
            var pos = s.IndexOf('='); // First "="
            if (pos > 0)
            {
                prop[prefix + s[..pos]] = s[(pos + 1)..];
            }
        }

        if (DEBUG)
        {
            Console.WriteLine("** Loaded " + prop.Count + " Properties");
        }

        return prop;
    }
}
