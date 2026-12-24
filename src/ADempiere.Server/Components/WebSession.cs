namespace Adempiere.Server.Components;

/// <summary>Per-circuit (scoped) state of the Blazor Server web client: the logged-in context of the WinForms/zkwebui login.</summary>
public sealed class WebSession
{
    /// <summary>The Env context of the logged-in user (same values the WinForms login leaves in Env.GetCtx()).</summary>
    public IDictionary<string, object?>? Ctx { get; set; }

    /// <summary>Whether a login is active.</summary>
    public bool LoggedIn => Ctx is not null;

    /// <summary>AD_User_ID.</summary>
    public int UserId { get; set; }

    /// <summary>AD_Role_ID.</summary>
    public int RoleId { get; set; }

    /// <summary>AD_Client_ID.</summary>
    public int ClientId { get; set; }

    /// <summary>AD_Org_ID.</summary>
    public int OrgId { get; set; }

    /// <summary>M_Warehouse_ID.</summary>
    public int WarehouseId { get; set; }

    /// <summary>AD_Language.</summary>
    public string? Language { get; set; }

    /// <summary>Clears the session.</summary>
    public void Logout()
    {
        Ctx = null;
        UserId = RoleId = ClientId = OrgId = WarehouseId = 0;
        Language = null;
    }
}
