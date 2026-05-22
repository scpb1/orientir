using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orientir.Desktop.Services;

internal static class JsonTypeMapper
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static TTarget Map<TTarget>(object source)
    {
        var json = JsonSerializer.Serialize(source, Options);
        return JsonSerializer.Deserialize<TTarget>(json, Options)
            ?? throw new InvalidOperationException($"Не удалось преобразовать ответ в {typeof(TTarget).Name}.");
    }

    public static TTarget Map<TSource, TTarget>(TSource source) => Map<TTarget>(source!);

    public static TTarget MapRequest<TSource, TTarget>(TSource source) => Map<TTarget>(source!);
}
