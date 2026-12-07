namespace EquipmentControl.Alarms;

public enum AlarmCode
{
    /// <summary>温度偏高（实测 > 设定 + 5 °C），Warning。</summary>
    TemperatureDeviation,
    /// <summary>超温（实测 > 设定 + 10 °C），Critical。</summary>
    OverTemperature,
    /// <summary>压力偏离设定值超过 10%，Error。</summary>
    PressureAbnormal,
    /// <summary>加工中腔门被打开，Critical。</summary>
    DoorOpenDuringProcess
}
