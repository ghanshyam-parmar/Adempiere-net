using Compiere.Process;

namespace org.adempiere.webui.process;

/// <summary>Port of <c>org.adempiere.webui.process.WProcessInfo</c> (134 J): the webui ProcessInfo with a class name.</summary>
public class WProcessInfo : ProcessInfo
{
    /// <summary>Java <c>setClassName(String className)</c>: maps the process class name to its webui class
    /// (ADClassNameMap, then the dynamic package/W-prefix translation) before storing it.</summary>.
    /// <summary>Java ctor.</summary>
    public WProcessInfo(string? title, int adProcessId, int tableId, int recordId)
        : base(title, adProcessId, tableId, recordId)
    {
    }

    /// <summary>Java ctor.</summary>
    public WProcessInfo(string? title, int adProcessId) : base(title, adProcessId, 0, 0)
    {
    }

    /// <summary>Java <c>setClassName(String className)</c>: maps the process class name to its webui class
    /// (ADClassNameMap, then the dynamic package/W-prefix translation) before storing it.</summary>
    public void setClassName(string? className)
    {
        string? zkName = null;
        if (!string.IsNullOrWhiteSpace(className))
        {
            zkName = org.adempiere.webui.util.ADClassNameMap.get(className!) ?? dynamicTranslate(className);
        }

        zkName ??= className;
        SetClassName(zkName);
    }

    /// <summary>Java <c>dynamicTranslate(String className)</c>: org.compiere/org.adempiere package and W-class prefix
    /// translation when the target webui type exists.</summary>
    private static string? dynamicTranslate(string? className)
    {
        if (string.IsNullOrWhiteSpace(className))
        {
            return null;
        }

        const string prefix = "@script:";
        if (className!.StartsWith(prefix, StringComparison.Ordinal))
        {
            return className;
        }

        const string zkPackage = "org.adempiere.webui.";
        const string zkPrefix = "W";
        string? tail = null;
        if (className.StartsWith("org.compiere.", StringComparison.Ordinal))
        {
            tail = className["org.compiere.".Length..];
        }
        else if (className.StartsWith("org.adempiere.", StringComparison.Ordinal))
        {
            tail = className["org.adempiere.".Length..];
        }

        string? zkName = null;
        if (tail is not null)
        {
            zkName = zkPackage + tail;
            if (!TypeExists(zkName))
            {
                zkName = null;
            }

            if (zkName is null)
            {
                var lastDot = tail.LastIndexOf('.');
                if (lastDot >= 0)
                {
                    zkName = zkPackage
                        + (lastDot > 0 ? tail[..(lastDot + 1)] : string.Empty)
                        + zkPrefix + tail[(lastDot + 1)..];
                }
                else
                {
                    zkName = zkPackage + zkPrefix + tail;
                }

                if (!TypeExists(zkName))
                {
                    zkName = null;
                }
            }
        }

        if (zkName is null)
        {
            var lastDot = className.LastIndexOf('.');
            if (lastDot >= 0)
            {
                zkName = className[..(lastDot + 1)] + "W" + className[(lastDot + 1)..];
                if (!TypeExists(zkName))
                {
                    zkName = null;
                }
            }
        }

        return zkName;
    }

    private static bool TypeExists(string typeName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.GetType(typeName) is not null)
            {
                return true;
            }
        }

        return false;
    }
}

