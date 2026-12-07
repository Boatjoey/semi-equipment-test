namespace EquipmentControl.Alarms;

public sealed class Alarm
{
    internal Alarm(AlarmCode code, AlarmSeverity severity, string message)
    {
        Code = code;
        Severity = severity;
        Message = message;
        OccurrenceCount = 1;
    }

    public AlarmCode Code { get; }
    public AlarmSeverity Severity { get; }
    public string Message { get; internal set; }
    public bool Acknowledged { get; internal set; }

    /// <summary>同一报警在清除前重复触发的次数。</summary>
    public int OccurrenceCount { get; internal set; }

    public override string ToString() => $"[{Severity}] {Code} x{OccurrenceCount}: {Message}";
}
