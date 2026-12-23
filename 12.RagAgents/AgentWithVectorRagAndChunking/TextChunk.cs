namespace AgentWithVectorRagAndChunking;

public sealed record TextChunk
{
  public required string Id { get; init; }
  public required string Text { get; init; }
}