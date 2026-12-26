using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPActivities</c> (225 J, partial): the activities dashboard panel.</summary>
public class DPActivities : DashboardPanel
{
    /// <summary>Java <c>DPActivities()</c>.</summary>
    public DPActivities()
    {
    }

    /// <summary>Java static <c>getNoticeCount()</c>: unprocessed AD_Note for the client and the user (or user 0).</summary>
    public static int getNoticeCount()
    {
        const string sql = "SELECT COUNT(1) FROM AD_Note WHERE AD_Client_ID=? AND AD_User_ID IN (0,?) AND Processed='N'";
        return DB.GetSQLValue(null, sql, Env.GetAD_Client_ID(Env.GetCtx()), Env.GetAD_User_ID(Env.GetCtx()));
    }

    /// <summary>Java static <c>getRequestCount()</c>: open R_Request of the user or role, due, with AddAccessSQL.</summary>
    public static int getRequestCount()
    {
        const string sql = "SELECT COUNT(1) FROM R_Request WHERE (SalesRep_ID=? OR AD_Role_ID=?) AND Processed='N'"
            + " AND (DateNextAction IS NULL OR TRUNC(DateNextAction, 'DD') <= TRUNC(SysDate, 'DD'))"
            + " AND (R_Status_ID IS NULL OR R_Status_ID IN (SELECT R_Status_ID FROM R_Status WHERE IsClosed='N'))";
        return DB.GetSQLValue(null, MRole.GetDefault().AddAccessSQL(sql, "R_Request", false, true),
            Env.GetAD_User_ID(Env.GetCtx()), Env.GetAD_Role_ID(Env.GetCtx()));
    }

    /// <summary>Java static <c>getWorkflowCount()</c>: running AD_WF_Activity owned by user/responsible user/responsible role.</summary>
    public static int getWorkflowCount()
    {
        var count = 0;
        var sql = "SELECT count(*) FROM AD_WF_Activity a WHERE a.Processed='N' AND a.WFState='OS' AND ("
            + " a.AD_User_ID=?"
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID"
            + " AND COALESCE(r.AD_User_ID,0)=0 AND COALESCE(r.AD_Role_ID,0)=0 AND (a.AD_User_ID=? OR a.AD_User_ID IS NULL))"
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND r.AD_User_ID=?)"
            + " OR EXISTS (SELECT * FROM AD_WF_Responsible r INNER JOIN AD_User_Roles ur ON (r.AD_Role_ID=ur.AD_Role_ID)"
            + " WHERE a.AD_WF_Responsible_ID=r.AD_WF_Responsible_ID AND ur.AD_User_ID=?))";
        var adUserId = Env.GetAD_User_ID(Env.GetCtx());
        try
        {
            count = DB.GetSQLValue(null, sql, adUserId, adUserId, adUserId, adUserId);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("[DPActivities] getWorkflowCount: " + exception.Message);
        }

        return count;
    }

    /// <inheritdoc />
    public override void refresh(ServerPushTemplate template)
    {
    }

    /// <summary>Java <c>updateUI()</c>: places the activity panels (the ZK panels are not ported).</summary>
    public override void updateUI()
    {
    }

    /// <summary>Java <c>onEvent(Event event)</c>.</summary>
    public void onEvent(object? eventArg)
    {
    }
}

