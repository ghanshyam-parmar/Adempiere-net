using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace Adempiere.Util;

/// <summary>
/// Resolves a type by its full name, first inside the assembly that declares the requested API type and then
/// across the assemblies currently loaded in the application domain.
/// Replaces the Java idiom <c>Thread.currentThread().getContextClassLoader().loadClass(name)</c>.
/// </summary>
internal static class ServiceTypeLoader
{
    /// <summary>Looks for <paramref name="fullName"/>; returns <see langword="false"/> when it cannot be found.</summary>
    public static bool TryFind(Assembly origin, string fullName, [NotNullWhen(true)] out Type? type)
    {
        type = origin.GetType(fullName, throwOnError: false, ignoreCase: false);
        if (type is not null)
        {
            return true;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            type = assembly.GetType(fullName, throwOnError: false, ignoreCase: false);
            if (type is not null)
            {
                return true;
            }
        }

        type = null;
        return false;
    }
}
