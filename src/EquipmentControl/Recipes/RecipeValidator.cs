using System.Text.RegularExpressions;

namespace EquipmentControl.Recipes;

/// <summary>校验配方参数是否都在合法范围内。一次返回全部错误，而不是遇到第一个就停。</summary>
public sealed partial class RecipeValidator
{
    [GeneratedRegex("^[A-Za-z0-9_]+$")]
    private static partial Regex NamePattern();

    public ValidationResult Validate(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        var errors = new List<ValidationError>();

        ValidateName(recipe.Name, errors);

        if (recipe.Temperature < RecipeLimits.TemperatureMin || recipe.Temperature >= RecipeLimits.TemperatureMax
            || double.IsNaN(recipe.Temperature))
            errors.Add(ValidationError.TemperatureOutOfRange);

        if (!InRange(recipe.Pressure, RecipeLimits.PressureMin, RecipeLimits.PressureMax))
            errors.Add(ValidationError.PressureOutOfRange);

        if (recipe.GasFlow > RecipeLimits.GasFlowMax || double.IsNaN(recipe.GasFlow))
            errors.Add(ValidationError.GasFlowOutOfRange);

        if (!InRange(recipe.RfPower, RecipeLimits.RfPowerMin, RecipeLimits.RfPowerMax))
            errors.Add(ValidationError.RfPowerOutOfRange);

        if (recipe.ProcessTime < RecipeLimits.ProcessTimeMin || recipe.ProcessTime > RecipeLimits.ProcessTimeMax)
            errors.Add(ValidationError.ProcessTimeOutOfRange);

        if (recipe.StepCount < RecipeLimits.StepCountMin || recipe.StepCount > RecipeLimits.StepCountMax)
            errors.Add(ValidationError.StepCountOutOfRange);

        return new ValidationResult(errors);
    }

    private static void ValidateName(string? name, List<ValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            errors.Add(ValidationError.NameEmpty);
            return;
        }

        if (name.Length > RecipeLimits.NameMaxLength + 1)
            errors.Add(ValidationError.NameTooLong);

        if (!NamePattern().IsMatch(name))
            errors.Add(ValidationError.NameInvalidCharacters);
    }

    // NaN 与任何数比较都为 false，因此 NaN 会被判为越界
    private static bool InRange(double value, double min, double max) => value >= min && value <= max;
}
