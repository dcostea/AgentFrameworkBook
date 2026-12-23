namespace AgentWithVectorRagAndChunking;

public sealed record Document
{
  public required string Id { get; init; }
  public required string Component { get; init; }
  public required string Title { get; init; }
  public required string Text { get; init; }
}
