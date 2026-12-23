namespace Compiere.Db;

/// <summary>
/// Login principal/credential pair for JDBC-style connections.
/// Port of <c>org.compiere.db.SecurityPrincipal</c>.
/// </summary>
internal sealed class SecurityPrincipal
{
    /// <summary>The principal (user) name.</summary>
    internal string? Principal { get; set; }

    /// <summary>The credential (password).</summary>
    internal string? Credential { get; set; }
}
