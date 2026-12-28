using System.Globalization;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.@event;
using org.adempiere.webui.session;
using org.adempiere.webui.theme;
using org.adempiere.webui.util;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;
using ApplicationException = org.adempiere.webui.exception.ApplicationException;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.RolePanel</c> (555 Java lines): the role-selection panel. It authenticates the
/// user through <see cref="Login"/>, loads the user preferences, fills the role / client / organisation / warehouse
/// combo boxes (each selection rebuilding the next list, defaulting to the saved preference), validates the selection
/// with the login manager, saves the chosen preferences and completes or cancels the login through
/// <see cref="LoginWindow"/>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions / gaps.</b></para>
/// <list type="bullet">
/// <item>The ZK zhtml widgets (<c>Table</c>, <c>Tr</c>, <c>Td</c>, zul <c>Image</c>) and the ALoginRes resource bundle
/// are the stand-ins declared in <c>LoginPanel.cs</c> (<c>LoginTable</c>, <c>LoginTr</c>, <c>LoginTd</c>,
/// <c>LoginImage</c>, <c>LoginPanelRes</c> — base English bundle); the zul <c>Div</c> is a <see cref="Component.Panel"/>.
/// <c>lblRole.rightAlign()</c> appends the <see cref="org.adempiere.webui.RightAlignedDiv"/> wrapper.</item>
/// <item>ZK client calls are not executed: <c>AuFocus</c>/<c>Clients.response</c> becomes
/// <see cref="focusedComponent"/> plus the <c>focus</c> attribute on the role combo box, and
/// <c>Executions.sendRedirect("index.zul")</c> (password-reset path) records <see cref="redirectUrl"/> for the host.</item>
/// <item>ZK events are passed to <see cref="onEvent"/> as a <see cref="ZkEvent"/> (or directly as the target component /
/// action id string). The ported <c>Combobox</c> stand-in has no <c>addEventListener</c> and no autocomplete/autodrop
/// flags (the derived AutoComplete owns those names), so the flags are recorded as component attributes and
/// <see cref="onEvent"/> is the dispatch entry. As in Java, the panel's own <c>btnOk</c>/<c>btnCancel</c> are created
/// but never added to the layout; the <c>ConfirmPanel</c> buttons (ids "Ok"/"Cancel") drive OK/Cancel.</item>
/// <item><c>UserPreference</c> obtained from the ported <see cref="SessionManager"/> is nullable (Java assumes
/// non-null): a missing preference is treated as empty defaults and the final <c>savePreference</c> is skipped.
/// Non-numeric/null combo item values are skipped instead of throwing <c>NumberFormatException</c>/
/// <c>NullPointerException</c>; when the user name and password are null (the <c>MUser</c> constructor) the
/// <c>login.getRoles(m_userName, m_password)</c> refresh still runs, as in Java.</item>
/// <item><c>WrongValueException</c> is the local stand-in declared in <c>LoginPanel.cs</c>; <c>wndLogin</c> is typed
/// <see cref="LoginWindow"/> and null-safe; <c>wndLogin.detach()</c> in <see cref="cleanup"/> uses the ported Window's
/// <see cref="Component.Window.dispose"/> (the ported Window has no <c>detach</c>).</item>
/// </list>
/// </remarks>
public class RolePanel : Component.Window
{
    private const string RESOURCE = "org.compiere.apps.ALoginRes";

    /// <summary>Java <c>Env.M_WAREHOUSE_ID</c> (the ported Env does not declare the constant).</summary>
    private const string M_WAREHOUSE_ID = "#M_Warehouse_ID";

    private LoginWindow? wndLogin;
    private Login? login;
    private KeyNamePair[]? rolesKNPairs;

    private Component.Combobox? lstRole;
    private Component.Combobox? lstClient;
    private Component.Combobox? lstOrganisation;
    private Component.Combobox? lstWarehouse;
    private Component.Label? lblRole;
    private Component.Label? lblClient;
    private Component.Label? lblOrganisation;
    private Component.Label? lblWarehouse;
    private Component.Button? btnOk;
    private Component.Button? btnCancel;

    /// <summary>Context (Java <c>m_ctx</c>).</summary>
    private IDictionary<string, object?>? m_ctx;

    /// <summary>Username (Java <c>m_userName</c>).</summary>
    private string? m_userName;

