using EquipmentControl.Alarms;
using EquipmentControl.Recipes;
using EquipmentControl.States;
using Serilog;

// 机台控制模拟器：跑一遍典型流程，所有状态变化、拒绝的操作、报警都写进 logs/ 下的日志文件。
// 阶段 4 定位缺陷时，用这里的日志配合断点分析。

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}")
    .WriteTo.File("logs/equipment-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();

var alarms = new AlarmManager();
var machine = new EquipmentStateMachine(new RecipeValidator(), alarms);

machine.StateChanged += (from, to, trigger) => Log.Information("状态 {From} --{Trigger}--> {To}", from, trigger, to);
machine.TransitionRejected += (state, trigger, reason) => Log.Warning("拒绝 {Trigger}（当前 {State}）：{Reason}", trigger, state, reason);
alarms.AlarmRaised += alarm => Log.Write(alarm.Severity switch
{
    AlarmSeverity.Warning => Serilog.Events.LogEventLevel.Warning,
    AlarmSeverity.Error => Serilog.Events.LogEventLevel.Error,
    _ => Serilog.Events.LogEventLevel.Fatal
}, "报警 {Alarm}", alarm);

void Try(string step, Action action)
{
    Log.Debug("--- {Step}", step);
    try { action(); }
    catch (InvalidStateTransitionException) { /* 已由 TransitionRejected 记录 */ }
}

try
{
    var recipe = new Recipe("ETCH_01", Temperature: 200, Pressure: 100, GasFlow: 50, RfPower: 300, ProcessTime: 60, StepCount: 3);
    var badRecipe = recipe with { Name = "BAD", Temperature = 450 };

    // 场景 1：正常加工
    Try("上电", machine.PowerOn);
    Try("加载非法配方", () => machine.LoadRecipe(badRecipe));
    Try("加载配方", () => machine.LoadRecipe(recipe));
    Try("开始加工", machine.Start);
    Try("加工 30 秒", () => machine.Tick(30));
    Try("暂停", machine.Pause);
    Try("恢复", machine.Resume);
    Try("加工 30 秒（自动完成）", () => machine.Tick(30));

    // 场景 2：加工中开门 → Critical 报警 → 清除后复位
    Try("再次加载配方", () => machine.LoadRecipe(recipe));
    Try("开始加工", machine.Start);
    Try("加工中开门", () => machine.SetDoor(false));
    Try("报警未清除时复位", machine.Reset);
    alarms.Acknowledge(AlarmCode.DoorOpenDuringProcess);
    alarms.Clear(AlarmCode.DoorOpenDuringProcess);
    machine.SetDoor(true);
    Try("清除报警后复位", machine.Reset);

    // 场景 3：温度监测
    Try("温度偏高", () => alarms.CheckTemperature(actual: 207, setpoint: 200));
    Try("超温", () => alarms.CheckTemperature(actual: 215, setpoint: 200));

    Log.Information("结束：状态 {State}，活动报警 {Count} 条", machine.State, alarms.ActiveAlarms.Count);
}
finally
{
    Log.CloseAndFlush();
}
