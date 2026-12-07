using EquipmentControl.States;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.File("logs/equipment-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("机台控制模拟器启动，初始状态 {State}", EquipmentState.Offline);
    // 阶段 1 完成后，在这里串起完整流程：PowerOn → LoadRecipe → Start → Complete
}
finally
{
    Log.CloseAndFlush();
}
