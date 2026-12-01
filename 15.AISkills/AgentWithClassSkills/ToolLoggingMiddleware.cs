using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace ClassSkills;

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
    var text = result?.ToString();
    if (context.Function.Name != AgentSkillsProvider.LoadSkillToolName
      || text?.StartsWith("Error:", StringComparison.Ordinal) == true)
    {
      Console.WriteLine($"[RESULT] {text}");
    }
    return result;
  }
}
