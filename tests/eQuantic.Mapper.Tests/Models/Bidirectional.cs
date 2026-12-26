using System.Diagnostics.CodeAnalysis;

namespace eQuantic.Mapper.Tests.Models;

[ExcludeFromCodeCoverage]
public class Invoice
{
    public string? Number { get; set; }
}

[ExcludeFromCodeCoverage]
public class InvoiceDto
{
    public string? Number { get; set; }
}
