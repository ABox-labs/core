using ABox.Types.Generics;

namespace OpenMeters;

public interface IAmount;

[AutoClose]
public readonly record struct Score: IAmount;

public readonly record struct Coin: IAmount;

public readonly record struct Weight;
