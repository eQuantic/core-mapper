using eQuantic.Mapper.Attributes;
using eQuantic.Mapper.Enums;
using eQuantic.Mapper.Tests.Models;

namespace eQuantic.Mapper.Tests.Mappers;

[Mapper(typeof(Invoice), typeof(InvoiceDto), MapperDirection.Bidirectional)]
public partial class InvoiceMapper : IMapper
{
}

[Mapper(typeof(Invoice), typeof(InvoiceDto), MapperDirection.Bidirectional)]
public partial class AsyncInvoiceMapper : IAsyncMapper
{
}

[Mapper(typeof(Invoice), typeof(InvoiceDto), typeof(ExampleContext), Direction = MapperDirection.Bidirectional)]
public partial class InvoiceWithContextMapper : IMapper
{
}

[Mapper(typeof(Invoice), typeof(InvoiceDto), typeof(ExampleContext), Direction = MapperDirection.Bidirectional)]
public partial class AsyncInvoiceWithContextMapper : IAsyncMapper
{
}
