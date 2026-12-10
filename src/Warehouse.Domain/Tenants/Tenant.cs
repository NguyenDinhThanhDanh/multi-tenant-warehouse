using System.Text.RegularExpressions;
using Warehouse.Domain.Common;

namespace Warehouse.Domain.Tenants;

/// <summary>
/// A company that stores its goods in the warehouse.
/// </summary>
public sealed partial class Tenant : Entity<TenantId>
{
    public const int IdentifierMaxLength = 63;
    public const int NameMaxLength = 200;

    private Tenant() { } // Used by EF Core.

    /// <summary>Public, URL-safe key used to address the tenant, for example <c>contoso</c>.</summary>
    public string Identifier { get; private init; } = null!;

    public string Name { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public static Tenant Create(string identifier, string name) => new()
    {
        Id = TenantId.New(),
        Identifier = NormalizeIdentifier(identifier),
        Name = Guard.NotEmpty(name, NameMaxLength, nameof(Name)),
        IsActive = true,
    };

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static string NormalizeIdentifier(string identifier)
    {
        var normalized = Guard.NotEmpty(identifier, IdentifierMaxLength, nameof(Identifier)).ToLowerInvariant();

        return IdentifierPattern().IsMatch(normalized)
            ? normalized
            : throw new DomainException(
                $"{nameof(Identifier)} may only contain lowercase letters, digits and inner hyphens.");
    }

    [GeneratedRegex("^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$")]
    private static partial Regex IdentifierPattern();
}
