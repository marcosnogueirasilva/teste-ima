using System.Diagnostics.CodeAnalysis;

namespace InvoicePaidWrk.Service.Configurations;

[ExcludeFromCodeCoverage]
public sealed class DatabaseOptions
{
    public string? TnsAdmin { get; set; }

    public int LookbackHours { get; set; } = 12;

    public Dictionary<string, string> ConnectionStrings { get; set; } = [];
}

public sealed record OraDatabase(string Name, string ConnectionString);
