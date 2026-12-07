namespace EquipmentControl.Recipes;

public sealed class ValidationResult
{
    public ValidationResult(IReadOnlyList<ValidationError> errors) => Errors = errors;

    public IReadOnlyList<ValidationError> Errors { get; }

    public bool IsValid => Errors.Count == 0;

    public override string ToString() => IsValid ? "OK" : string.Join(", ", Errors);
}
