using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Util;

/// <summary>
/// Utility class for handling setups (resolves a setup handler from an <c>AD_SetupDefinition</c> class name).
/// Port of <c>org.spin.util.SetupUtil</c> (90 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para>Line-for-line port; <see cref="MADSetupDefinition"/> and the setup contract are ported.</para>
/// <para><b>Substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.lang.reflect.Class.forName</c> →
/// <see cref="Type.GetType(string,bool)"/> with this class's assembly as fallback (the same two-step load the ported
/// <see cref="Compiere.Process.SvrProcess"/> uses) and a <see cref="TypeLoadException"/> when nothing is found, which is
/// Java's <c>ClassNotFoundException</c> path; <c>getDeclaredConstructor()</c> →
/// <see cref="Type.GetConstructor(System.Reflection.BindingFlags,Type[],System.Reflection.ParameterModifier[])"/> over
/// public and non-public instance constructors; <c>newInstance()</c> → <see cref="System.Reflection.ConstructorInfo.Invoke(object[])"/>;
/// <c>ISetupDefinition.class.isAssignableFrom</c> → <see cref="Type.IsAssignableFrom(Type)"/>;
/// <c>getSuperclass()</c> → <see cref="Type.BaseType"/>.</para>
/// <para><b>Absent-type note</b>: the Java contract <c>org.spin.util.ISetupDefinition</c> is ported as
/// <see cref="Compiere.Model.ISetupDefinition"/> (same contract: <c>doIt(context, transactionName)</c>), which is what
/// the returned handler implements. <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>AdempiereException(cause)</c> → <see cref="AdempiereException"/> (<see cref="Exception"/>) constructor.</para>
/// </remarks>
public class SetupUtil
{
    /// <summary>
    /// Get Setup handler for definition.
    /// </summary>
    /// <param name="context">Context.</param>
    /// <param name="setupDefinitionId">Setup definition id.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The setup handler.</returns>
    public static ISetupDefinition? GetSetupHandler(IDictionary<string, object?> context, int setupDefinitionId,
        string? transactionName)
    {
        if (setupDefinitionId <= 0)
        {
            throw new AdempiereException("@AD_SetupDefinition_ID@ @NotFound@");
        }

        //	Load
        var definition = new MADSetupDefinition(context, setupDefinitionId, transactionName);
        if (global::Compiere.Util.Util.IsEmpty(definition.Classname))
        {
            throw new AdempiereException("@Classname@ @NotFound@");
        }

        //	Get handler
        return GetInstance(definition.Classname);
    }

    /// <summary>
    /// Get instance of class from class name.
    /// </summary>
    /// <param name="className">Class name.</param>
    /// <returns>The instance, or <see langword="null"/> when the class name is empty.</returns>
    private static ISetupDefinition? GetInstance(string? className)
    {
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(className))
        {
            return null;
        }

        Type? clazz = null;
        try
        {
            clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!)
                    ?? typeof(SetupUtil).Assembly.GetType(className!, false)
                    ?? throw new TypeLoadException("Class not found: " + className);
            if (!typeof(ISetupDefinition).IsAssignableFrom(clazz))
            {
                //	Make sure that it is a PO class
                var superClazz = clazz.BaseType;
                //	Validate super class
                while (superClazz is not null)
                {
                    if (superClazz == typeof(ISetupDefinition))
                    {
                        break;
                    }

                    //	Get Super Class
                    superClazz = superClazz.BaseType;
                }
            }

            //	
            if (clazz is not null)
            {
                var constructor = clazz.GetConstructor(
                    System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                //	new instance
                return (ISetupDefinition?)constructor!.Invoke(null);
            }
        }
        catch (Exception e)
        {
            throw new AdempiereException(e);
        }

        //	Default
        return null;
    }	//	getHandlerClass
}
