namespace Adempiere.Util;

/// <summary>
/// Default auto-detection policy: the implementation of <c>Adempiere.Foo.IBar</c> is assumed to live in
/// <c>Adempiere.Foo.Impl.Bar</c> (leading "I" stripped from the interface name).
/// Port of <c>org.adempiere.util.DefaultServiceNamePolicy</c>.
/// </summary>
public class DefaultServiceNamePolicy : IServiceNameAutoDetectPolicy
{
    /// <inheritdoc />
    public virtual string GetServiceImplementationClassName(Type clazz)
    {
        ArgumentNullException.ThrowIfNull(clazz);

        var servicePackageName = (clazz.Namespace ?? string.Empty) + ".Impl.";
        var simpleName = clazz.Name;
        var serviceClassName = simpleName.StartsWith('I') ? simpleName[1..] : simpleName;

        return servicePackageName + serviceClassName;
    }
}
