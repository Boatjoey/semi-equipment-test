using EquipmentControl.Alarms;
using EquipmentControl.Recipes;
using EquipmentControl.States;

namespace EquipmentControl.Tests;

/// <summary>报警管理：TC-ALM-01–18。</summary>
[TestFixture]
public class AlarmManagerTests
{
    private AlarmManager _alarms = null!;

    [SetUp]
    public void SetUp() => _alarms = new AlarmManager();

    [TestCase(AlarmCode.TemperatureDeviation, AlarmSeverity.Warning, TestName = "TC-ALM-01a TemperatureDeviation → Warning")]
    [TestCase(AlarmCode.PressureAbnormal, AlarmSeverity.Error, TestName = "TC-ALM-01b PressureAbnormal → Error")]
    [TestCase(AlarmCode.OverTemperature, AlarmSeverity.Critical, TestName = "TC-ALM-01c OverTemperature → Critical")]
    [TestCase(AlarmCode.DoorOpenDuringProcess, AlarmSeverity.Critical, TestName = "TC-ALM-01d DoorOpenDuringProcess → Critical")]
    public void ALM01_SeverityMapping(AlarmCode code, AlarmSeverity expected)
    {
        Assert.That(AlarmManager.SeverityOf(code), Is.EqualTo(expected));
    }

    private static IEnumerable<TestCaseData> TemperatureThresholds()
    {
        yield return new TestCaseData(205.0, null).SetName("TC-ALM-02 超出 5 °C → 不报警");
        yield return new TestCaseData(205.1, AlarmCode.TemperatureDeviation).SetName("TC-ALM-03 超出 5.1 °C → Warning");
        yield return new TestCaseData(210.0, AlarmCode.TemperatureDeviation).SetName("TC-ALM-04 超出 10 °C → 仍为 Warning");
        yield return new TestCaseData(210.1, AlarmCode.OverTemperature).SetName("TC-ALM-05 超出 10.1 °C → Critical");
        yield return new TestCaseData(150.0, null).SetName("TC-ALM-06 低于设定 → 不报警");
    }

    [TestCaseSource(nameof(TemperatureThresholds))]
    public void CheckTemperature_Thresholds(double actual, AlarmCode? expected)
    {
        var alarm = _alarms.CheckTemperature(actual, setpoint: 200);

        Assert.That(alarm?.Code, Is.EqualTo(expected));
    }

    private static IEnumerable<TestCaseData> PressureThresholds()
    {
        yield return new TestCaseData(110.0, null).SetName("TC-ALM-07 偏差恰好 10% → 不报警");
        yield return new TestCaseData(110.1, AlarmCode.PressureAbnormal).SetName("TC-ALM-08 偏高 10.1% → Error");
        yield return new TestCaseData(89.9, AlarmCode.PressureAbnormal).SetName("TC-ALM-09 偏低 10.1% → Error");
    }

    [TestCaseSource(nameof(PressureThresholds))]
    public void CheckPressure_Thresholds(double actual, AlarmCode? expected)
    {
        var alarm = _alarms.CheckPressure(actual, setpoint: 100);

        Assert.That(alarm?.Code, Is.EqualTo(expected));
    }

    [Test]
    public void ALM10_ClearWithoutAcknowledge_ReturnsFalse()
    {
        _alarms.Raise(AlarmCode.PressureAbnormal, "测试");

        Assert.That(_alarms.Clear(AlarmCode.PressureAbnormal), Is.False);
        Assert.That(_alarms.ActiveAlarms.Count, Is.EqualTo(1));
    }

    [Test]
    public void ALM11_AcknowledgeNonexistent_ReturnsFalse()
    {
        Assert.That(_alarms.Acknowledge(AlarmCode.OverTemperature), Is.False);
    }

    [Test]
    public void ALM12_ClearAfterAcknowledge_RemovesAlarm()
    {
        _alarms.Raise(AlarmCode.PressureAbnormal, "测试");
        _alarms.Acknowledge(AlarmCode.PressureAbnormal);

        Assert.That(_alarms.Clear(AlarmCode.PressureAbnormal), Is.True);
        Assert.That(_alarms.ActiveAlarms, Is.Empty);
    }

    [Test]
    public void ALM13_SameAlarmRaisedTwice_SingleRecordWithCountTwo()
    {
        var first = _alarms.CheckTemperature(220, 200);
        var repeated = _alarms.CheckTemperature(225, 200);

        Assert.That(_alarms.ActiveAlarms.Count, Is.EqualTo(1));
        Assert.That(_alarms.ActiveAlarms[0].OccurrenceCount, Is.EqualTo(2));
        Assert.That(repeated, Is.SameAs(first));
        Assert.That(repeated!.Message, Does.Contain("225"));
    }

