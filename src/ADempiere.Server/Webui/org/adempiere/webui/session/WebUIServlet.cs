namespace org.adempiere.webui.session;

/// <summary>Port of <c>org.adempiere.webui.session.WebUIServlet</c> (161 J, partial): the webui servlet.</summary>
public class WebUIServlet
{
    /// <summary>Running service calls (Java <c>serviceCounter</c>).</summary>
    private int serviceCounter;

    /// <summary>Java <c>lock</c> (renamed because <c>lock</c> is a C# keyword): guards <see cref="serviceCounter"/>.</summary>
    private readonly object serviceLock = new();

    /// <summary>Java <c>init(ServletConfig)</c>.</summary>
    public void init(object? servletConfig)
    {
    }

    /// <summary>Java <c>service(HttpServletRequest, HttpServletResponse)</c>.</summary>
    public void service(object? request, object? response)
    {
        enteringServiceMethod();
        try
        {
            //	Java: super.service(request, response) — the ZK servlet container (DHtmlLayoutServlet) is not ported.
            _ = request;
            _ = response;
        }
        finally
        {
            leavingServiceMethod();
        }
    }

    /// <summary>Java <c>destroy()</c>.</summary>
    public void destroy()
    {
    }

    /// <summary>Java <c>isShuttingDown()</c>.</summary>
    public bool isShuttingDown() => shuttingDown;

    /// <summary>The shutting-down flag (Java setShuttingDown).</summary>
    public bool shuttingDown { get; private set; }

    /// <summary>Java <c>setShuttingDown(boolean)</c>.</summary>
    public void setShuttingDown(bool flag) => shuttingDown = flag;

    /// <summary>Java <c>enteringServiceMethod()</c>: increments the running-service counter.</summary>
    protected void enteringServiceMethod()
    {
        lock (serviceLock)
        {
            serviceCounter++;
        }
    }

    /// <summary>Java <c>leavingServiceMethod()</c>: decrements the counter and, once the last service call finishes while
    /// shutting down, wakes the thread waiting in destroy().</summary>
    protected void leavingServiceMethod()
    {
        lock (serviceLock)
        {
            serviceCounter--;
            if (serviceCounter == 0 && isShuttingDown())
            {
                Monitor.PulseAll(serviceLock);
            }
        }
    }

    /// <summary>Java <c>numServices()</c>: the number of running service calls.</summary>
    protected int numServices()
    {
        lock (serviceLock)
        {
            return serviceCounter;
        }
    }
}
