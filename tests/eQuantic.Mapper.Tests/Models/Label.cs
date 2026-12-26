namespace eQuantic.Mapper.Tests.Models;

internal class Label
{
    public string Text { get; set; } = string.Empty;
}

internal class InternalLabel : Label;

internal class NestedLabel : Label;

internal class GenericLabel : Label;
