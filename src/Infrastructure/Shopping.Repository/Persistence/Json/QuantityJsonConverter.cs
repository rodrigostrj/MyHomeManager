using System.Text.Json;
using System.Text.Json.Serialization;
using Shopping.Domain.ShoppingLists.ValueObjects;

namespace Shopping.Repository.Persistence.Json;

/// <summary>
/// Stores a <see cref="Quantity"/> as a plain integer. System.Text.Json cannot set its read-only
/// value on the struct's implicit parameterless constructor, so it would read back as 0.
/// </summary>
internal sealed class QuantityJsonConverter : JsonConverter<Quantity>
{
    public override Quantity Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetInt32());

    public override void Write(Utf8JsonWriter writer, Quantity value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value.Value);
}
