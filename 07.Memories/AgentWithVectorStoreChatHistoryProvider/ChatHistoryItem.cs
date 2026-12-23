using Microsoft.Extensions.VectorData;

namespace Providers;

public class ChatHistoryItem
{
  [VectorStoreKey]
  public required string Key { get; set; }

  [VectorStoreData]
  public required string SessionId { get; set; }

  [VectorStoreData]
  public required DateTimeOffset Timestamp { get; set; }

  [VectorStoreData]
  public required string SerializedMessages { get; set; }

  [VectorStoreVector(1536)]
  public required ReadOnlyMemory<float> Embedding { get; set; }
}