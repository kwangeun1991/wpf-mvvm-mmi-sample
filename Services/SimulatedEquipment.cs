using System.Runtime.CompilerServices;
using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

/// <summary>
/// The equipment side of the conversation. It receives a host command (S2F41)
/// and answers with a stream of messages: ack, event reports, and an alarm if asked to fail.
/// </summary>
public sealed class SimulatedEquipment
{
    public async IAsyncEnumerable<SecsMessage> ExecuteAsync(
        SecsMessage command,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (command.Stream != 2 || command.Function != 41)
        {
            yield return SecsMessage.Of(9, 5, "Unknown Function", "MSG", command.Code);
            yield break;
        }

        var remoteCommand = command.Get("RCMD");

        if (remoteCommand == "STOP")
        {
            yield return SecsMessage.Of(2, 42, "Host Command Ack", "RCMD", "STOP", "HCACK", "0");
            yield break;
        }

        if (remoteCommand != "START")
        {
            // HCACK 1 = command does not exist.
            yield return SecsMessage.Of(2, 42, "Host Command Ack", "RCMD", remoteCommand, "HCACK", "1");
            yield break;
        }

        var job = command.Get("JOB");
        yield return SecsMessage.Of(2, 42, "Host Command Ack", "RCMD", "START", "HCACK", "0");
        yield return SecsMessage.Of(6, 11, "Event Report", "EVENT", "JobStarted", "JOB", job);

        int.TryParse(command.Get("DURATION_MS"), out var durationMs);
        await Task.Delay(Math.Max(0, durationMs), cancellationToken);

        if (command.Get("FAULT") == "true")
        {
            yield return SecsMessage.Of(5, 1, "Alarm Report", "ALID", "1001", "ALTX", $"Fault during {job}");
        }
        else
        {
            yield return SecsMessage.Of(6, 11, "Event Report", "EVENT", "JobCompleted", "JOB", job);
        }
    }
}
