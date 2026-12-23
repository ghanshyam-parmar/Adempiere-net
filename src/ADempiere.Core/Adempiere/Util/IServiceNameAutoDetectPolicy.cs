namespace Adempiere.Util;

/// <summary>
/// When <see cref="Services.IsAutodetectServices"/> is <see langword="true"/> and no implementation has been
/// registered for a given <see cref="IService"/> type, an implementation of this interface derives the class name
/// of the service implementation.
/// Port of <c>org.adempiere.util.IServiceNameAutoDetectPolicy</c>.
/// </summary>
public interface IServiceNameAutoDetectPolicy
{
    /// <summary>Returns the full name of the class implementing <paramref name="clazz"/>.</summary>
    string GetServiceImplementationClassName(Type clazz);
}
