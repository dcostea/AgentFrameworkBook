using AITools;

namespace ClassSkills;

public sealed class MaintenanceService
{
  public string GetInspectionChecklist() => $"""
    # Robby's inspection checklist
    Generated at: {DateTimeOffset.UtcNow:O}

    - Check battery health and tire pressure only when requested.
    - Report each returned value with its unit: battery health in percent, tire pressure in PSI.
    - Battery health is not the current battery charge level.
    - These checks call the book's shared mocks, not real hardware; values vary between calls.
    - Do not infer that Robby is safe to drive or claim that repairs were performed.
    """;

  // Adapt the existing static tools to a DI service without duplicating their simulations.
  public Task<string> CheckBatteryHealthAsync() => MaintenanceTools.CheckBatteryHealthAsync();

  public Task<string> CheckTirePressureAsync() => MaintenanceTools.CheckTirePressureAsync();
}
