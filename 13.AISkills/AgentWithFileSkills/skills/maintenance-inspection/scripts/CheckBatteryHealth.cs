using AITools;

namespace FileSkills;

internal static class CheckBatteryHealth
{
  public static Task<string> RunAsync() => MaintenanceTools.CheckBatteryHealthAsync();
}