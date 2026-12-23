using System.ComponentModel;
using AITools;
using Microsoft.Agents.AI;

namespace ClassSkills;

internal class MaintenanceSkill : AgentClassSkill<MaintenanceSkill>
{
  public override AgentSkillFrontmatter Frontmatter { get; } = new(
    "maintenance-inspection",
    "Check Robby's simulated battery health or tire pressure on request.");

  protected override string Instructions => """
    Read references/inspection-checklist.md. For each requested check, run its script once with no arguments.
    Report each reading as simulated, with its unit. Mark missing readings as unavailable.
    Do not diagnose, repair, or declare Robby safe to drive.
    """;

  [AgentSkillResource("references/inspection-checklist.md")]
  [Description("Maps Robby's supported checks to scripts and reporting units.")]
  public static string InspectionChecklist => $"""
    # Robby's inspection checklist
    Checklist generated at (UTC): {DateTimeOffset.UtcNow:O}. This is not a measurement time.

    | Requested check | Script | Reporting unit |
    | --- | --- | --- |
    | Battery health | `CheckBatteryHealth` | Percent (%) |
    | Tire pressure | `CheckTirePressure` | PSI |

    Battery health and remaining battery charge are different readings.
    """;

  [AgentSkillScript("CheckBatteryHealth")]
  [Description("Return one simulated battery-health reading as a percentage. Does not measure charge level.")]
  private static Task<string> CheckBatteryHealthAsync()
  {
    return MaintenanceTools.CheckBatteryHealthAsync();
  }

  [AgentSkillScript("CheckTirePressure")]
  [Description("Return one simulated tire-pressure reading in PSI.")]
  private static Task<string> CheckTirePressureAsync()
  {
    return MaintenanceTools.CheckTirePressureAsync();
  }
}