    /// <summary>Password (Java <c>m_password</c>).</summary>
    private string? m_password;

    /// <summary>The user name supplied to the (ctx, loginWindow, userName, password) constructor (read-only view of
    /// Java's <c>m_userName</c>).</summary>
    public string? userName => m_userName;

    /// <summary>Java <c>AuFocus</c> target substitute: the component that receives focus (the role combo box).</summary>
    public object? focusedComponent { get; private set; }

    /// <summary>Java <c>Executions.sendRedirect("index.zul")</c> substitute: the redirect URL set by
    /// <see cref="validateRoles"/> on the password-reset path, for the host to navigate.</summary>
    public string? redirectUrl { get; private set; }

    /// <summary>Java <c>RolePanel(Properties ctx, LoginWindow loginWindow, String userName, String password)</c>:
    /// authenticates the user and loads the preferences, then builds the panel and focuses the role combo box.</summary>
    public RolePanel(IDictionary<string, object?> ctx, LoginWindow? loginWindow, string? userName, string? password)
    {
        wndLogin = loginWindow;
        m_ctx = ctx;
        m_userName = userName;
        m_password = password;
        login = new Login(ctx);
        rolesKNPairs = login.GetRoles(userName, password);
        if (rolesKNPairs is null)
        {
            throw new ApplicationException("Login is invalid, UserName: " + userName + " and Password:" + password);
        }

        //	Load the User preferences
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        SessionManager.setUserAuthentication(sessionId, password);
        SessionManager.loadUserPreference(login.GetAuthenticatedUserId() ?? 0);
        initComponents();
        init();
        setId("rolePanel");

        //	Java: AuFocus auf = new AuFocus(lstRole); Clients.response(auf);
        lstRole?.setAttribute("focus", true);
        focusedComponent = lstRole;
    }

    /// <summary>Java <c>RolePanel(Properties ctx, LoginWindow loginWindow, MUser user)</c>: authenticates an already
    /// identified user (e.g. after external authentication) and builds the panel.</summary>
    public RolePanel(IDictionary<string, object?> ctx, LoginWindow? loginWindow, MUser user)
    {
        wndLogin = loginWindow;
        m_ctx = ctx;
        login = new Login(ctx);
        rolesKNPairs = login.GetRoles(user);
        if (rolesKNPairs is null)
        {
            throw new ApplicationException("Login is invalid, User: " + user.Value);
        }

        //	Load the User preferences
        var sessionId = Env.GetContext(Env.GetCtx(), SessionContextListener.SERVLET_SESSION_ID);
        SessionManager.setUserAuthentication(sessionId, sessionId);
        SessionManager.loadUserPreference(login.GetAuthenticatedUserId() ?? 0);
        initComponents();
        init();
        setId("rolePanel");

        //	Java: AuFocus auf = new AuFocus(lstRole); Clients.response(auf);
        lstRole?.setAttribute("focus", true);
        focusedComponent = lstRole;
    }

    private void init()
    {
        var div = new Component.Panel();
        div.setSclass(ITheme.LOGIN_BOX_HEADER_CLASS);
        var label = new Component.Label("Login");
        label.setSclass(ITheme.LOGIN_BOX_HEADER_TXT_CLASS);
        div.appendChild(label);
        appendChild(div);

        var table = new LoginTable();
        table.setId("grdChooseRole");
        table.setDynamicProperty("cellpadding", "0");
        table.setDynamicProperty("cellspacing", "5");
        table.setSclass(ITheme.LOGIN_BOX_BODY_CLASS);
        appendChild(table);

        var tr = new LoginTr();
        table.appendChild(tr);
        var td = new LoginTd();
        td.setSclass(ITheme.LOGIN_BOX_HEADER_LOGO_CLASS);
        tr.appendChild(td);
        td.setDynamicProperty("colspan", "2");
        var image = new LoginImage();
        image.setSrc(ThemeManager.getLargeLogo());
        td.appendChild(image);

        tr = new LoginTr();
        tr.setId("rowRole");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblRole!.rightAlign());
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(lstRole);

