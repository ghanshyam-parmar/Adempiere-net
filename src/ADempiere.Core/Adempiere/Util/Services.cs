using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using Adempiere.Util.Exceptions;

namespace Adempiere.Util;

/// <summary>
/// ADempiere service registry.
/// Port of <c>org.adempiere.util.Services</c>.
/// </summary>
/// <remarks>
/// Deviations from the Java original:
/// <list type="bullet">
/// <item>The registry is a <see cref="ConcurrentDictionary{TKey,TValue}"/> instead of a plain <c>HashMap</c>,
/// so concurrent lookups are safe.</item>
/// <item>Java's <c>Class&lt;T&gt;</c> parameters become generic parameters or <see cref="Type"/> arguments.</item>
/// <item><c>java.util.logging</c> diagnostics go to <see cref="Trace"/> ("Adempiere.Services").</item>
/// <item>Null-argument validation uses <see cref="ArgumentNullException"/> instead of
/// <c>Check.assumeNotNull</c>; <c>typeof(T)</c> can never be null, so <see cref="Get{T}"/> needs no such check.</item>
/// </list>
/// </remarks>
public static class Services
{
    private static readonly ConcurrentDictionary<Type, object> Registry = new();

    /// <summary>Diagnostic listener name used for log output.</summary>
    public const string TraceSource = "Adempiere.Services";

    private static volatile bool isAutodetectServices = true;

    // The unit test policy is used by default so that tests do not have to configure it;
    // the application startup code sets DefaultServiceNamePolicy.
    private static volatile IServiceNameAutoDetectPolicy serviceNameAutoDetectPolicy = new UnitTestServiceNamePolicy();

    /// <summary>Enables or disables auto-detection of unregistered service implementations.</summary>
    public static void SetAutodetectServices(bool enable) => isAutodetectServices = enable;

    /// <summary>Returns whether auto-detection of unregistered services is enabled.</summary>
    public static bool IsAutodetectServices() => isAutodetectServices;

    /// <summary>
    /// Returns the registered implementation of <typeparamref name="T"/>.
    /// For an <see cref="IMultitonService"/> a fresh instance is created on every call; for an
    /// <see cref="ISingletonService"/> the registered instance is returned.
    /// </summary>
    /// <returns>The service, or <see langword="null"/> when none is registered and auto-detection fails.</returns>
    public static T? Get<T>()
        where T : class, IService
    {
        if (GetSingleton(typeof(T)) is not T service)
        {
            Log($"No service is registered for {typeof(T)}");
            return null;
        }

        return service is IMultitonService multiton
            ? (T)NewMultitonInstance(multiton)
            : service;
    }

    /// <summary>Returns whether an implementation is registered for <paramref name="clazz"/>.</summary>
    public static bool IsRegistered(Type clazz)
    {
        ArgumentNullException.ThrowIfNull(clazz);
        return Registry.ContainsKey(clazz);
    }

    /// <summary>Returns whether an implementation is registered for <typeparamref name="T"/>.</summary>
    public static bool IsRegistered<T>()
        where T : class, IService
        => Registry.ContainsKey(typeof(T));

    /// <summary>Registers <paramref name="implementation"/> for the API type <typeparamref name="T"/>.</summary>
    public static void RegisterService<T>(T implementation)
        where T : class, IService
    {
        ArgumentNullException.ThrowIfNull(implementation);
        CheckAndRegister(typeof(T), implementation);
    }

    /// <summary>Registers <paramref name="implementation"/> for the API type <paramref name="apiClass"/>.</summary>
    public static void RegisterService(Type apiClass, IService implementation)
    {
        ArgumentNullException.ThrowIfNull(apiClass);
        ArgumentNullException.ThrowIfNull(implementation);
        CheckAndRegister(apiClass, implementation);
    }

    /// <summary>Clears the registry. Intended to be used between unit tests.</summary>
    public static void Clear() => Registry.Clear();

    /// <summary>Replaces the auto-detection policy.</summary>
    public static void SetServiceNameAutoDetectPolicy(IServiceNameAutoDetectPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        serviceNameAutoDetectPolicy = policy;
    }

    private static object? GetSingleton(Type clazz)
    {
        if (Registry.TryGetValue(clazz, out var registered))
        {
            return registered;
        }

        if (!isAutodetectServices)
        {
            return null;
        }

        var serviceClassName = serviceNameAutoDetectPolicy.GetServiceImplementationClassName(clazz);
        if (!ServiceTypeLoader.TryFind(clazz.Assembly, serviceClassName, out var serviceClass))
        {
            Log($"Cannot load autodetected class {serviceClassName}");
            return null;
        }

        try
        {
            var service = NewClassInstance(serviceClass);
            Registry[clazz] = service;
            Log($"Autodetected service for {clazz}: {service.GetType()}");
            return service;
        }
        catch (Exception e)
        {
            Log($"Cannot load autodetected class {serviceClassName}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Creates an instance of <paramref name="serviceClass"/> using its parameterless constructor, including
    /// non-public ones (the Java original made the constructor accessible before invoking it).
    /// </summary>
    private static object NewClassInstance(Type serviceClass)
    {
        var constructor = serviceClass.GetConstructor(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null);

        return constructor is not null
            ? constructor.Invoke(BindingFlags.DoNotWrapExceptions, binder: null, parameters: null, culture: null)
            : Activator.CreateInstance(serviceClass, nonPublic: true)
              ?? throw new ServicesException($"Cannot instantiate service class {serviceClass}");
    }

    private static IMultitonService NewMultitonInstance(IMultitonService instance)
    {
        try
        {
            return (IMultitonService)NewClassInstance(instance.GetType());
        }
        catch (Exception e)
        {
            throw new ServicesException(e);
        }
    }

    private static void CheckAndRegister(Type apiClass, IService implementation)
    {
        Log($"Registering implementation (class {implementation.GetType().FullName}) for API-class {apiClass}");

        CheckParams(apiClass, implementation);
        Registry[apiClass] = implementation;
    }

    private static void CheckParams(Type apiClass, IService implementation)
    {
        if (!apiClass.IsInterface)
        {
            throw new ArgumentException(
                $"Parameter 'apiClass' must be an interface. apiClass is {apiClass}", nameof(apiClass));
        }

        var implementationClass = implementation.GetType();
        if (!apiClass.IsAssignableFrom(implementationClass))
        {
            throw new ArgumentException(
                $"Service {implementationClass} must implement interface {apiClass}", nameof(implementation));
        }

        if (implementation is not IMultitonService && implementation is not ISingletonService)
        {
            throw new ArgumentException(
                $"Parameter 'apiClass' must extend {typeof(IMultitonService)} or {typeof(ISingletonService)}",
                nameof(apiClass));
        }
    }

    private static void Log(string message) => Trace.WriteLine(message, TraceSource);
}
