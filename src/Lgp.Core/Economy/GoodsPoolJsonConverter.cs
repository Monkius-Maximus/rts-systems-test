using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lgp.Core.Economy;

/// <summary>Grava o pool como a lista dos buckets com saldo e o refaz pelo próprio <c>Credit</c>.</summary>
internal sealed class GoodsPoolJsonConverter : JsonConverter<GoodsPool>
{
    public override GoodsPool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        StockAmount[] entries = JsonSerializer.Deserialize<StockAmount[]>(ref reader, options)
            ?? throw new JsonException("The goods pool is null.");

        GoodsPool pool = new();
        try
        {
            foreach (StockAmount entry in entries)
            {
                pool.Credit(entry.ToKey(), entry.Amount);
            }
        }
        catch (Exception error) when (error is ArgumentException or OverflowException)
        {
            throw new JsonException($"Invalid goods pool: {error.Message}", error);
        }

        return pool;
    }

    public override void Write(Utf8JsonWriter writer, GoodsPool value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(
            writer,
            value.Snapshot()
                .Where(entry => entry.Value != 0)
                .Select(entry => new StockAmount(entry.Key.Good, entry.Key.Tier, entry.Value))
                .ToArray(),
            options);
}
