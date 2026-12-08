using AITools;

namespace FileSkills;

internal static class CheckTirePressure
{
  public static Task<string> RunAsync() => MaintenanceTools.CheckTirePressureAsync();
}