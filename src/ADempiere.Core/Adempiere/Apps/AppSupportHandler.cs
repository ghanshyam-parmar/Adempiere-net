using Compiere.Util;

namespace Adempiere.Apps;

/// <summary>
/// Loads and caches application-support implementations per support definition.
/// Port of <c>org.spin.util.AppSupportHandler</c>.
/// </summary>
/// <remarks>
/// Java resolves the implementation with <c>Class.forName</c>; the port uses <see cref="Type.GetType(string)"/> and
/// <see cref="Activator"/> (the C# equivalent), keeping the same cache keyed by <c>AD_AppSupport_ID</c>.
/// </remarks>
public class AppSupportHandler
{
    private static AppSupportHandler? appSupportHandler;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(AppSupportHandler));

    private readonly Dictionary<int, IAppSupport> appSupportGeneratorMap;

    /// <summary>The singleton handler.</summary>
    public static AppSupportHandler GetInstance()
    {
        appSupportHandler ??= new AppSupportHandler();
        return appSupportHandler;
    }

    private AppSupportHandler()
    {
        appSupportGeneratorMap = [];
    }

    /// <summary>The support implementation for a registration, or <see langword="null"/>.</summary>
    public IAppSupport? GetAppSupport(MADAppRegistration? registration)
    {
        if (registration is null)
        {
            return null;
        }

        var appSupportId = registration.Get_ValueAsInt(registration.GetColumnIndex("AD_AppSupport_ID"));
        if (!appSupportGeneratorMap.ContainsKey(appSupportId))
        {
            LoadClass(registration.Get_ValueAsInt(registration.GetColumnIndex("AD_AppRegistration_ID")),
                appSupportId);
            return appSupportGeneratorMap.GetValueOrDefault(appSupportId);
        }

        // Default return.
        var supportedApplication = appSupportGeneratorMap[appSupportId];
        supportedApplication.SetAppRegistrationId(
            registration.Get_ValueAsInt(registration.GetColumnIndex("AD_AppRegistration_ID")));
        return supportedApplication;
    }

    private static string? GetClassname(int appSupportId)
        => MADAppSupport.GetById(Env.GetCtx(), appSupportId, null)?.Classname;

    private static Type? GetHandlerClass(int appSupportId)
    {
        var className = GetClassname(appSupportId);
        // Validate null values.
        if (Compiere.Util.Util.IsEmpty(className))
        {
            return null;
        }

        try
        {
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!);
            if (clazz is not null && typeof(IAppSupport).IsAssignableFrom(clazz))
            {
                return clazz;
            }

            // Java then walks the superclass chain looking for IAppSupport; .NET has no such need because the
            // assignability check above already covers inheritance.
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "Loading class Error" + e.Message);
        }

        Log.Log(LogLevel.Severe, "Not found Class: " + className);
        return null;
    }

    private void LoadClass(int appRegistrationId, int appSupportId)
    {
        // Load it: get the class from the support definition.
        var clazz = GetHandlerClass(appSupportId);
        if (clazz is null)
        {
            Log.Log(LogLevel.Severe, "Class not found, Using Standard Class");
            throw new InvalidOperationException("Class for connection not found");
        }

        var generator = (IAppSupport?)Activator.CreateInstance(clazz)
                        ?? throw new InvalidOperationException("Class for connection not found");
        generator.SetAppRegistrationId(appRegistrationId);
        appSupportGeneratorMap[appSupportId] = generator;
    }
}
