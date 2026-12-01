using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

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
    if (context.Function.Name is not AgentSkillsProvider.LoadSkillToolName
      and not AgentSkillsProvider.ReadSkillResourceToolName)
    {
      Console.WriteLine($"[RESULT] {result}");
    }
    return result;
  }
}
