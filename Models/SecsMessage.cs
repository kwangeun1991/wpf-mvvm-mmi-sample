namespace WpfMvvmSample.Models;

/// <summary>
/// A simplified SECS-II style message: stream, function and named items.
/// Real SECS/GEM uses binary data over HSMS (TCP) or SECS-I (serial); this is a teaching model.
/// </summary>
public sealed record SecsMessage(
    int Stream,
    int Function,
    string Description,
    IReadOnlyDictionary<string, string>? Items = null)
{
    /// <summary>For example "S2F41".</summary>
    public string Code => $"S{Stream}F{Function}";

    public string Get(string key)
        => Items != null && Items.TryGetValue(key, out var value) ? value : "";

    /// <summary>Builds a message from key, value, key, value, ... pairs.</summary>
    public static SecsMessage Of(int stream, int function, string description, params string[] keyValues)
    {
        var items = new Dictionary<string, string>();
        for (var i = 0; i + 1 < keyValues.Length; i += 2)
            items[keyValues[i]] = keyValues[i + 1];

        return new SecsMessage(stream, function, description, items);
    }

    public override string ToString()
    {
        var body = Items is { Count: > 0 }
            ? " " + string.Join(", ", Items.Select(pair => $"{pair.Key}={pair.Value}"))
            : "";
        return $"{Code} {Description}{body}";
    }
}
