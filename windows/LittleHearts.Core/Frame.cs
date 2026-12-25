using System.Text.Json;
using System.Text.Json.Serialization;

namespace LittleHearts.Core;

public sealed record Frame
{
    public required string Type
    {
        get; init;
    }
    public int? V
    {
        get; init;
    }
    public string? Token
    {
        get; init;
    }
    public string? Commitment
    {
        get; init;
    }
    public string? Code
    {
        get; init;
    }
    public long? ExpiresAt
    {
        get; init;
    }
    public string? PublicKey
    {
        get; init;
    }
    public string? Reason
    {
        get; init;
    }
    public bool? Profile
    {
        get; init;
    }
    public bool? PartnerOnline
    {
        get; init;
    }
    public string? SupportId
    {
        get; init;
    }
    public string? Id
    {
        get; init;
    }
    public string? Box
    {
        get; init;
    }
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    public string Encode() => JsonSerializer.Serialize(this, Options);
    public static Frame? Decode(string json) => JsonSerializer.Deserialize<Frame>(json, Options);
}
