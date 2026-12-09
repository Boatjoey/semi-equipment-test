using EquipmentControl.Alarms;
using EquipmentControl.Recipes;

namespace EquipmentControl.States;

/// <summary>
/// 机台状态机。合法迁移见 Transitions 表，守卫条件在各方法中检查。
/// 非法迁移抛出 InvalidStateTransitionException，并发出 TransitionRejected 事件。
/// </summary>
public sealed class EquipmentStateMachine
{
    private static readonly Dictionary<(EquipmentState From, Trigger Trigger), EquipmentState> Transitions = new()
    {
        [(EquipmentState.Offline, Trigger.PowerOn)] = EquipmentState.Idle,
        [(EquipmentState.Idle, Trigger.LoadRecipe)] = EquipmentState.Ready,
        [(EquipmentState.Ready, Trigger.Start)] = EquipmentState.Processing,
        [(EquipmentState.Processing, Trigger.Pause)] = EquipmentState.Paused,
        [(EquipmentState.Paused, Trigger.Resume)] = EquipmentState.Processing,
        [(EquipmentState.Processing, Trigger.Complete)] = EquipmentState.Idle,
        [(EquipmentState.Processing, Trigger.Abort)] = EquipmentState.Idle,
        [(EquipmentState.Alarm, Trigger.Reset)] = EquipmentState.Idle,
        [(EquipmentState.Idle, Trigger.EnterMaintenance)] = EquipmentState.Maintenance,
        [(EquipmentState.Maintenance, Trigger.ExitMaintenance)] = EquipmentState.Idle,
    };

    private readonly RecipeValidator _validator;
    private readonly AlarmManager _alarms;
    private bool _timerRunning;

    public EquipmentStateMachine(RecipeValidator validator, AlarmManager alarms)
    {
        _validator = validator;
        _alarms = alarms;
        _alarms.AlarmRaised += OnAlarmRaised;
    }

    public EquipmentState State { get; private set; } = EquipmentState.Offline;
    public Recipe? CurrentRecipe { get; private set; }
    public bool DoorClosed { get; private set; } = true;

    /// <summary>当前批次已加工的秒数（由 Tick 推进）。</summary>
    public int ElapsedSeconds { get; private set; }

    public bool IsTimerRunning => _timerRunning;

    public event Action<EquipmentState, EquipmentState, Trigger>? StateChanged;
    public event Action<EquipmentState, Trigger, string>? TransitionRejected;

    public void PowerOn() => Move(Trigger.PowerOn);

    public void LoadRecipe(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        EnsureAllowed(Trigger.LoadRecipe);

        var result = _validator.Validate(recipe);
        if (!result.IsValid)
            Reject(Trigger.LoadRecipe, $"配方校验未通过：{result}");

        CurrentRecipe = recipe;
        Move(Trigger.LoadRecipe);
    }

    public void Start()
    {
        EnsureAllowed(Trigger.Start);
        if (!DoorClosed) Reject(Trigger.Start, "腔门未关闭（互锁）");

        ElapsedSeconds = 0;
        Move(Trigger.Start);
        _timerRunning = true;
    }

    public void Pause()
    {
        Move(Trigger.Pause);
        _timerRunning = false;
    }

    public void Resume()
    {
        EnsureAllowed(Trigger.Resume);
        if (!DoorClosed) Reject(Trigger.Resume, "腔门未关闭（互锁）");
        Move(Trigger.Resume);
        _timerRunning = true;
    }

    public void Complete()
    {
        Move(Trigger.Complete);
        _timerRunning = false;
        CurrentRecipe = null;
    }

    public void Abort()
    {
        Move(Trigger.Abort);
        _timerRunning = false;
        CurrentRecipe = null;
    }

    public void Reset()
    {
        EnsureAllowed(Trigger.Reset);
        if (_alarms.HasActiveCritical) Reject(Trigger.Reset, "仍有未清除的 Critical 报警");
        Move(Trigger.Reset);
    }

    public void EnterMaintenance() => Move(Trigger.EnterMaintenance);

    public void ExitMaintenance() => Move(Trigger.ExitMaintenance);

    /// <summary>开关腔门。加工中开门会触发 Critical 报警。</summary>
    public void SetDoor(bool closed)
    {
        DoorClosed = closed;
        if (!closed && State == EquipmentState.Processing)
            _alarms.Raise(AlarmCode.DoorOpenDuringProcess, "加工中腔门被打开");
    }

    /// <summary>推进加工计时。达到配方工艺时间时自动完成。</summary>
    public void Tick(int seconds)
    {
        if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (!_timerRunning) return;

        ElapsedSeconds += seconds;
        if (State == EquipmentState.Processing && CurrentRecipe is not null
            && ElapsedSeconds >= CurrentRecipe.ProcessTime)
        {
            Complete();
        }
    }

    public bool CanFire(Trigger trigger) => Transitions.ContainsKey((State, trigger));

    private void OnAlarmRaised(Alarm alarm)
    {
        if (alarm.Severity != AlarmSeverity.Critical) return;
        if (State is EquipmentState.Offline or EquipmentState.Alarm) return;

        var from = State;
        State = EquipmentState.Alarm;
        _timerRunning = false;
        StateChanged?.Invoke(from, State, Trigger.CriticalAlarm);
    }

    private void EnsureAllowed(Trigger trigger)
    {
        if (!CanFire(trigger)) Reject(trigger, "不是合法迁移");
    }

    private void Move(Trigger trigger)
    {
        EnsureAllowed(trigger);
        var from = State;
        State = Transitions[(from, trigger)];
        StateChanged?.Invoke(from, State, trigger);
    }

    private void Reject(Trigger trigger, string reason)
    {
        TransitionRejected?.Invoke(State, trigger, reason);
        throw new InvalidStateTransitionException(State, trigger, reason);
    }
}
