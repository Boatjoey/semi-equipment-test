namespace EquipmentControl.Recipes;

/// <summary>配方校验错误码。</summary>
public enum ValidationError
{
    NameEmpty,
    NameTooLong,
    NameInvalidCharacters,
    TemperatureOutOfRange,
    PressureOutOfRange,
    GasFlowOutOfRange,
    RfPowerOutOfRange,
    ProcessTimeOutOfRange,
    StepCountOutOfRange
}
