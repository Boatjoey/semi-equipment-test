using EquipmentControl.Alarms;
using EquipmentControl.Recipes;
using EquipmentControl.States;
using EquipmentControl.Tests.TestData;

namespace EquipmentControl.Tests;

/// <summary>
/// 状态机：合法迁移 TC-STM-L01–L16，守卫条件 G01–G08，
/// 非法迁移 I01–I60，1-switch 路径 P01–P06。
/// </summary>
[TestFixture]
public class EquipmentStateMachineTests : MachineFixture
{
    // ---------- 合法迁移（0-switch） ----------

    [Test]
    public void L01_Offline_PowerOn_GoesIdle()
    {
        Machine.PowerOn();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Changes, Is.EqualTo(new[] { (EquipmentState.Offline, EquipmentState.Idle, Trigger.PowerOn) }));
    }

    [Test]
    public void L02_Idle_LoadValidRecipe_GoesReady()
    {
        ArriveAt(EquipmentState.Idle);
        var recipe = ValidRecipe();

        Machine.LoadRecipe(recipe);

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Ready));
        Assert.That(Machine.CurrentRecipe, Is.EqualTo(recipe));
    }

    [Test]
    public void L03_Ready_Start_GoesProcessingAndStartsTimer()
    {
        ArriveAt(EquipmentState.Ready);

        Machine.Start();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
        Assert.That(Machine.IsTimerRunning, Is.True);
        Assert.That(Machine.ElapsedSeconds, Is.EqualTo(0));
    }

    [Test]
    public void L04_Processing_Pause_GoesPausedAndStopsTimer()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Pause();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Paused));
        Assert.That(Machine.IsTimerRunning, Is.False);
    }

    [Test]
    public void L05_Paused_Resume_GoesProcessingAndRestartsTimer()
    {
        ArriveAt(EquipmentState.Paused);

        Machine.Resume();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
        Assert.That(Machine.IsTimerRunning, Is.True);
    }

    [Test]
    public void L06_Processing_Complete_GoesIdleAndClearsRecipe()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Complete();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Machine.CurrentRecipe, Is.Null);
    }

    [Test]
    public void L07_Processing_Abort_GoesIdleAndClearsRecipe()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Abort();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Machine.CurrentRecipe, Is.Null);
    }

    [Test]
    public void L08_Processing_TickToProcessTime_CompletesAutomatically()
    {
        ArriveAt(EquipmentState.Processing);   // 配方工艺时间 60 s

        Machine.Tick(60);

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.CurrentRecipe, Is.Null);
    }

    [Test]
    public void L09_Idle_EnterMaintenance_GoesMaintenance()
    {
        ArriveAt(EquipmentState.Idle);

        Machine.EnterMaintenance();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Maintenance));
    }

    [Test]
    public void L10_Maintenance_ExitMaintenance_GoesIdle()
    {
        ArriveAt(EquipmentState.Maintenance);

        Machine.ExitMaintenance();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    [Test]
    public void L11_Alarm_ResetAfterCriticalCleared_GoesIdle()
    {
        ArriveAt(EquipmentState.Alarm);
        AcknowledgeAndClear(AlarmCode.OverTemperature);

        Machine.Reset();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    private static IEnumerable<TestCaseData> StatesThatEnterAlarm()
    {
        yield return new TestCaseData(EquipmentState.Idle).SetName("TC-STM-L12 Idle + Critical 报警 → Alarm");
        yield return new TestCaseData(EquipmentState.Ready).SetName("TC-STM-L13 Ready + Critical 报警 → Alarm");
        yield return new TestCaseData(EquipmentState.Processing).SetName("TC-STM-L14 Processing + Critical 报警 → Alarm 且计时器停止");
        yield return new TestCaseData(EquipmentState.Paused).SetName("TC-STM-L15 Paused + Critical 报警 → Alarm");
        yield return new TestCaseData(EquipmentState.Maintenance).SetName("TC-STM-L16 Maintenance + Critical 报警 → Alarm");
    }

    [TestCaseSource(nameof(StatesThatEnterAlarm))]
    public void CriticalAlarm_FromAnyActiveState_GoesAlarm(EquipmentState from)
    {
        ArriveAt(from);

        Alarms.Raise(AlarmCode.OverTemperature, "测试");

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Changes, Is.EqualTo(new[] { (from, EquipmentState.Alarm, Trigger.CriticalAlarm) }));
    }

    // ---------- 守卫条件 ----------

    [Test]
    public void G01_Idle_LoadInvalidRecipe_RejectedAndRecipeNotSet()
    {
        ArriveAt(EquipmentState.Idle);
        var invalid = RecipeBuilder.Valid().WithTemperature(450).Build();

        Assert.Throws<InvalidStateTransitionException>(() => Machine.LoadRecipe(invalid));

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.CurrentRecipe, Is.Null);
        Assert.That(Rejections, Is.EqualTo(new[] { (EquipmentState.Idle, Trigger.LoadRecipe) }));
    }

    [Test]
    public void G02_Ready_StartWithDoorOpen_Rejected()
    {
        ArriveAt(EquipmentState.Ready);
        Machine.SetDoor(false);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.Start());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Ready));
    }

    [Test]
    public void G03_Paused_ResumeWithDoorOpen_Rejected()
    {
        ArriveAt(EquipmentState.Paused);
        Machine.SetDoor(false);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.Resume());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Paused));
    }

    [Test]
    public void G04_Alarm_ResetWithActiveCritical_Rejected()
    {
        ArriveAt(EquipmentState.Alarm);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.Reset());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
    }

    [Test]
    public void G05_Alarm_ResetWithAcknowledgedButUnclearedCritical_Rejected()
    {
        ArriveAt(EquipmentState.Alarm);
        Alarms.Acknowledge(AlarmCode.OverTemperature);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.Reset());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
    }

    [Test]
    public void G06_Alarm_ResetWithOnlyErrorAlarm_GoesIdle()
    {
        ArriveAt(EquipmentState.Alarm);
        AcknowledgeAndClear(AlarmCode.OverTemperature);
        Alarms.Raise(AlarmCode.PressureAbnormal, "测试：Error 级报警");

        Machine.Reset();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    [Test]
    public void G07_Offline_CriticalAlarm_StaysOffline()
    {
        Alarms.Raise(AlarmCode.OverTemperature, "测试");

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Offline));
        Assert.That(Changes, Is.Empty);
    }

    [Test]
    public void G08_Alarm_AnotherCriticalAlarm_StaysAlarmWithoutNewTransition()
    {
        ArriveAt(EquipmentState.Alarm);

        Alarms.Raise(AlarmCode.DoorOpenDuringProcess, "测试");

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.That(Changes, Is.Empty);
    }

    // ---------- 覆盖率分析后补充 ----------

    [Test]
    public void G09_TickWithNonPositiveSeconds_Throws()
    {
        ArriveAt(EquipmentState.Processing);

        Assert.Throws<ArgumentOutOfRangeException>(() => Machine.Tick(0));
    }

    [Test]
    public void G10_NoEventSubscribers_TransitionsAndRejectionsStillWork()
    {
        var alarms = new AlarmManager();
        var machine = new EquipmentStateMachine(new RecipeValidator(), alarms);   // 不订阅任何事件
        machine.PowerOn();

        alarms.Raise(AlarmCode.OverTemperature, "测试");

        Assert.That(machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.Throws<InvalidStateTransitionException>(() => machine.Start());
    }

    // ---------- 非法迁移矩阵 ----------

    private static readonly HashSet<(EquipmentState, Trigger)> LegalOrGuarded = new()
    {
        (EquipmentState.Offline, Trigger.PowerOn),
        (EquipmentState.Idle, Trigger.LoadRecipe),
        (EquipmentState.Idle, Trigger.EnterMaintenance),
        (EquipmentState.Ready, Trigger.Start),
        (EquipmentState.Processing, Trigger.Pause),
        (EquipmentState.Processing, Trigger.Complete),
        (EquipmentState.Processing, Trigger.Abort),
        (EquipmentState.Paused, Trigger.Resume),
        (EquipmentState.Alarm, Trigger.Reset),          // 合法但有守卫，见 G04–G06
        (EquipmentState.Maintenance, Trigger.ExitMaintenance),
    };

    /// <summary>按“状态行 × 事件列”的行优先顺序生成 60 个非法组合，编号与设计文档一致。</summary>
    private static IEnumerable<TestCaseData> IllegalTransitions()
    {
        var userTriggers = Enum.GetValues<Trigger>().Where(t => t != Trigger.CriticalAlarm).ToArray();
        var id = 1;
        foreach (var state in Enum.GetValues<EquipmentState>())
        {
            foreach (var trigger in userTriggers)
            {
                if (LegalOrGuarded.Contains((state, trigger))) continue;
                yield return new TestCaseData(state, trigger)
                    .SetName($"TC-STM-I{id++:00} {state} × {trigger} → 拒绝");
            }
        }
    }

    [TestCaseSource(nameof(IllegalTransitions))]
    public void IllegalTransition_IsRejected_StateUnchanged(EquipmentState state, Trigger trigger)
    {
        ArriveAt(state);
        var recipeBefore = Machine.CurrentRecipe;

        var ex = Assert.Throws<InvalidStateTransitionException>(() => Fire(trigger));

        Assert.That(ex!.From, Is.EqualTo(state));
        Assert.That(ex.Trigger, Is.EqualTo(trigger));
        Assert.That(string.IsNullOrWhiteSpace(ex.Reason), Is.False);
        Assert.That(Machine.State, Is.EqualTo(state));
        Assert.That(Machine.CurrentRecipe, Is.EqualTo(recipeBefore));
        Assert.That(Rejections, Is.EqualTo(new[] { (state, trigger) }));
    }

    // ---------- 1-switch 路径 ----------

    [Test]
    public void P01_StartPauseResume_TimerDoesNotAdvanceWhilePaused()
    {
        ArriveAt(EquipmentState.Ready);

        Machine.Start();
        Machine.Tick(10);
        Machine.Pause();
        Machine.Tick(10);
        Assert.That(Machine.ElapsedSeconds, Is.EqualTo(10), "暂停期间计时不应增加");
        Machine.Resume();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
    }

    [Test]
    public void P02_AbortThenLoadRecipe_RequiresReloadBeforeStart()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Abort();
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Start());
        Machine.LoadRecipe(ValidRecipe());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Ready));
    }

    [Test]
    public void P03_CompleteThenEnterMaintenance()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Complete();
        Machine.EnterMaintenance();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Maintenance));
    }

    [Test]
    public void P04_CriticalAlarmThenReset_RequiresReloadBeforeStart()
    {
        ArriveAt(EquipmentState.Processing);

        Alarms.Raise(AlarmCode.OverTemperature, "测试");
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        AcknowledgeAndClear(AlarmCode.OverTemperature);
        Machine.Reset();
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Start());
        Machine.LoadRecipe(ValidRecipe());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Ready));
    }

    [Test]
    public void P05_ExitMaintenanceThenLoadRecipe()
    {
        ArriveAt(EquipmentState.Maintenance);

        Machine.ExitMaintenance();
        Machine.LoadRecipe(ValidRecipe());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Ready));
    }

    [Test]
    public void P06_PausedCriticalAlarmThenReset()
    {
        ArriveAt(EquipmentState.Paused);

        Alarms.Raise(AlarmCode.OverTemperature, "测试");
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        AcknowledgeAndClear(AlarmCode.OverTemperature);
        Machine.Reset();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }
}
