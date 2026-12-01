using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace FileSkills;

internal static class ToolLoggingMiddleware
{
  public static async ValueTask<object?> LogToolCallAsync(
    AIAgent _,
    FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
    CancellationToken cancellationToken)
  {
    Console.WriteLine($"[TOOL] {context.Function.Name} {JsonSerializer.Serialize(context.Arguments)}");
    var result = await next(context, cancellationToken);
    Console.WriteLine(result?.ToString() is string text && text.StartsWith("Error:", StringComparison.Ordinal)
      ? $"[RESULT] {text}"
      : $"[RESULT] {context.Function.Name} returned its content.");
    return result;
  }
}
