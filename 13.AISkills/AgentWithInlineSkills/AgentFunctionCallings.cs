using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Middleware;

public static class AgentFunctionCallings
{
  public static ValueTask<object?> AuditAgentFunctionCalls(
    AIAgent _,
    FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
    CancellationToken cancellationToken)
  {
    Console.WriteLine($"[TOOL] {context.Function.Name} {JsonSerializer.Serialize(context.Arguments)}");
    return next(context, cancellationToken);
  }

  public static async ValueTask<object?> AuditAgentSkillLoadCalls(
    AIAgent _,
    FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
    CancellationToken cancellationToken)
  {
    var result = await next(context, cancellationToken);
    if (context.Function.Name == AgentSkillsProvider.LoadSkillToolName && result?.ToString() is string text)
    {
      if (text.StartsWith("Error:", StringComparison.Ordinal))
        Console.Error.WriteLine($"[SKILL LOAD FAILED] {text}");
      else
        Console.WriteLine($"[SKILL LOADED] {context.Arguments["skillName"]}");
    }
    return result;
  }
}