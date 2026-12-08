namespace WpfMvvmSample.Services;

/// <summary>An equipment service that can report the messages it sends and receives.</summary>
public interface ITrafficSource
{
    event Action<string>? Traffic;
}