        tr = new LoginTr();
        tr.setId("rowclient");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblClient!.rightAlign());
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(lstClient);

        tr = new LoginTr();
        tr.setId("rowOrganisation");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblOrganisation!.rightAlign());
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(lstOrganisation);

        tr = new LoginTr();
        tr.setId("rowWarehouse");
        table.appendChild(tr);
        td = new LoginTd();
        tr.appendChild(td);
        td.setSclass(ITheme.LOGIN_LABEL_CLASS);
        td.appendChild(lblWarehouse!.rightAlign());
        td = new LoginTd();
        td.setSclass(ITheme.LOGIN_FIELD_CLASS);
        tr.appendChild(td);
        td.appendChild(lstWarehouse);

        div = new Component.Panel();
        div.setSclass(ITheme.LOGIN_BOX_FOOTER_CLASS);
        var pnlButtons = new Component.ConfirmPanel(true);
        pnlButtons.addActionListener(this);
        LayoutUtils.addSclass(ITheme.LOGIN_BOX_FOOTER_PANEL_CLASS, pnlButtons);
        pnlButtons.setWidth(null);
        pnlButtons.getButton(Component.ConfirmPanel.A_OK)?.setSclass(ITheme.LOGIN_BUTTON_CLASS);
        pnlButtons.getButton(Component.ConfirmPanel.A_CANCEL)?.setSclass(ITheme.LOGIN_BUTTON_CLASS);
        div.appendChild(pnlButtons);
        appendChild(div);
    }

    private void initComponents()
    {
        var language = Env.GetLanguage(m_ctx);
        //	Java: ResourceBundle.getBundle(RESOURCE, language.getLocale()) — base bundle stand-in (see remarks).
        var res = new LoginPanelRes();

        lblRole = new Component.Label();
        lblRole.setId("lblRole");
        lblRole.setValue(res.getString("Role"));

        lblClient = new Component.Label();
        lblClient.setId("lblClient");
        lblClient.setValue(res.getString("Client"));

        lblOrganisation = new Component.Label();
        lblOrganisation.setId("lblOrganisation");
        lblOrganisation.setValue(res.getString("Organization"));

        lblWarehouse = new Component.Label();
        lblWarehouse.setId("lblWarehouse");
        lblWarehouse.setValue(res.getString("Warehouse"));

        lstRole = new Component.Combobox();
        //	Java ZK setAutocomplete(true)/setAutodrop(true): the ported Combobox stand-in has no such flags (the
        //	derived AutoComplete owns those names); recorded as component attributes.
        lstRole.setAttribute("autocomplete", true);
        lstRole.setAttribute("autodrop", true);
        lstRole.setId("lstRole");
        lstRole.setWidth("220px");

        lstClient = new Component.Combobox();
        lstClient.setAttribute("autocomplete", true);
        lstClient.setAttribute("autodrop", true);
        lstClient.setId("lstClient");
        lstClient.setWidth("220px");

        lstOrganisation = new Component.Combobox();
        lstOrganisation.setAttribute("autocomplete", true);
        lstOrganisation.setAttribute("autodrop", true);
        lstOrganisation.setId("lstOrganisation");
        lstOrganisation.setWidth("220px");

        lstWarehouse = new Component.Combobox();
        lstWarehouse.setAttribute("autocomplete", true);
        lstWarehouse.setAttribute("autodrop", true);
        lstWarehouse.setId("lstWarehouse");
        lstWarehouse.setWidth("220px");

        btnOk = new Component.Button();
        btnOk.setId("btnOk");
        btnOk.setLabel("Ok");
        btnOk.addEventListener("onClick", this);

        btnCancel = new Component.Button();
        btnCancel.setId("btnCancel");
        btnCancel.setLabel("Cancel");
        btnCancel.addEventListener("onClick", this);

        // initial role - Elaine 2009/02/06
        updateRoleList();
    }

    /// <summary>Rebuilds the role combo box from <c>rolesKNPairs</c>, selects the saved role preference (or the first
    /// role), hides the combo box for a single role when <c>ALogin_ShowOneRole</c> is off, then rebuilds the clients.
    /// </summary>
    private void updateRoleList()
    {
        lstRole!.getItems().Clear();
        lstRole.setSelectedItem(null);
        var userPreference = SessionManager.getUserPreference();
        var initDefault = userPreference?.getProperty(UserPreference.P_ROLE) ?? string.Empty;
        if (rolesKNPairs is not null)
        {
            for (var i = 0; i < rolesKNPairs.Length; i++)
            {
                var ci = new Component.ComboItem(rolesKNPairs[i].Name, rolesKNPairs[i].GetID());
                lstRole.appendChild(ci);
                if (string.Equals(rolesKNPairs[i].GetID(), initDefault, StringComparison.Ordinal))
                {
                    lstRole.setSelectedItem(ci);
                }
            }
        }

        if (lstRole.getSelectedIndex() == -1 && lstRole.getItemCount() > 0)
        {
            lstRole.setSelectedIndex(0);
        }

        //
        // If we have only one role, we can hide the combobox - metas-2009_0021_AP1_G94
        if (lstRole.getItemCount() == 1 && !MSysConfig.GetBooleanValue("ALogin_ShowOneRole", true))
        {
            lstRole.setSelectedIndex(0);
            lblRole!.setVisible(false);
            lstRole.setVisible(false);
        }
        else
        {
            lblRole!.setVisible(true);
            lstRole.setVisible(true);
        }

        updateClientList();
    }

    private void updateClientList()
    {
        lstClient!.getItems().Clear();
        lstClient.setSelectedItem(null);
        var lstItemRole = lstRole?.getSelectedItem();
        if (lstItemRole is not null)
        {
            //  initial client - Elaine 2009/02/06
            var userPreference = SessionManager.getUserPreference();
            var initDefault = userPreference?.getProperty(UserPreference.P_CLIENT) ?? string.Empty;
            var roleIdText = lstItemRole.getValue() as string;
            if (roleIdText is not null && int.TryParse(roleIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var roleId))
            {
                var roleKNPair = new KeyNamePair(roleId, lstItemRole.getLabel());
                var clientKNPairs = login?.GetClients(roleKNPair);
                if (clientKNPairs is not null && clientKNPairs.Length > 0)
                {
                    for (var i = 0; i < clientKNPairs.Length; i++)
                    {
                        var ci = new Component.ComboItem(clientKNPairs[i].Name, clientKNPairs[i].GetID());
                        lstClient.appendChild(ci);
                        if (string.Equals(clientKNPairs[i].GetID(), initDefault, StringComparison.Ordinal))
                        {
                            lstClient.setSelectedItem(ci);
                        }
                    }

                    if (lstClient.getSelectedIndex() == -1 && lstClient.getItemCount() > 0)
                    {
                        lstClient.setSelectedIndex(0);
                    }
                }
            }

            //
            //force reload of default role
            MRole.GetDefault(m_ctx!, true);
        }

        login?.GetRoles(m_userName, m_password);
        updateOrganisationList();
    }

    private void updateOrganisationList()
    {
        lstOrganisation!.getItems().Clear();
        //	Java: lstOrganisation.setText("") — the ported Combobox has no text field; clearing the items and the
        //	selection is the equivalent empty display.
        lstOrganisation.setSelectedItem(null);
        var lstItemClient = lstClient?.getSelectedItem();
        if (lstItemClient is not null)
        {
            //  initial organisation - Elaine 2009/02/06
            var userPreference = SessionManager.getUserPreference();
            var initDefault = userPreference?.getProperty(UserPreference.P_ORG) ?? string.Empty;
            var clientIdText = lstItemClient.getValue() as string;
            if (clientIdText is not null && int.TryParse(clientIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var clientId))
            {
                var clientKNPair = new KeyNamePair(clientId, lstItemClient.getLabel());
                var orgKNPairs = login?.GetOrgs(clientKNPair);
                if (orgKNPairs is not null && orgKNPairs.Length > 0)
                {
                    for (var i = 0; i < orgKNPairs.Length; i++)
                    {
                        var ci = new Component.ComboItem(orgKNPairs[i].Name, orgKNPairs[i].GetID());
                        lstOrganisation.appendChild(ci);
                        if (string.Equals(orgKNPairs[i].GetID(), initDefault, StringComparison.Ordinal))
                        {
                            lstOrganisation.setSelectedItem(ci);
                        }
                    }

                    if (lstOrganisation.getSelectedIndex() == -1 && lstOrganisation.getItemCount() > 0)
                    {
                        lstOrganisation.setSelectedIndex(0);
                    }
                }
            }

            //
        }

        updateWarehouseList();
    }

    private void updateWarehouseList()
    {
        lstWarehouse!.getItems().Clear();
        //	Java: lstWarehouse.setText("") — see updateOrganisationList.
        lstWarehouse.setSelectedItem(null);
        var lstItemOrganisation = lstOrganisation?.getSelectedItem();
        if (lstItemOrganisation is not null)
        {
            //  initial warehouse - Elaine 2009/02/06
            var userPreference = SessionManager.getUserPreference();
            var initDefault = userPreference?.getProperty(UserPreference.P_WAREHOUSE) ?? string.Empty;
            var organisationIdText = lstItemOrganisation.getValue() as string;
            if (organisationIdText is not null && int.TryParse(organisationIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var organisationId))
            {
                var organisationKNPair = new KeyNamePair(organisationId, lstItemOrganisation.getLabel());
                var warehouseKNPairs = login?.GetWarehouses(organisationKNPair);
                if (warehouseKNPairs is not null && warehouseKNPairs.Length > 0)
                {
                    for (var i = 0; i < warehouseKNPairs.Length; i++)
                    {
                        var ci = new Component.ComboItem(warehouseKNPairs[i].Name, warehouseKNPairs[i].GetID());
                        lstWarehouse.appendChild(ci);
                        if (string.Equals(warehouseKNPairs[i].GetID(), initDefault, StringComparison.Ordinal))
                        {
                            lstWarehouse.setSelectedItem(ci);
                        }
                    }

                    if (lstWarehouse.getSelectedIndex() == -1 && lstWarehouse.getItemCount() > 0)
                    {
                        lstWarehouse.setSelectedIndex(0);
                    }
                }
            }

            //
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: an <c>onSelect</c> on a combo box rebuilds the dependent lists, the OK
    /// button validates the roles and Cancel tells the login window the login was cancelled.</summary>
    public void onEvent(object? e)
    {
        var eventName = getEventName(e);
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;
        var eventCompId = getEventTargetId(target);

        if (eventName == "onSelect" || (eventName is null && target is Component.Combobox))
        {
            if (eventCompId is not null && eventCompId == lstRole?.getId())
            {
                updateClientList();
            }
            else if (eventCompId is not null && eventCompId == lstClient?.getId())
            {
                login?.GetRoles(m_userName, m_password);
                updateOrganisationList();
            }
            else if (eventCompId is not null && eventCompId == lstOrganisation?.getId())
            {
                updateWarehouseList();
            }
        }

        if (eventCompId == Component.ConfirmPanel.A_OK)
        {
            validateRoles();
        }
        else if (eventCompId == Component.ConfirmPanel.A_CANCEL)
        {
            wndLogin?.loginCancelled();
        }
    }

    private static string? getEventName(object? e)
    {
        if (e is ZkEvent zkEvent)
        {
            return zkEvent.getName();
        }

        if (e is string text && text is "onSelect" or "onChange" or "onClick" or "onCheck")
        {
            return text;
        }

        return null;
    }

    private static string? getEventTargetId(object? target) => target switch
    {
        Component.ConfirmPanel panel => panel.getId(),
        Component.Button button => button.getId() ?? button.getName(),
        Component.Combobox combobox => combobox.getId(),
        string text => text,
        _ => null,
    };

    /// <summary>Validates the selected role, client, organisation and (optional) warehouse through the login manager,
    /// saves the preferences and completes the login (or records the password-reset redirect).</summary>
    public void validateRoles()
    {
        var lstItemRole = lstRole?.getSelectedItem();
        var lstItemClient = lstClient?.getSelectedItem();
        var lstItemOrg = lstOrganisation?.getSelectedItem();
        var lstItemWarehouse = lstWarehouse?.getSelectedItem();

        if (lstItemRole is null || lstItemRole.getValue() is null)
        {
            throw new WrongValueException(lstRole, Msg.GetMsg(m_ctx!, "FillMandatory") + lblRole?.getValue());
        }
        else if (lstItemClient is null || lstItemClient.getValue() is null)
        {
            throw new WrongValueException(lstClient, Msg.GetMsg(m_ctx!, "FillMandatory") + lblClient?.getValue());
        }
        else if (lstItemOrg is null || lstItemOrg.getValue() is null)
        {
            throw new WrongValueException(lstOrganisation, Msg.GetMsg(m_ctx!, "FillMandatory") + lblOrganisation?.getValue());
        }

        var orgId = 0;
        var warehouseId = 0;
        //	Java casts the combo value to String and parses it with Integer.parseInt.
        orgId = int.Parse(lstItemOrg!.getValue() as string ?? Convert.ToString(lstItemOrg.getValue(), CultureInfo.InvariantCulture) ?? string.Empty,
            NumberStyles.Integer, CultureInfo.InvariantCulture);
        var orgKNPair = new KeyNamePair(orgId, lstItemOrg.getLabel());
        KeyNamePair? warehouseKNPair = null;
        if (lstItemWarehouse is not null && lstItemWarehouse.getValue() is not null)
        {
            warehouseId = int.Parse(lstItemWarehouse.getValue() as string ?? Convert.ToString(lstItemWarehouse.getValue(), CultureInfo.InvariantCulture) ?? string.Empty,
                NumberStyles.Integer, CultureInfo.InvariantCulture);
            warehouseKNPair = new KeyNamePair(warehouseId, lstItemWarehouse.getLabel());
        }

        var msg = login!.ValidateLogin(orgKNPair);
        if (!string.IsNullOrEmpty(msg))
        {
            throw new WrongValueException(msg);
        }

        msg = login.LoadPreferences(orgKNPair, warehouseKNPair, null, null);
        if (!string.IsNullOrEmpty(msg))
        {
            throw new WrongValueException(msg);
        }

        if (wndLogin?.isPassReset() == true)
        {
            //	Java: Executions.sendRedirect("index.zul");
            redirectUrl = "index.zul";
        }
        else
        {
            wndLogin?.loginCompleted();
        }

        // Elaine 2009/02/06 save preference to AD_Preference
        var userPreference = SessionManager.getUserPreference();
        if (userPreference is not null)
        {
            userPreference.setProperty(UserPreference.P_LANGUAGE, Env.GetContext(m_ctx!, UserPreference.LANGUAGE_NAME));
            userPreference.setProperty(UserPreference.P_ROLE, lstItemRole is not null ? lstItemRole.getValue() as string : "0");
            userPreference.setProperty(UserPreference.P_CLIENT, lstItemClient is not null ? lstItemClient.getValue() as string : "0");
            userPreference.setProperty(UserPreference.P_ORG, lstItemOrg is not null ? lstItemOrg.getValue() as string : "0");
            userPreference.setProperty(UserPreference.P_WAREHOUSE, lstItemWarehouse is not null ? lstItemWarehouse.getValue() as string : "0");
            userPreference.savePreference();
        }
        //
    }

    /// <summary>Java <c>isDeferrable()</c>.</summary>
    public bool isDeferrable() => false;

    /// <summary>Java <c>changeRole(Properties ctx)</c>: rebuilds the lists and selects the role, client, organisation and
    /// warehouse held in the given context.</summary>
    public void changeRole(IDictionary<string, object?> ctx)
    {
        updateRoleList();
        var adRoleId = Env.GetAD_Role_ID(ctx);
        lstRole!.setValue(adRoleId);
        updateClientList();
        var adClientId = Env.GetAD_Client_ID(ctx);
        lstClient!.setValue(adClientId);
        updateOrganisationList();
        var adOrgId = Env.GetAD_Org_ID(ctx);
        lstOrganisation!.setValue(adOrgId);
        updateWarehouseList();
        var mWarehouseId = Env.GetContextAsInt(ctx, M_WAREHOUSE_ID);
        lstWarehouse!.setValue(mWarehouseId);
    }

    /// <summary>Java <c>cleanup()</c>: detaches and cleans the login window, then releases every field.</summary>
    public void cleanup()
    {
        if (wndLogin is not null)
        {
            //	Java: wndLogin.detach() — the ported Window exposes dispose() for detach.
            wndLogin.dispose();
            wndLogin.cleanup();
        }

        wndLogin = null;
        login = null;
        rolesKNPairs = null;
        lstRole = null;
        lstClient = null;
        lstOrganisation = null;
        lstWarehouse = null;
        lblRole = null;
        lblClient = null;
        lblOrganisation = null;
        lblWarehouse = null;
        btnOk = null;
        btnCancel = null;
        m_ctx = null;
        focusedComponent = null;
    }
}
