using AITools;
using Microsoft.Extensions.AI;

internal static class CodeActTools
{
  public static IEnumerable<AIFunction> Create() =>
  [
    AIFunctionFactory.Create(SensorTools.ReadTemperatureAsync, "read_temperature"),
    AIFunctionFactory.Create(SensorTools.ReadDropletLevelAsync, "read_droplet_level"),
    AIFunctionFactory.Create(FireDetectorTools.SoundAlarmAsync, "sound_alarm"),
    AIFunctionFactory.Create(FireDetectorTools.StartWaterSprinkleAsync, "start_water_sprinkle"),
    // NOTE: unlike ChatOptions.Tools, which sends each tool's full JSON schema (including [Description] on parameters),
    // CodeAct only shows the model `name`: description inside execute_code. Parameter descriptions are not visible,
    // so tools with arguments must name them in the method-level description.
    AIFunctionFactory.Create(RainDetectorTools.StartWipersAsync, new AIFunctionFactoryOptions
    {
      Name = "start_wipers",
      Description = "Start wipers. Argument: dropletLevel, one of None, Low, Medium, High (as returned by read_droplet_level)."
    }),
    AIFunctionFactory.Create(MotorTools.ForwardAsync, new AIFunctionFactoryOptions
    {
      Name = "forward",
      Description = "Move the car forward. Argument: distance in meters (int)."
    }),
    AIFunctionFactory.Create(MotorTools.BackwardAsync, new AIFunctionFactoryOptions
    {
      Name = "backward",
      Description = "Move the car backward. Argument: distance in meters (int)."
    }),
    AIFunctionFactory.Create(MotorTools.TurnLeftAsync, new AIFunctionFactoryOptions
    {
      Name = "turn_left",
      Description = "Turn the car anticlockwise. Argument: angle in degrees (int)."
    }),
    AIFunctionFactory.Create(MotorTools.TurnRightAsync, new AIFunctionFactoryOptions
    {
      Name = "turn_right",
      Description = "Turn the car clockwise. Argument: angle in degrees (int)."
    }),
    AIFunctionFactory.Create(MotorTools.StopAsync, "stop")
  ];
}
