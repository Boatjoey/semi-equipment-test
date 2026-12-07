using EquipmentControl.Recipes;
using EquipmentControl.States;

namespace EquipmentControl.Tests;

/// <summary>环境冒烟测试：确认测试框架、项目引用和覆盖率采集都能工作。</summary>
[TestFixture]
public class SmokeTests
{
    [Test]
    public void Recipe_CanBeCreated()
    {
        var recipe = new Recipe("ETCH_01", 200, 100, 50, 300, 60, 3);
        Assert.That(recipe.Name, Is.EqualTo("ETCH_01"));
    }

    [TestCase(EquipmentState.Offline)]
    [TestCase(EquipmentState.Idle)]
    [TestCase(EquipmentState.Alarm)]
    public void EquipmentState_IsDefined(EquipmentState state)
    {
        Assert.That(Enum.IsDefined(state), Is.True);
    }
}
