namespace Steelax.TypeForge.Tests.Common;

public interface IRestrictedStruct<TKey>;

public struct RestrictedStruct<TKey> : IRestrictedStruct<TKey>;

public interface ISecondRestrictedStruct<TKey>;

public struct SecondRestrictedStruct<TKey> : ISecondRestrictedStruct<TKey>;

public interface IThirdRestrictedStruct<TKey>;

public struct ThirdRestrictedStruct<TKey> : IThirdRestrictedStruct<TKey>;