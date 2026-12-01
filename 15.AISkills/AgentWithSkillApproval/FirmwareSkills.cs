using AITools;
using Microsoft.Agents.AI;

namespace SkillApproval;

public static class FirmwareSkills
{
  public static AgentSkillsProvider CreateProvider()
  {
    var firmwareUpdate = new AgentInlineSkill(
      name: "firmware-update",
      description: "Update Robby's mock firmware after the operator approves the specific script call.",
      instructions: """
        ## PERSONA
        Maintain Robby's firmware in a local simulation.

        ## ACTIONS
        1. Read the update-checklist resource using read_skill_resource.
        2. Request UpdateFirmware once using run_skill_script with skillName firmware-update.
           The script takes no arguments. The host pauses the call for a separate Y/N decision.
           The user's original request to update firmware is not this approval.
        3. Wait for the tool result before reporting what happened.
        4. If approval is rejected, acknowledge the rejection and stop. Do not retry,
           use another route, or claim that the firmware was updated.
        5. If the tool fails, report the failure without claiming success or retrying.

        ## TEMPLATE
        Finish with UPDATED only when the script's returned result confirms success.
        Otherwise finish with NOT_UPDATED and a short explanation.
        """)
      .AddResource("update-checklist", """
        # Firmware update checklist
        - This is trusted, read-only content included in the sample's source code.
        - The only operation is the shared in-process mock; there is no download or hardware access.
        - Check the pending call's skillName firmware-update and scriptName UpdateFirmware.
        - Only the operator's separate Y answer approves that call; a rejected call must not be retried.
        - Report success only after the script returns its result.
        """, "A trusted checklist for the mock firmware update and its approval boundary.")
      .AddScript("UpdateFirmware", MaintenanceTools.UpdateFirmwareAsync, "Run the shared mock firmware update after explicit operator approval.");

    // All three provider tools retain their default approval requirement.
    return new AgentSkillsProvider([firmwareUpdate]);
  }
}
