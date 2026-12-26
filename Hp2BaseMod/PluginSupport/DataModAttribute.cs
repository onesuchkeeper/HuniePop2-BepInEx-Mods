// Hp2BaseMod 2026, By OneSuchKeeper

using System;

namespace Hp2BaseMod;

/// <summary>
/// Marks this class as a standalone data mod targeting <paramref name="targetType"/>.
/// Classes decorated with this attribute must implement the matching data mod interface for
/// <paramref name="targetType"/> (such as <c>IGameDataMod&lt;T&gt;</c>, <c>IGirlDataMod</c>,
/// <c>IGirlPairDataMod</c>, or <c>IFavQuestionDataMod</c>) and expose an accessible parameterless
/// constructor so <see cref="Hp2BaseModPlugin"/> can register them automatically.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class DataModAttribute : Attribute
{
    /// <summary>
    /// The game data definition type this data mod applies to.
    /// </summary>
    public Type TargetType { get; }

    /// <summary>
    /// Marks this class as a data mod applying to <paramref name="targetType"/>.
    /// </summary>
    /// <param name="targetType">The game data definition type the data mod applies to.</param>
    public DataModAttribute(Type targetType)
    {
        TargetType = targetType;
    }
}
