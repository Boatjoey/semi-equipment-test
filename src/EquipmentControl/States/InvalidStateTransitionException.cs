namespace EquipmentControl.States;

public sealed class InvalidStateTransitionException : InvalidOperationException
{
    public InvalidStateTransitionException(EquipmentState from, Trigger trigger, string reason)
        : base($"状态 {from} 下不允许 {trigger}：{reason}")
    {
        From = from;
        Trigger = trigger;
        Reason = reason;
    }

    public EquipmentState From { get; }
    public Trigger Trigger { get; }
    public string Reason { get; }
}
