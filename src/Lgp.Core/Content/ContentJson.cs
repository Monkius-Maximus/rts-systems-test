using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Lgp.Core.Content;

/// <summary>
/// O único jeito de ler e escrever JSON no núcleo: conteúdo do jogo e save usam as mesmas regras.
/// </summary>
/// <remarks>
/// A leitura é estrita. Campo faltando, campo desconhecido e nome de enum inválido lançam: um valor
/// padrão preenchido em silêncio seria um fallback disfarçado (CLAUDE.md).
/// </remarks>
public static class ContentJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        // Os arquivos são para gente ler: "ç" em vez de "\u00E7".
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { KeepOnlyRequiredData } },
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <exception cref="JsonException">Se o texto não é JSON válido ou não tem exatamente os campos esperados.</exception>
    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options)
        ?? throw new JsonException($"Expected {typeof(T).Name}, found null.");

    /// <summary>Todo campo gravável é obrigatório; propriedade calculada fica fora do arquivo.</summary>
    private static void KeepOnlyRequiredData(JsonTypeInfo type)
    {
        if (type.Kind != JsonTypeInfoKind.Object)
        {
            return;
        }

        for (int index = type.Properties.Count - 1; index >= 0; index--)
        {
            if (type.Properties[index].Set is null)
            {
                type.Properties.RemoveAt(index);
            }
            else
            {
                type.Properties[index].IsRequired = true;
            }
        }
    }
}
