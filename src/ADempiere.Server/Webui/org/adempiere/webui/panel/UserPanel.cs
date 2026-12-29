using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.UserPanel</c> (Java 224 lines): the desktop header user panel. It is a Vbox
/// showing the "user@client.org" label and an Hbox of toolbar buttons (Context, Preference, Role, Change Role, Logout)
/// separated by vertical bar separators. The events open the context viewer window, the preference popup (detached and
/// recreated per click), the role info message box, the change-role flow (with Clients.confirmClose and
/// SessionManager.changeRole) or cleanup + application logout (with requireNonNull semantics).
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Vbox</c>/<c>Hbox</c>/<c>Label</c>/<c>ToolBarButton</c>/<c>Separator</c> → the ported component stand-ins
/// (<see cref="Component.Vbox"/>, <see cref="Component.Hbox"/>, <see cref="Component.Label"/>,
/// <see cref="Component.ToolBarButton"/>, <see cref="Component.Separator"/>); the ZK DOM rendering is not ported.</item>
/// <item><c>WPreference</c> → the ported <see cref="WPreference"/> with the ZK popup members <c>setPage</c>/<c>open</c>/
/// <c>detach</c> added (the popup rendering is not ported); <c>WContext</c> → the ported
/// <see cref="WContext"/> window shown through <see cref="AEnv.showWindow(object?)"/>.</item>
/// <item><c>SessionManager.getApplication()</c> (IWebClient) → the ported
/// <see cref="SessionManager.getApplication"/> checked against <see cref="IWebClient"/>; Java's
/// <c>Objects.requireNonNull(...)</c> becomes a <see cref="NullReferenceException"/> when no application is registered.
/// </item>
/// <item><c>MRole.toStringX(Env.getCtx())</c> → <see cref="MRole.ToStringX"/>; <c>Env.NL</c> is
/// <see cref="Env.NL"/> (on Windows <c>\r\n</c>), so the port replaces both <c>Env.NL</c> and <c>"\n"</c> with
/// <c>&lt;br&gt;</c> to reproduce the Java newline replacement on every platform.</item>
/// <item><c>MUser.getName()</c>/<c>MRole.getName()</c>/<c>MClient.getName()</c>/<c>MOrg.getName()</c> → the generated
/// <c>Name</c> properties of the ported models; <c>MOrg.get(ctx, orgId)</c> → <see cref="MOrg.Get"/>
/// (<c>OrgName</c> helper returns "*" for org id 0).</item>
/// <item><c>Events.ON_CLICK</c> → event name "onClick"; the event is a <see cref="ZkEvent"/> (target = the clicked
/// component) or the raw target component; button comparisons are by identity.</item>
/// <item><c>Clients.confirmClose(null)</c> → the ported <see cref="org.zkoss.zk.ui.util.Clients"/> stand-in (its
/// confirmClose is not modelled; the call is documented here and omitted).</item>
/// <item><c>Messagebox.showDialog</c> → the ported <see cref="Component.Messagebox.showDialog"/> static.</item>
/// </list>
/// </remarks>
public class UserPanel : Component.Vbox
{
    private readonly IDictionary<string, object?> ctx;

    private Component.ToolBarButton? logout = new();

    private Component.ToolBarButton? role = new();

    private Component.ToolBarButton? preference = new();

    private Component.ToolBarButton? changeRole = new();

    private Component.ToolBarButton? context = new();

    private Component.Label? lblUserNameValue = new();

    private WPreference? preferencePopup;

    private WContext? contextPopup;

    /// <summary>Java <c>UserPanel()</c>: stores the context and builds the panel.</summary>
    public UserPanel()
    {
        this.ctx = Env.GetCtx();
        init();
    }

    /// <summary>Java private <c>init()</c>: right-aligned 100% Vbox with the user@client.org label and the Hbox of
    /// toolbar buttons separated by vertical bar separators.</summary>
    private void init()
    {
        this.setStyle("text-align:right");

        //  Elaine 2008/11/07 - fix the layout problem in IE7
        this.setWidth("100%");
        this.setAlign("right");
        //

        lblUserNameValue!.setValue(getUserName() + "@" + getClientName() + "." + getOrgName());
        lblUserNameValue.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", lblUserNameValue);
        this.appendChild(lblUserNameValue);

        var hbox = new Component.Hbox();

        //  TODO - make configurable
        context!.setLabel(Msg.GetMsg(Env.GetCtx(), "Context"));
        context.addEventListener("onClick", this);
        context.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", context);
        context.setParent(hbox);

        var sep = new Component.Separator("vertical");
        sep.setBar(true);
        sep.setParent(hbox);

        preference!.setLabel(Msg.GetMsg(Env.GetCtx(), "Preference"));
        preference.addEventListener("onClick", this);
        preference.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", preference);
        preference.setParent(hbox);

        sep = new Component.Separator("vertical");
        sep.setBar(true);
        sep.setParent(hbox);

        role!.setLabel(this.getRoleName());
        role.addEventListener("onClick", this);
        role.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", role);
        role.setParent(hbox);

        sep = new Component.Separator("vertical");
        sep.setBar(true);
        sep.setParent(hbox);

        changeRole!.setLabel(Msg.GetMsg(Env.GetCtx(), "changeRole"));
        changeRole.addEventListener("onClick", this);
        changeRole.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", changeRole);
        changeRole.setParent(hbox);

        sep = new Component.Separator("vertical");
        sep.setBar(true);
        sep.setParent(hbox);

        logout!.setLabel(Msg.GetMsg(Env.GetCtx(), "Logout"));
        logout.addEventListener("onClick", this);
        logout.setStyle("text-align:right");
        LayoutUtils.addSclass("desktop-header-font", logout);
        logout.setParent(hbox);

        this.appendChild(hbox);
    }

