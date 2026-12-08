using System.Globalization;
using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

/// <summary>
/// The host side. It runs a job by sending S2F41 (start), reading the equipment's replies,
/// acknowledging reports, and turning an alarm into an exception.
/// Every message is reported through <see cref="Traffic"/> so the UI can show it.
/// </summary>
public sealed class SecsGemEquipmentService : IEquipmentService, ITrafficSource
{
    private readonly SimulatedEquipment _equipment;

    public SecsGemEquipmentService(SimulatedEquipment equipment)
    {
        _equipment = equipment;
    }

    public event Action<string>? Traffic;

    public async Task RunJobAsync(JobItem job, CancellationToken cancellationToken)
    {
        var start = SecsMessage.Of(
            2, 41, "Host Command Send",
            "RCMD", "START",
            "JOB", job.Name,
            "DURATION_MS", job.DurationMs.ToString(CultureInfo.InvariantCulture),
            "FAULT", job.SimulateError ? "true" : "false");

        Send(start);

        try
        {
            await foreach (var reply in _equipment.ExecuteAsync(start, cancellationToken))
            {
                Receive(reply);

                switch (reply.Code)
                {
                    case "S2F42" when reply.Get("HCACK") != "0":
                        throw new InvalidOperationException($"Host command rejected (HCACK={reply.Get("HCACK")}).");

                    case "S9F5":
                        throw new InvalidOperationException("Equipment does not understand the message.");

                    case "S5F1":
                        Send(SecsMessage.Of(5, 2, "Alarm Ack", "ACKC5", "0"));
                        throw new EquipmentAlarmException(reply.Get("ALID"), reply.Get("ALTX"));

                    case "S6F11":
                        Send(SecsMessage.Of(6, 12, "Event Ack", "ACKC6", "0"));
                        if (reply.Get("EVENT") == "JobCompleted")
                            return;
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            await SendStopAsync();
            throw;
        }

        throw new InvalidOperationException("Equipment stopped without completing the job.");
    }

    private async Task SendStopAsync()
    {
        var stop = SecsMessage.Of(2, 41, "Host Command Send", "RCMD", "STOP");
        Send(stop);

        await foreach (var reply in _equipment.ExecuteAsync(stop, CancellationToken.None))
            Receive(reply);
    }

    private void Send(SecsMessage message) => Traffic?.Invoke($"H->E {message}");

    private void Receive(SecsMessage message) => Traffic?.Invoke($"E->H {message}");
}
