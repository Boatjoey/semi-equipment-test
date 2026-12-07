using EquipmentControl.Recipes;
using EquipmentControl.Tests.TestData;

namespace EquipmentControl.Tests;

/// <summary>配方校验：等价类 TC-RCP-E01–E25，边界值 TC-RCP-B01–B41。</summary>
[TestFixture]
public class RecipeValidatorTests
{
    private RecipeValidator _validator = null!;

    [SetUp]
    public void SetUp() => _validator = new RecipeValidator();

    // ---------- 等价类 ----------

    [Test]
    public void E01_AllParametersValid_HasNoErrors()
    {
        var result = _validator.Validate(RecipeBuilder.Valid().Build());

        Assert.That(result.IsValid, Is.True);
        Assert.That(result.Errors, Is.Empty);
    }

    private static IEnumerable<TestCaseData> NameClasses()
    {
        yield return new TestCaseData("", new[] { ValidationError.NameEmpty }).SetName("TC-RCP-E02 Name 空串");
        yield return new TestCaseData("   ", new[] { ValidationError.NameEmpty }).SetName("TC-RCP-E03 Name 纯空白");
        yield return new TestCaseData("ETCH-01", new[] { ValidationError.NameInvalidCharacters }).SetName("TC-RCP-E04 Name 含连字符");
        yield return new TestCaseData("刻蚀01", new[] { ValidationError.NameInvalidCharacters }).SetName("TC-RCP-E05 Name 含中文");
        yield return new TestCaseData(new string('A', 40), new[] { ValidationError.NameTooLong }).SetName("TC-RCP-E06 Name 超长 40 字符");
        yield return new TestCaseData(new string('A', 39) + "-",
                new[] { ValidationError.NameTooLong, ValidationError.NameInvalidCharacters })
            .SetName("TC-RCP-E24 Name 超长且含非法字符");
    }

    [TestCaseSource(nameof(NameClasses))]
    public void Name_EquivalenceClasses(string name, ValidationError[] expected)
    {
        var result = _validator.Validate(RecipeBuilder.Valid().WithName(name).Build());

        Assert.That(result.Errors, Is.EquivalentTo(expected));
    }

    private static IEnumerable<TestCaseData> NumericInvalidClasses()
    {
        yield return Case("TC-RCP-E07", "Temperature", -50, "越下限");
        yield return Case("TC-RCP-E08", "Temperature", 1000, "越上限");
        yield return Case("TC-RCP-E09", "Temperature", double.NaN, "NaN");
        yield return Case("TC-RCP-E10", "Pressure", 0, "越下限");
        yield return Case("TC-RCP-E11", "Pressure", 1000, "越上限");
        yield return Case("TC-RCP-E12", "Pressure", double.NaN, "NaN");
        yield return Case("TC-RCP-E13", "GasFlow", -10, "越下限");
        yield return Case("TC-RCP-E14", "GasFlow", 800, "越上限");
        yield return Case("TC-RCP-E15", "GasFlow", double.NaN, "NaN");
        yield return Case("TC-RCP-E16", "RfPower", -100, "越下限");
        yield return Case("TC-RCP-E17", "RfPower", 2000, "越上限");
        yield return Case("TC-RCP-E18", "RfPower", double.PositiveInfinity, "正无穷");
        yield return Case("TC-RCP-E19", "ProcessTime", -10, "越下限");
        yield return Case("TC-RCP-E20", "ProcessTime", 7200, "越上限");
        yield return Case("TC-RCP-E21", "StepCount", -1, "越下限");
        yield return Case("TC-RCP-E22", "StepCount", 50, "越上限");

        static TestCaseData Case(string id, string parameter, double value, string label) =>
            new TestCaseData(parameter, value).SetName($"{id} {parameter} {label}（{value}）");
    }

    [TestCaseSource(nameof(NumericInvalidClasses))]
    public void Numeric_InvalidClass_ReportsOnlyThatParameter(string parameter, double value)
    {
        var result = _validator.Validate(RecipeBuilder.Valid().With(parameter, value).Build());

        Assert.That(result.Errors, Is.EqualTo(new[] { RecipeBuilder.ErrorFor(parameter) }));
    }

