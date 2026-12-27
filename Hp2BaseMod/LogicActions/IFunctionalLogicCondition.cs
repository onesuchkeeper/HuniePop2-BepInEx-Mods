namespace Hp2BaseMod;

/// <summary>
/// Represents a custom functional logic condition evaluated by <see cref="LogicManager"/>.
/// Subclass <see cref="LogicCondition"/> and implement this interface to define code-driven conditions.
/// </summary>
public interface IFunctionalLogicCondition
{
    /// <summary>
    /// Evaluates whether the condition is satisfied before applying <see cref="LogicCondition.inverse"/>.
    /// </summary>
    bool IsMet();
}
