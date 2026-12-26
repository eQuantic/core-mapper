using eQuantic.Mapper.Attributes;
using eQuantic.Mapper.Tests.Models;

namespace eQuantic.Mapper.Tests.Mappers;

[Mapper(typeof(Label), typeof(InternalLabel))]
internal partial class InternalLabelMapper : IMapper;

internal static partial class Labels
{
    [Mapper(typeof(Label), typeof(NestedLabel))]
    private partial class LabelMapper : IMapper;
}

[Mapper(typeof(Label), typeof(GenericLabel))]
internal partial class GenericLabelMapper<TSuffix> : IMapper where TSuffix : new()
{
    partial void AfterConstructor() => OnAfterMap += (_, args) => args.Destination!.Text += new TSuffix();
}

internal static partial class Labels<TKey>
{
    [Mapper(typeof(Label), typeof(GenericLabel))]
    public partial class LabelMapper : IMapper;
}
