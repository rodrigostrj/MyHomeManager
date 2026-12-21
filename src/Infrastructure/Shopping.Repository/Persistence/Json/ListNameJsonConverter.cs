using System.Text.Json;
using System.Text.Json.Serialization;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Repository.Persistence.Json;

/// <summary>Stores a <see cref="ListName"/> as a plain string. Same reason as <see cref="QuantityJsonConverter"/>.</summary>
internal sealed class ListNameJsonConverter : JsonConverter<ListName>
{
    public override ListName Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString() ?? string.Empty);

    public override void Write(Utf8JsonWriter writer, ListName value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
