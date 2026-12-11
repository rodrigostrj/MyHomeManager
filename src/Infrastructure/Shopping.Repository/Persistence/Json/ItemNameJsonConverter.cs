using System.Text.Json;
using System.Text.Json.Serialization;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Repository.Persistence.Json;

/// <summary>Stores an <see cref="ItemName"/> as a plain string in event payloads.</summary>
internal sealed class ItemNameJsonConverter : JsonConverter<ItemName>
{
    public override ItemName Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ItemName.Create(reader.GetString());

    public override void Write(Utf8JsonWriter writer, ItemName value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
