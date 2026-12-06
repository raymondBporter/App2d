namespace App2d.Core.Validation;

/// <summary>A value whose invariants can be checked explicitly after construction or deserialization.</summary>
public interface IValidatable
{
    void Validate();
}

/// <summary>A value with stored min/max bounds that can optionally permit outward infinities.</summary>
public interface IUnboundedValidatable : IValidatable
{
    void Validate(bool allowUnbounded);
}
