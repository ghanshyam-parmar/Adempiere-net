namespace Adempiere.Util;

/// <summary>
/// Loads "plain" (database decoupled) service implementations, mainly used for unit and module tests: first tries
/// <c>...Impl.PlainBar</c> for <c>IBar</c>, then falls back to <see cref="DefaultServiceNamePolicy"/>.
/// Port of <c>org.adempiere.util.UnitTestServiceNamePolicy</c>.
/// </summary>
public class UnitTestServiceNamePolicy : DefaultServiceNamePolicy
{
    /// <inheritdoc />
    public override string GetServiceImplementationClassName(Type clazz)
    {
        ArgumentNullException.ThrowIfNull(clazz);

        var servicePackageName = (clazz.Namespace ?? string.Empty) + ".Impl.";
        var simpleName = clazz.Name;
        var serviceClassName = simpleName.StartsWith('I') ? simpleName[1..] : simpleName;

        var plainServiceClassNameFq = servicePackageName + "Plain" + serviceClassName;
        if (ServiceTypeLoader.TryFind(clazz.Assembly, plainServiceClassNameFq, out _))
        {
            return plainServiceClassNameFq;
        }

        // Plain service not found, use the original one.
        return base.GetServiceImplementationClassName(clazz);
    }
}
