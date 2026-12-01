using Microsoft.Extensions.AI;

internal static class ModelLoggingMiddleware
{
  public static async Task<ChatResponse> LogModelCallAsync(
    IEnumerable<ChatMessage> messages,
    ChatOptions? options,
    IChatClient innerClient,
    CancellationToken cancellationToken)
  {
    Console.WriteLine($"\nMODEL REQUEST (advertised tools: {options?.Tools?.Count ?? 0})");
    var modelResponse = await innerClient.GetResponseAsync(messages, options, cancellationToken);
    var toolCalls = modelResponse.Messages.SelectMany(message => message.Contents)
      .OfType<FunctionCallContent>().Select(call => call.Name).ToList();
    Console.WriteLine(toolCalls.Count > 0
      ? $"MODEL RESPONSE (tool calls: {string.Join(", ", toolCalls)})"
      : $"MODEL RESPONSE: {modelResponse.Text}");
    return modelResponse;
  }
}