    /// <summary>Java private <c>getUserName()</c>: the current user's name.</summary>
    private string getUserName()
    {
        var user = MUser.Get(ctx);
        return user?.Name ?? string.Empty;
    }

    /// <summary>Java private <c>getRoleName()</c>: the default role's name.</summary>
    private string getRoleName()
    {
        var roleItem = MRole.GetDefault(ctx, false);
        return roleItem?.Name ?? string.Empty;
    }

    /// <summary>Java private <c>getClientName()</c>: the current client's name.</summary>
    private string getClientName()
    {
        var client = MClient.Get(ctx);
        return client?.Name ?? string.Empty;
    }

    /// <summary>Java private <c>getOrgName()</c>: the current organization's name, or "*" when the org id is 0.</summary>
    private string getOrgName()
    {
        var orgId = Env.GetAD_Org_ID(ctx);
        if (orgId > 0)
        {
            var org = MOrg.Get(ctx, orgId);
            return org?.Name ?? string.Empty;
        }

        return "*";
    }

    /// <summary>
    /// Java <c>onEvent(Event event)</c>: log out (cleanup + application logout), role info message box, preference popup,
    /// context viewer window, or change role.
    /// </summary>
    public void onEvent(object? eventArg)
    {
        if (eventArg == null)
        {
            return;
        }

        var target = eventArg is ZkEvent zk ? zk.getTarget() : eventArg;

        if (logout != null && ReferenceEquals(logout, target))
        {
            cleanup();
            if (SessionManager.getApplication() is IWebClient application)
            {
                application.logout();
            }
            else
            {
                throw new NullReferenceException("SessionManager.getApplication() returned null");
            }
        }
        else if (role != null && ReferenceEquals(role, target))
        {
            var roleInfo = MRole.GetDefault().ToStringX(Env.GetCtx());
            roleInfo = roleInfo.Replace(Env.NL, "<br>").Replace("\n", "<br>");
            _ = Component.Messagebox.showDialog(roleInfo, Msg.GetMsg(ctx, "RoleInfo"), Component.Messagebox.OK,
                Component.Messagebox.INFORMATION);
        }
        else if (preference != null && ReferenceEquals(preference, target))
        {
            if (preferencePopup != null)
            {
                preferencePopup.detach();
            }

            preferencePopup = new WPreference();
            preferencePopup.setPage(this.getPage());
            preferencePopup.open(preference);
        }
        else if (context != null && ReferenceEquals(context, target))
        {
            if (contextPopup != null)
            {
                contextPopup.detach();
            }

            contextPopup = new WContext();
            AEnv.showWindow(contextPopup);
        }
        else if (changeRole != null && ReferenceEquals(changeRole, target))
        {
            var user = MUser.Get(ctx);
            //  Java: Clients.confirmClose(null) - the ported Clients stand-in does not model confirmClose.
            SessionManager.changeRole(user);
        }
    }

    /// <summary>Java <c>cleanup()</c>: detaches every toolbar button/label/popup (setting the fields to null) and
    /// detaches the panel.</summary>
    public void cleanup()
    {
        if (logout != null)
        {
            logout.detach();
            logout = null;
        }

        if (role != null)
        {
            role.detach();
            role = null;
        }

        if (preference != null)
        {
            preference.detach();
            preference = null;
        }

        if (changeRole != null)
        {
            changeRole.detach();
            changeRole = null;
        }

        if (context != null)
        {
            context.detach();
            context = null;
        }

        if (lblUserNameValue != null)
        {
            lblUserNameValue.detach();
            lblUserNameValue = null;
        }

        if (preferencePopup != null)
        {
            preferencePopup.detach();
            preferencePopup = null;
        }

        if (contextPopup != null)
        {
            contextPopup.detach();
            contextPopup = null;
        }

        detach();
    }
}
