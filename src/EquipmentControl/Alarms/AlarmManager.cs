namespace EquipmentControl.Alarms;

/// <summary>管理当前活动的报警：触发、确认、清除，以及温度/压力监测。</summary>
public sealed class AlarmManager
{
    public const double TemperatureWarningMargin = 5;    // °C
    public const double TemperatureCriticalMargin = 10;  // °C
    public const double PressureTolerance = 0.10;        // 10%

    private readonly List<Alarm> _active = new();

    /// <summary>每次触发报警（包括重复触发）时发出。</summary>
    public event Action<Alarm>? AlarmRaised;

    public IReadOnlyList<Alarm> ActiveAlarms => _active;

    public bool HasActiveCritical => _active.Any(a => a.Severity == AlarmSeverity.Critical);

    public static AlarmSeverity SeverityOf(AlarmCode code) => code switch
    {
        AlarmCode.TemperatureDeviation => AlarmSeverity.Warning,
        AlarmCode.PressureAbnormal => AlarmSeverity.Error,
        AlarmCode.OverTemperature => AlarmSeverity.Critical,
        AlarmCode.DoorOpenDuringProcess => AlarmSeverity.Critical,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, null)
    };

    public Alarm Raise(AlarmCode code, string message)
    {
        var existing = _active.FirstOrDefault(a => a.Code == code && !a.Acknowledged && a.OccurrenceCount == 0);
        if (existing is not null)
        {
            existing.OccurrenceCount++;
            existing.Message = message;
            existing.Acknowledged = false;   // 重复触发需要重新确认
            AlarmRaised?.Invoke(existing);
            return existing;
        }

        var alarm = new Alarm(code, SeverityOf(code), message);
        _active.Add(alarm);
        AlarmRaised?.Invoke(alarm);
        return alarm;
    }

    /// <summary>确认报警。报警不存在时返回 false。</summary>
    public bool Acknowledge(AlarmCode code)
    {
        var alarm = _active.FirstOrDefault(a => a.Code == code);
        if (alarm is null) return false;
        alarm.Acknowledged = true;
        return true;
    }

    /// <summary>清除报警。必须先确认才能清除；不存在或未确认时返回 false。</summary>
    public bool Clear(AlarmCode code)
    {
        var alarm = _active.FirstOrDefault(a => a.Code == code);
        if (alarm is null || !alarm.Acknowledged) return false;
        _active.Remove(alarm);
        return true;
    }

    /// <summary>根据实测温度与设定温度判断是否需要报警。返回触发的报警，未触发返回 null。</summary>
    public Alarm? CheckTemperature(double actual, double setpoint)
    {
        var over = actual - setpoint;
        if (over > TemperatureCriticalMargin)
            return Raise(AlarmCode.OverTemperature, $"超温：实测 {actual} °C，设定 {setpoint} °C");
        if (over > TemperatureWarningMargin)
            return Raise(AlarmCode.TemperatureDeviation, $"温度偏高：实测 {actual} °C，设定 {setpoint} °C");
        return null;
    }

    /// <summary>实测压力偏离设定值超过 10% 时触发 PressureAbnormal。</summary>
    public Alarm? CheckPressure(double actual, double setpoint)
    {
        if (Math.Abs(actual - setpoint) > setpoint * PressureTolerance)
            return Raise(AlarmCode.PressureAbnormal, $"压力异常：实测 {actual} Torr，设定 {setpoint} Torr");
        return null;
    }
}
