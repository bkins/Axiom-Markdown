namespace Axiom.Core;

public sealed record WorkspaceWorkStreams(int          Version
                                        , Guid         GeneralId
                                        , Guid         ActiveId
                                        , WorkStream[] Streams)
{
    public WorkStream Active => Streams.Single(stream => stream.Id == ActiveId);

    public WorkspaceWorkStreams Replace(WorkStream updated)
    {
        return this with { Streams = Streams.Select(stream => stream.Id == updated.Id ? updated : stream).ToArray() };
    }

    public static WorkspaceWorkStreams Create(string[] references, string? selectedReference)
    {
        var general = new WorkStream(Guid.NewGuid(), "General", references, selectedReference);
        return new WorkspaceWorkStreams(1, general.Id, general.Id, [general]);
    }

    public void Validate()
    {
        if (Version != 1 || Streams is null || Streams.Length == 0
            || Streams.Any(stream => stream is null || stream.Id == Guid.Empty || string.IsNullOrWhiteSpace(stream.Name)
                                     || stream.References is null || stream.References.Any(string.IsNullOrWhiteSpace))
            || Streams.Select(stream => stream.Id).Distinct().Count() != Streams.Length
            || Streams.Select(stream => stream.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Streams.Length
            || !Streams.Any(stream => stream.Id == ActiveId)
            || !Streams.Any(stream => stream.Id == GeneralId && stream.Name == "General"))
        {
            throw new InvalidDataException("Saved work-stream arrangements could not be read. The stored data was retained.");
        }
    }
}
