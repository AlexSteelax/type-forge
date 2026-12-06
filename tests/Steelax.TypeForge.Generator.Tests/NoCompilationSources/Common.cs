namespace Steelax.TypeForge.Generator.Tests.Common
{
    public readonly record struct Context<TValue>(bool Created);

    public class CustomOptions;

    public interface IFactory<T1>;
    public interface IFactory<T1, T2>;
    public interface IFactory<T1, T2, T3>;
    public interface IFactory<T1, T2, T3, T4>;

    public delegate TKey MapSelector<TValue, TKey>(TValue value);

    public interface IRestrictedStruct<TKey>;
    public struct RestrictedStruct<TKey> : IRestrictedStruct<TKey>;

    public interface ISecondRestrictedStruct<TKey>;
    public struct SecondRestrictedStruct<TKey> : ISecondRestrictedStruct<TKey>;

    public interface IThirdRestrictedStruct<TKey>;
    public struct ThirdRestrictedStruct<TKey> : IThirdRestrictedStruct<TKey>;
}
