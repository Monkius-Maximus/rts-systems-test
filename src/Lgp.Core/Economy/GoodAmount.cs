using Lgp.Core.Goods;

namespace Lgp.Core.Economy;

/// <summary>Uma quantidade de um bem, sem dizer o tier.</summary>
public sealed record GoodAmount(GoodId Good, int Amount);
