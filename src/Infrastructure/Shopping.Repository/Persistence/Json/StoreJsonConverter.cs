using System.Text.Json;
using System.Text.Json.Serialization;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Repository.Persistence.Json;

/// <summary>Stores a <see cref="Store"/> as a plain string. Same reason as <see cref="QuantityJsonConverter"/>.</summary>
internal sealed class StoreJsonConverter : JsonConverter<Store>
{
    public override Store Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString() ?? string.Empty);

    public override void Write(Utf8JsonWriter writer, Store value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Name);
}
