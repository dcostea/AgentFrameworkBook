using Microsoft.Agents.AI;

namespace FileSkills;

internal sealed class MaintenanceSkillsSource(string skillDirectory)
  : DelegatingAgentSkillsSource(new AgentFileSkillsSource(skillDirectory))
{
  private const string Checklist = "references/inspection-checklist.md";

  public override async Task<IList<AgentSkill>> GetSkillsAsync(
    AgentSkillsSourceContext context, CancellationToken cancellationToken = default)
  {
    var skills = await base.GetSkillsAsync(context, cancellationToken);
    var fileSkill = skills.SingleOrDefault(skill => skill.Frontmatter.Name == "maintenance-inspection")
      ?? throw new InvalidOperationException($"Could not find the maintenance-inspection skill in '{skillDirectory}'. Check SKILL.md.");
    var checklist = await fileSkill.GetResourceAsync(Checklist, cancellationToken)
      ?? throw new FileNotFoundException("The maintenance-inspection skill is missing its checklist.",
        Path.Combine(skillDirectory, Checklist.Replace('/', Path.DirectorySeparatorChar)));

    var instructions = await fileSkill.GetContentAsync(cancellationToken);
    var skill = new AgentInlineSkill(fileSkill.Frontmatter, instructions)
      .AddResource(Checklist, (CancellationToken token) => checklist.ReadAsync(cancellationToken: token), checklist.Description)
      .AddScript(nameof(CheckBatteryHealth), CheckBatteryHealth.RunAsync,
        "Return one simulated battery-health reading as a percentage. Does not measure charge level.")
      .AddScript(nameof(CheckTirePressure), CheckTirePressure.RunAsync,
        "Return one simulated tire-pressure reading in PSI.");

    return [skill];
  }
}