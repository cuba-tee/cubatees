using System.Text.Json;

namespace CubaTee.API.Utils;

public class SerializationConfig
{
    public static JsonSerializerOptions Default = new() { PropertyNameCaseInsensitive = true };
}