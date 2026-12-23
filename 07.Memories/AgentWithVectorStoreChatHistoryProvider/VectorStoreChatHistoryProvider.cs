using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using System.Text.Json;

namespace Providers;

public class VectorStoreChatHistoryProvider(
  VectorStoreCollection<string, ChatHistoryItem> history,
  IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
  int topResults) : ChatHistoryProvider
{
  private const string SessionKey = nameof(VectorStoreChatHistoryProvider);

  protected override async ValueTask<IEnumerable<ChatMessage>> ProvideChatHistoryAsync(
    InvokingContext context, CancellationToken ct = default)
  {
    var sessionId = context.Session?.StateBag.GetValue<string>(SessionKey);
    if (sessionId is null)
    {
      return [];
    }

    var question = string.Join("\n", context.RequestMessages.Select(message => message.Text));
    var queryVector = await embeddingGenerator.GenerateVectorAsync(question, cancellationToken: ct);
    var matches = await history.SearchAsync(queryVector, topResults,
      new() { Filter = turn => turn.SessionId == sessionId }, ct)
      .ToListAsync(ct);

    // Select by similarity, then replay the selected turns in conversation order.
    var messages = new List<ChatMessage>();
    foreach (var match in matches.OrderBy(match => match.Record.Timestamp))
    {
      var turn = JsonSerializer.Deserialize<ChatMessage[]>(match.Record.SerializedMessages)
        ?? throw new JsonException("The stored conversation turn is missing.");
      Console.WriteLine($"RECALLED (score: {match.Score:F3}): {turn[0].Text}");
      messages.AddRange(turn);
    }

    return messages;
  }

  protected override async ValueTask StoreChatHistoryAsync(
    InvokedContext context, CancellationToken ct = default)
  {
    if (context.Session is null || context.ResponseMessages is null)
    {
      return;
    }

    var sessionId = context.Session.StateBag.GetValue<string>(SessionKey);
    if (sessionId is null)
    {
      sessionId = Guid.NewGuid().ToString();
      context.Session.StateBag.SetValue(SessionKey, sessionId);
    }

    var turn = context.RequestMessages.Concat(context.ResponseMessages).ToArray();
    var text = string.Join("\n", turn.Select(message => message.Text));
    await history.UpsertAsync(new ChatHistoryItem
    {
      Key = Guid.NewGuid().ToString(),
      SessionId = sessionId,
      Timestamp = DateTimeOffset.UtcNow,
      SerializedMessages = JsonSerializer.Serialize(turn),
      Embedding = await embeddingGenerator.GenerateVectorAsync(text, cancellationToken: ct)
    }, ct);
  }
}
