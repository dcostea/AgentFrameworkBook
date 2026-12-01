using Microsoft.Agents.AI;

namespace FileSkills;

public static class MaintenanceReportSkills
{
  public static AgentSkillsProvider CreateProvider() => new(
    Path.Combine(AppContext.BaseDirectory, "skills"),
    options: new AgentSkillsProviderOptions
    {
      // Only the trusted local instructions and references are approved here.
      DisableLoadSkillApproval = true,
      DisableReadSkillResourceApproval = true
    });
}
