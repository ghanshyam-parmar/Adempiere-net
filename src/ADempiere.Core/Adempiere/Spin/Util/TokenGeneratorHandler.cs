using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Singleton registry that instantiates and caches token generators per token type (the class name is read from the
/// token definition).
/// Port of <c>org.spin.util.TokenGeneratorHandler</c> (182 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item>Java's <c>ITokenGenerator</c>/<c>IThirdPartyAccessGenerator</c> (<c>org.spin.util</c>) are already ported as
/// <see cref="Compiere.Util.ITokenGenerator"/>/<see cref="Compiere.Util.IThirdPartyAccessGenerator"/>; this class uses
/// those contracts.</item>
/// <item><c>Class.forName</c>/<c>getDeclaredConstructor().newInstance()</c> → <see cref="Type.GetType(string)"/> plus
/// <see cref="Activator.CreateInstance(Type,bool)"/> with <c>nonPublic: true</c> (the Java call obtains the declared —
/// possibly non-public — no-argument constructor).</item>
/// <item><b>Dead superclass walk</b>: Java then walks <c>clazz.getSuperclass()</c> comparing each entry with
/// <c>ITokenGenerator.class</c>. That comparison can never succeed (an interface is never a superclass), so the walk
/// has no observable behaviour; the port drops it and keeps the same <c>"Not found Class: "</c> log line. The
/// assignability test already covers every implementation, including inherited ones.</item>
/// <item><c>CLogger.getCLogger(Class)</c> → <see cref="CLogger.GetCLogger(Type)"/>;
/// <c>logger.log(Level.SEVERE, msg)</c> → <see cref="CLogger.Log(LogLevel,string)"/>.</item>
/// <item><c>throws Exception</c> is not part of a C# signature; the same <see cref="Exception"/> instances are thrown
/// instead (<c>"Class for connection not found"</c>).</item>
/// </list>
/// </remarks>
public class TokenGeneratorHandler
{
    private static TokenGeneratorHandler? tokenHandler;

    /// <summary>Token Generator.</summary>
    private readonly Dictionary<string, ITokenGenerator> tokenGeneratorMap;

    private static readonly CLogger logger = CLogger.GetCLogger(typeof(TokenGeneratorHandler));

    /// <summary>
    /// Singleton.
    /// </summary>
    /// <returns>The shared handler.</returns>
    public static TokenGeneratorHandler GetInstance()
    {
        tokenHandler ??= new TokenGeneratorHandler();
        return tokenHandler;
    }

    /// <summary>
    /// Instance hash map.
    /// </summary>
    private TokenGeneratorHandler()
    {
        tokenGeneratorMap = new Dictionary<string, ITokenGenerator>();
    }

    /// <summary>
    /// Get Database.
    /// </summary>
    /// <param name="tokenType">Token type (Java allows <see langword="null"/>; a null type fails the lookup like Java).</param>
    /// <returns>The generator for the token type.</returns>
    /// <exception cref="Exception">When no generator class can be loaded (same Java exception message).</exception>
    public ITokenGenerator GetTokenGenerator(string? tokenType)
    {
        //	Java's HashMap.containsKey(null) is legal (it simply misses); the null test keeps that behaviour, because
        //	.NET's Dictionary rejects a null key with an ArgumentException.
        if (tokenType is null || !tokenGeneratorMap.TryGetValue(tokenType, out var tokenGenerator))
        {
            LoadClass(tokenType);
            tokenGenerator = tokenGeneratorMap[tokenType!];
        }

        //	Default return
        return tokenGenerator;
    }

    /// <summary>
    /// Generate Token for User ID.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <param name="userId">User.</param>
    /// <returns>Generated token value.</returns>
    public string? GenerateToken(string? tokenType, int userId)
        => GetTokenGenerator(tokenType).GenerateToken(tokenType, userId);

    /// <summary>
    /// Validate a Generated Token.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <param name="token">Token value.</param>
    /// <param name="userId">User.</param>
    /// <returns><see langword="true"/> when the token is valid.</returns>
    public bool ValidateToken(string? tokenType, string? token, int userId)
        => GetTokenGenerator(tokenType).ValidateToken(token, userId);

    /// <summary>
    /// Get a Token.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <returns>The token record.</returns>
    public MADToken? GetToken(string? tokenType)
        => GetTokenGenerator(tokenType).GetToken();

    /// <summary>
    /// Get class name for instance.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <returns>Class name, or <see langword="null"/> when there is no such definition.</returns>
    private static string? GetClassname(string? tokenType)
    {
        var definition = MADTokenDefinition.GetByTokenType(Env.GetCtx(), tokenType, null);
        if (definition is null)
        {
            return null;
        }

        //	Default
        return definition.Classname;
    }

    /// <summary>
    /// Get Class from device type, used for handler.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <returns>The handler class, or <see langword="null"/> when it cannot be resolved.</returns>
    private static Type? GetHandlerClass(string? tokenType)
    {
        var className = GetClassname(tokenType);
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(className))
        {
            return null;
        }

        try
        {
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!);
            if (clazz is not null && typeof(ITokenGenerator).IsAssignableFrom(clazz))
            {
                return clazz;
            }

            //	Java's superclass walk cannot match (see the type remarks); nothing else to try.
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, "Loading class Error" + e.Message);
        }

        //
        logger.Log(LogLevel.Severe, "Not found Class: " + className);
        return null;
    } //	getHandlerClass

    /// <summary>
    /// Load class for export.
    /// </summary>
    /// <param name="tokenType">Token type.</param>
    /// <exception cref="Exception">When the class cannot be loaded or instantiated.</exception>
    private void LoadClass(string? tokenType)
    {
        //	Load it
        //	Get class from parent
        var clazz = GetHandlerClass(tokenType);
        //	Not yet implemented
        if (clazz is null)
        {
            logger.Log(LogLevel.Severe, "Class not found, Using Standard Class");
            throw new Exception("Class for connection not found");
        }

        //
        var generator = (ITokenGenerator?)Activator.CreateInstance(clazz, nonPublic: true)
                        ?? throw new Exception("Class for connection not found");
        tokenGeneratorMap[tokenType!] = generator;
    }
}
