using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SkillApproval;

internal sealed class ToolLoggingMiddleware
{
  public int CompletedFirmwareUpdates { get; private set; }

  public async ValueTask<object?> LogToolCallAsync(
    AIAgent _,
    FunctionInvocationContext context,
    Func<FunctionInvocationContext, CancellationToken, ValueTask<object?>> next,
    CancellationToken cancellationToken)
  {
    Console.WriteLine($"[TOOL] {context.Function.Name} {JsonSerializer.Serialize(context.Arguments)}");
    var result = await next(context, cancellationToken);

    if (context.Function.Name == AgentSkillsProvider.RunSkillScriptToolName)
    {
      Console.WriteLine($"[SCRIPT RESULT] {result}");
      // Provider lookup errors also return strings; count only the shared mock's successful return.
      if (result?.ToString() == "Firmware has been updated to the latest version.")
      {
        CompletedFirmwareUpdates++;
        Console.WriteLine($"[EXECUTED] Completed firmware updates: {CompletedFirmwareUpdates}");
      }
    }
    else if (result?.ToString()?.StartsWith("Error:", StringComparison.Ordinal) == true)
    {
      Console.WriteLine($"[TOOL ERROR] {result}");
    }

    return result;
  }
}
