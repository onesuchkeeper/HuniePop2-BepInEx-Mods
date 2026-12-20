using System.Runtime.Serialization;

namespace Hp2BaseMod.Tests;

internal static class TestFixtures
{
    public static T CreateUninitialized<T>() where T : class
        => (T)FormatterServices.GetUninitializedObject(typeof(T));
}
