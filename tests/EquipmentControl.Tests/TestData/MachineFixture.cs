using EquipmentControl.Alarms;
using EquipmentControl.Recipes;
using EquipmentControl.States;

namespace EquipmentControl.Tests.TestData;

/// <summary>
/// 状态机测试的公共基类：每个测试新建独立的状态机和报警管理器，
/// 记录 StateChanged / TransitionRejected 事件，并提供“到达某状态”的辅助方法。
/// </summary>
public abstract class MachineFixture
{
    protected AlarmManager Alarms = null!;
    protected EquipmentStateMachine Machine = null!;
    protected List<(EquipmentState From, EquipmentState To, Trigger Trigger)> Changes = null!;
    protected List<(EquipmentState State, Trigger Trigger)> Rejections = null!;

    [SetUp]
    public void CreateMachine()
    {
        Alarms = new AlarmManager();
        Machine = new EquipmentStateMachine(new RecipeValidator(), Alarms);
        Changes = new();
        Rejections = new();
        Machine.StateChanged += (from, to, trigger) => Changes.Add((from, to, trigger));
        Machine.TransitionRejected += (state, trigger, _) => Rejections.Add((state, trigger));
    }

    protected static Recipe ValidRecipe(int processTime = 60) =>
        RecipeBuilder.Valid().WithProcessTime(processTime).Build();

    /// <summary>沿最短合法路径到达指定状态，然后清空事件记录。</summary>
    protected void ArriveAt(EquipmentState target)
    {
        switch (target)
        {
            case EquipmentState.Offline:
                break;
            case EquipmentState.Idle:
                Machine.PowerOn();
                break;
            case EquipmentState.Ready:
                Machine.PowerOn();
                Machine.LoadRecipe(ValidRecipe());
                break;
            case EquipmentState.Processing:
                ArriveAt(EquipmentState.Ready);
                Machine.Start();
                break;
            case EquipmentState.Paused:
                ArriveAt(EquipmentState.Processing);
                Machine.Pause();
                break;
            case EquipmentState.Alarm:
                Machine.PowerOn();
                Alarms.Raise(AlarmCode.OverTemperature, "测试：进入 Alarm");
                break;
            case EquipmentState.Maintenance:
                Machine.PowerOn();
                Machine.EnterMaintenance();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(target), target, null);
        }

        Assert.That(Machine.State, Is.EqualTo(target), "前置条件：未能到达目标状态");
        Changes.Clear();
        Rejections.Clear();
    }

    /// <summary>按事件调用对应的状态机方法。</summary>
    protected void Fire(Trigger trigger)
    {
        switch (trigger)
        {
            case Trigger.PowerOn: Machine.PowerOn(); break;
            case Trigger.LoadRecipe: Machine.LoadRecipe(ValidRecipe()); break;
            case Trigger.Start: Machine.Start(); break;
            case Trigger.Pause: Machine.Pause(); break;
            case Trigger.Resume: Machine.Resume(); break;
            case Trigger.Complete: Machine.Complete(); break;
            case Trigger.Abort: Machine.Abort(); break;
            case Trigger.Reset: Machine.Reset(); break;
            case Trigger.EnterMaintenance: Machine.EnterMaintenance(); break;
            case Trigger.ExitMaintenance: Machine.ExitMaintenance(); break;
            default: throw new ArgumentOutOfRangeException(nameof(trigger), trigger, null);
        }
    }

    /// <summary>确认并清除指定报警。</summary>
    protected void AcknowledgeAndClear(AlarmCode code)
    {
        Assert.That(Alarms.Acknowledge(code), Is.True, $"前置条件：确认 {code} 失败");
        Assert.That(Alarms.Clear(code), Is.True, $"前置条件：清除 {code} 失败");
    }
}
