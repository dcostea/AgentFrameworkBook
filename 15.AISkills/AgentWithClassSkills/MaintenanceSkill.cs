using AITools;
using Microsoft.Agents.AI;

namespace ClassSkills;

public sealed class MaintenanceSkill : AgentClassSkill<MaintenanceSkill>
{
  public override AgentSkillFrontmatter Frontmatter { get; } = new(
    "maintenance-inspection",
    "Check Robby's simulated battery health or tire pressure on request.");

  protected override string Instructions => """
    Read references/inspection-checklist.md. For each requested check, run its script once with no arguments.
    Report each reading as simulated, with its unit. Mark missing readings as unavailable.
    Do not diagnose, repair, or declare Robby safe to drive.
    """;

  public override IReadOnlyList<AgentSkillResource> Resources { get; }
  public override IReadOnlyList<AgentSkillScript> Scripts { get; }

  public MaintenanceSkill()
  {
    Resources =
    [
      CreateResource("references/inspection-checklist.md", GetInspectionChecklist,
        "Maps Robby's supported checks to scripts and reporting units.")
    ];
    Scripts =
    [
      CreateScript("CheckBatteryHealth", MaintenanceTools.CheckBatteryHealthAsync,
        "Return one simulated battery-health reading as a percentage. Does not measure charge level."),
      CreateScript("CheckTirePressure", MaintenanceTools.CheckTirePressureAsync,
        "Return one simulated tire-pressure reading in PSI.")
    ];
  }

  private static string GetInspectionChecklist() => $"""
    # Robby's inspection checklist
    Checklist generated at (UTC): {DateTimeOffset.UtcNow:O}. This is not a measurement time.

    | Requested check | Script | Reporting unit |
    | --- | --- | --- |
    | Battery health | `CheckBatteryHealth` | Percent (%) |
    | Tire pressure | `CheckTirePressure` | PSI |

    Battery health and remaining battery charge are different readings.
    """;
}
