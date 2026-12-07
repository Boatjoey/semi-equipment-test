namespace EquipmentControl.Recipes;

/// <summary>配方各参数的合法范围（闭区间）。</summary>
public static class RecipeLimits
{
    public const int NameMaxLength = 32;

    public const double TemperatureMin = 20, TemperatureMax = 400;   // °C
    public const double PressureMin = 1, PressureMax = 760;          // Torr
    public const double GasFlowMin = 0, GasFlowMax = 500;            // sccm
    public const double RfPowerMin = 0, RfPowerMax = 1000;           // W
    public const int ProcessTimeMin = 1, ProcessTimeMax = 3600;      // s
    public const int StepCountMin = 1, StepCountMax = 20;            // 个
}
