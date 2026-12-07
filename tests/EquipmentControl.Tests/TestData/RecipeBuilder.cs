using EquipmentControl.Recipes;

namespace EquipmentControl.Tests.TestData;

/// <summary>
/// 测试数据建造者。默认生成基准配方（全部参数合法），
/// 每条用例只修改被测的那一项，体现单缺陷假设。
/// </summary>
public sealed class RecipeBuilder
{
    private string _name = "ETCH_01";
    private double _temperature = 200;
    private double _pressure = 100;
    private double _gasFlow = 50;
    private double _rfPower = 300;
    private int _processTime = 60;
    private int _stepCount = 3;

    public static RecipeBuilder Valid() => new();

    public RecipeBuilder WithName(string value) { _name = value; return this; }
    public RecipeBuilder WithTemperature(double value) { _temperature = value; return this; }
    public RecipeBuilder WithPressure(double value) { _pressure = value; return this; }
    public RecipeBuilder WithGasFlow(double value) { _gasFlow = value; return this; }
    public RecipeBuilder WithRfPower(double value) { _rfPower = value; return this; }
    public RecipeBuilder WithProcessTime(int value) { _processTime = value; return this; }
    public RecipeBuilder WithStepCount(int value) { _stepCount = value; return this; }

    /// <summary>按参数名修改一个数值参数，供参数化测试使用。</summary>
    public RecipeBuilder With(string parameter, double value) => parameter switch
    {
        "Temperature" => WithTemperature(value),
        "Pressure" => WithPressure(value),
        "GasFlow" => WithGasFlow(value),
        "RfPower" => WithRfPower(value),
        "ProcessTime" => WithProcessTime((int)value),
        "StepCount" => WithStepCount((int)value),
        _ => throw new ArgumentOutOfRangeException(nameof(parameter), parameter, null)
    };

    public Recipe Build() => new(_name, _temperature, _pressure, _gasFlow, _rfPower, _processTime, _stepCount);

    /// <summary>每个数值参数越界时对应的错误码。</summary>
    public static ValidationError ErrorFor(string parameter) => parameter switch
    {
        "Temperature" => ValidationError.TemperatureOutOfRange,
        "Pressure" => ValidationError.PressureOutOfRange,
        "GasFlow" => ValidationError.GasFlowOutOfRange,
        "RfPower" => ValidationError.RfPowerOutOfRange,
        "ProcessTime" => ValidationError.ProcessTimeOutOfRange,
        "StepCount" => ValidationError.StepCountOutOfRange,
        _ => throw new ArgumentOutOfRangeException(nameof(parameter), parameter, null)
    };
}
