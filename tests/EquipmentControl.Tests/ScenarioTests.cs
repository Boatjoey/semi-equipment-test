using EquipmentControl.Alarms;
using EquipmentControl.States;
using EquipmentControl.Tests.TestData;

namespace EquipmentControl.Tests;

/// <summary>跨模块场景：TC-SCN-01–08。</summary>
[TestFixture]
public class ScenarioTests : MachineFixture
{
    [Test]
    public void SCN01_NormalProcess_EndsIdleWithoutAlarms()
    {
        Machine.PowerOn();
        Machine.LoadRecipe(ValidRecipe(processTime: 60));
        Machine.Start();
        Machine.Tick(30);
        Machine.Pause();
        Machine.Resume();
        Machine.Tick(30);

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.CurrentRecipe, Is.Null);
        Assert.That(Alarms.ActiveAlarms, Is.Empty);
    }

    [Test]
    public void SCN02_DoorOpenedDuringProcess_RaisesCriticalAndEntersAlarm()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.SetDoor(false);

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.That(Alarms.ActiveAlarms.Count, Is.EqualTo(1));
        Assert.That(Alarms.ActiveAlarms[0].Code, Is.EqualTo(AlarmCode.DoorOpenDuringProcess));
        Assert.That(Alarms.ActiveAlarms[0].Severity, Is.EqualTo(AlarmSeverity.Critical));
    }

    [Test]
    public void SCN03_AfterDoorAlarm_TimerIsStopped()
    {
        ArriveAt(EquipmentState.Processing);
        Machine.Tick(10);
        Machine.SetDoor(false);

        Machine.Tick(30);

        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Machine.ElapsedSeconds, Is.EqualTo(10));
    }

    [Test]
    public void SCN04_AlarmRecovery_ResetOnlyAfterClear()
    {
        ArriveAt(EquipmentState.Processing);
        Machine.SetDoor(false);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.Reset());
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));

        AcknowledgeAndClear(AlarmCode.DoorOpenDuringProcess);
        Machine.SetDoor(true);
        Machine.Reset();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    [Test]
    public void SCN05_OverTemperatureDuringProcess_EntersAlarmAndStopsTimer()
    {
        ArriveAt(EquipmentState.Processing);

        Alarms.CheckTemperature(actual: 215, setpoint: 200);

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.That(Machine.IsTimerRunning, Is.False);
    }

    [Test]
    public void SCN06_DoorOpenedWhilePaused_NoAlarmButResumeBlocked()
    {
        ArriveAt(EquipmentState.Paused);

        Machine.SetDoor(false);
        Assert.That(Alarms.ActiveAlarms, Is.Empty);
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Resume());

        Machine.SetDoor(true);
        Machine.Resume();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
    }

    [Test]
    public void SCN07_AfterAbort_StartRequiresReload()
    {
        ArriveAt(EquipmentState.Processing);

        Machine.Abort();
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Start());

        Machine.LoadRecipe(ValidRecipe());
        Machine.Start();

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
    }

    [Test]
    public void SCN08_EnterMaintenanceDuringProcess_Rejected()
    {
        ArriveAt(EquipmentState.Processing);

        Assert.Throws<InvalidStateTransitionException>(() => Machine.EnterMaintenance());

        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Processing));
    }

    [Test]
    public void SCN09_MultipleCriticalAlarms_ResetRequiresAllCleared()
    {
        ArriveAt(EquipmentState.Processing);
        Machine.SetDoor(false);
        Alarms.CheckTemperature(215, 200);
        AcknowledgeAndClear(AlarmCode.DoorOpenDuringProcess);
        Machine.SetDoor(true);

        var recipe = Machine.CurrentRecipe;
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Reset());
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Alarm));
        Assert.That(Machine.CurrentRecipe, Is.SameAs(recipe));
        Assert.That(Rejections, Is.EqualTo(new[] { (EquipmentState.Alarm, Trigger.Reset) }));

        AcknowledgeAndClear(AlarmCode.OverTemperature);
        Machine.Reset();
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    [Test]
    public void SCN10_AlarmRecovery_NewBatchRestartsTimer()
    {
        ArriveAt(EquipmentState.Processing);
        Machine.Tick(10);
        Machine.SetDoor(false);
        AcknowledgeAndClear(AlarmCode.DoorOpenDuringProcess);
        Machine.SetDoor(true);
        Machine.Reset();
        Machine.Tick(30);

        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Machine.ElapsedSeconds, Is.EqualTo(10));
        Assert.Throws<InvalidStateTransitionException>(() => Machine.Start());

        Machine.LoadRecipe(ValidRecipe(processTime: 20));
        Machine.Start();
        Assert.That(Machine.ElapsedSeconds, Is.Zero);
        Assert.That(Machine.IsTimerRunning, Is.True);
        Machine.Tick(20);
        Assert.That(Machine.State, Is.EqualTo(EquipmentState.Idle));
        Assert.That(Machine.IsTimerRunning, Is.False);
        Assert.That(Machine.CurrentRecipe, Is.Null);
        Assert.That(Alarms.ActiveAlarms, Is.Empty);
    }
}
