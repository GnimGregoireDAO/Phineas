namespace Phineas.Application.Messaging;

public sealed record MarkAsReadInput(
    long LastReadSequence
);
