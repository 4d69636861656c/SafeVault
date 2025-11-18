using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SafeVault.Shared.Models;

public class UserReferenceDto<T>
{
    [JsonPropertyName("$id")]
    public string Id { get; set; }

    [JsonPropertyName("$values")]
    public List<T> Values { get; set; }
}