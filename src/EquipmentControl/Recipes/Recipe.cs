namespace EquipmentControl.Recipes;

/// <summary>工艺配方。合法范围见 docs/开发计划 阶段 1。</summary>
public sealed record Recipe(
    string Name,
    double Temperature,   // °C   20 – 400
    double Pressure,      // Torr 1 – 760
    double GasFlow,       // sccm 0 – 500
    double RfPower,       // W    0 – 1000
    int ProcessTime,      // s    1 – 3600
    int StepCount);       // 个   1 – 20