    [Test]
    public void ALM14_AcknowledgedAlarmRaisedAgain_NeedsAcknowledgeAgain()
    {
        _alarms.Raise(AlarmCode.PressureAbnormal, "第一次");
        _alarms.Acknowledge(AlarmCode.PressureAbnormal);

        _alarms.Raise(AlarmCode.PressureAbnormal, "第二次");

        Assert.That(_alarms.ActiveAlarms.Count, Is.EqualTo(1));
        Assert.That(_alarms.ActiveAlarms[0].Acknowledged, Is.False);
        Assert.That(_alarms.ActiveAlarms[0].OccurrenceCount, Is.EqualTo(2));
        Assert.That(_alarms.Clear(AlarmCode.PressureAbnormal), Is.False);
        Assert.That(_alarms.Acknowledge(AlarmCode.PressureAbnormal), Is.True);
        Assert.That(_alarms.Clear(AlarmCode.PressureAbnormal), Is.True);
        Assert.That(_alarms.ActiveAlarms, Is.Empty);
    }

    [Test]
    public void ALM22_ClearedAlarmRaisedAgain_StartsNewLifecycle()
    {
        var first = _alarms.Raise(AlarmCode.PressureAbnormal, "第一次");
        _alarms.Acknowledge(AlarmCode.PressureAbnormal);
        _alarms.Clear(AlarmCode.PressureAbnormal);

        var next = _alarms.Raise(AlarmCode.PressureAbnormal, "再次发生");

        Assert.That(next, Is.Not.SameAs(first));
        Assert.That(next.OccurrenceCount, Is.EqualTo(1));
        Assert.That(next.Acknowledged, Is.False);
        Assert.That(_alarms.ActiveAlarms, Is.EqualTo(new[] { next }));
        Assert.That(_alarms.Clear(AlarmCode.PressureAbnormal), Is.False);
    }

    [Test]
    public void ALM15_OnlyWarningAndError_NoActiveCritical()
    {
        _alarms.Raise(AlarmCode.TemperatureDeviation, "测试");
        _alarms.Raise(AlarmCode.PressureAbnormal, "测试");

        Assert.That(_alarms.HasActiveCritical, Is.False);
    }

    [Test]
    public void ALM16_CriticalPresent_ThenCleared()
    {
        _alarms.Raise(AlarmCode.OverTemperature, "测试");
        Assert.That(_alarms.HasActiveCritical, Is.True);

        _alarms.Acknowledge(AlarmCode.OverTemperature);
        _alarms.Clear(AlarmCode.OverTemperature);

        Assert.That(_alarms.HasActiveCritical, Is.False);
    }

    [Test]
    public void ALM17_ErrorAlarm_DoesNotChangeMachineState()
    {
        var machine = new EquipmentStateMachine(new RecipeValidator(), _alarms);
        machine.PowerOn();

        _alarms.Raise(AlarmCode.PressureAbnormal, "测试");

        Assert.That(machine.State, Is.EqualTo(EquipmentState.Idle));
    }

    // ---------- 覆盖率分析后补充 ----------

    [Test]
    public void ALM19_ClearNonexistent_ReturnsFalse()
    {
        Assert.That(_alarms.Clear(AlarmCode.OverTemperature), Is.False);
    }

    [Test]
    public void ALM20_UndefinedAlarmCode_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AlarmManager.SeverityOf((AlarmCode)99));
    }

    [Test]
    public void ALM21_AlarmToString_ShowsSeverityCodeCountAndMessage()
    {
        var alarm = _alarms.Raise(AlarmCode.OverTemperature, "超温");

        Assert.That(alarm.ToString(), Is.EqualTo("[Critical] OverTemperature x1: 超温"));
    }

    [Test]
    public void ALM18_EveryRaise_FiresEvent()
    {
        var raised = new List<AlarmCode>();
        _alarms.AlarmRaised += a => raised.Add(a.Code);

        _alarms.Raise(AlarmCode.PressureAbnormal, "1");
        _alarms.Raise(AlarmCode.PressureAbnormal, "2");
        _alarms.Raise(AlarmCode.TemperatureDeviation, "3");

        Assert.That(raised, Is.EqualTo(new[]
        {
            AlarmCode.PressureAbnormal, AlarmCode.PressureAbnormal, AlarmCode.TemperatureDeviation
        }));
    }
}
