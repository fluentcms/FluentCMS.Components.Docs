using System.Diagnostics.CodeAnalysis;

namespace Docs.Client.Content;

public sealed record ComponentExample(string Id, string Title, string Description, string FileName, string Source,
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
    [property: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type ComponentType,
    IReadOnlyList<string> LinkedParameters)
{
    public bool InRow { get; init; }
}