    [Test]
    public void E23_TwoInvalidParameters_ReportsBoth()
    {
        var recipe = RecipeBuilder.Valid().WithTemperature(0).WithPressure(0).Build();

        var result = _validator.Validate(recipe);

        Assert.That(result.Errors, Is.EquivalentTo(new[]
        {
            ValidationError.TemperatureOutOfRange,
            ValidationError.PressureOutOfRange
        }));
    }

    [Test]
    public void E25_NullRecipe_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _validator.Validate(null!));
    }

    // ---------- 覆盖率分析后补充 ----------

    [Test]
    public void E26_ValidResult_ToStringIsOK()
    {
        var result = _validator.Validate(RecipeBuilder.Valid().Build());

        Assert.That(result.ToString(), Is.EqualTo("OK"));
    }

    [Test]
    public void E27_InvalidResult_ToStringListsErrorsInOrder()
    {
        var result = _validator.Validate(RecipeBuilder.Valid().WithTemperature(0).WithPressure(0).Build());

        Assert.That(result.ToString(), Is.EqualTo("TemperatureOutOfRange, PressureOutOfRange"));
    }

    // ---------- 边界值 ----------

    private static IEnumerable<TestCaseData> NumericBoundaries()
    {
        var table = new (string Parameter, double Min, double Max, double Delta)[]
        {
            ("Temperature", RecipeLimits.TemperatureMin, RecipeLimits.TemperatureMax, 0.1),
            ("Pressure", RecipeLimits.PressureMin, RecipeLimits.PressureMax, 0.1),
            ("GasFlow", RecipeLimits.GasFlowMin, RecipeLimits.GasFlowMax, 0.1),
            ("RfPower", RecipeLimits.RfPowerMin, RecipeLimits.RfPowerMax, 0.1),
            ("ProcessTime", RecipeLimits.ProcessTimeMin, RecipeLimits.ProcessTimeMax, 1),
            ("StepCount", RecipeLimits.StepCountMin, RecipeLimits.StepCountMax, 1),
        };

        var id = 1;
        foreach (var (parameter, min, max, delta) in table)
        {
            var points = new (double Value, bool Valid)[]
            {
                (Math.Round(min - delta, 1), false),
                (min, true),
                (Math.Round(min + delta, 1), true),
                (Math.Round(max - delta, 1), true),
                (max, true),
                (Math.Round(max + delta, 1), false),
            };
            foreach (var (value, valid) in points)
            {
                yield return new TestCaseData(parameter, value, valid)
                    .SetName($"TC-RCP-B{id++:00} {parameter}={value} → {(valid ? "合法" : "非法")}");
            }
        }
    }

    [TestCaseSource(nameof(NumericBoundaries))]
    public void Numeric_Boundary(string parameter, double value, bool expectedValid)
    {
        var result = _validator.Validate(RecipeBuilder.Valid().With(parameter, value).Build());

        if (expectedValid)
            Assert.That(result.Errors, Is.Empty);
        else
            Assert.That(result.Errors, Is.EqualTo(new[] { RecipeBuilder.ErrorFor(parameter) }));
    }

    private static IEnumerable<TestCaseData> NameLengthBoundaries()
    {
        yield return new TestCaseData(0, new[] { ValidationError.NameEmpty }).SetName("TC-RCP-B37 Name 长度 0 → 非法");
        yield return new TestCaseData(1, Array.Empty<ValidationError>()).SetName("TC-RCP-B38 Name 长度 1 → 合法");
        yield return new TestCaseData(31, Array.Empty<ValidationError>()).SetName("TC-RCP-B39 Name 长度 31 → 合法");
        yield return new TestCaseData(32, Array.Empty<ValidationError>()).SetName("TC-RCP-B40 Name 长度 32 → 合法");
        yield return new TestCaseData(33, new[] { ValidationError.NameTooLong }).SetName("TC-RCP-B41 Name 长度 33 → 非法");
    }

    [TestCaseSource(nameof(NameLengthBoundaries))]
    public void Name_LengthBoundary(int length, ValidationError[] expected)
    {
        var result = _validator.Validate(RecipeBuilder.Valid().WithName(new string('A', length)).Build());

        Assert.That(result.Errors, Is.EqualTo(expected));
    }
}
