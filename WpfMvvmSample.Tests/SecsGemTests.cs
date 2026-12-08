using WpfMvvmSample.Models;
using WpfMvvmSample.Services;

namespace WpfMvvmSample.Tests;

public class SecsGemTests
{
    private static (SecsGemEquipmentService Service, List<string> Traffic) Create()
    {
        var service = new SecsGemEquipmentService(new SimulatedEquipment());
        var traffic = new List<string>();
        service.Traffic += traffic.Add;
        return (service, traffic);
    }

    [Fact]
    public async Task Normal_job_sends_start_and_receives_ack_and_events()
    {
        var (service, traffic) = Create();

        await service.RunJobAsync(new JobItem("Align", 5), CancellationToken.None);

        Assert.StartsWith("H->E S2F41", traffic[0]);
        Assert.Contains(traffic, l => l.StartsWith("E->H S2F42") && l.Contains("HCACK=0"));
        Assert.Contains(traffic, l => l.StartsWith("E->H S6F11") && l.Contains("JobStarted"));
        Assert.Contains(traffic, l => l.StartsWith("E->H S6F11") && l.Contains("JobCompleted"));
        Assert.Contains(traffic, l => l.StartsWith("H->E S6F12"));
    }

    [Fact]
    public async Task Fault_job_raises_an_alarm_exception_and_the_host_acknowledges_it()
    {
        var (service, traffic) = Create();

        var ex = await Assert.ThrowsAsync<EquipmentAlarmException>(
            () => service.RunJobAsync(new JobItem("Vacuum check", 5, simulateError: true), CancellationToken.None));

        Assert.Equal("1001", ex.AlarmId);
        Assert.Contains(traffic, l => l.StartsWith("E->H S5F1"));
        Assert.Contains(traffic, l => l.StartsWith("H->E S5F2"));
        Assert.DoesNotContain(traffic, l => l.Contains("JobCompleted"));
    }

    [Fact]
    public async Task Cancel_sends_a_stop_command_and_rethrows()
    {
        var (service, traffic) = Create();
        using var cts = new CancellationTokenSource();

        var run = service.RunJobAsync(new JobItem("Slow", 60_000), cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.Contains(traffic, l => l.StartsWith("H->E S2F41") && l.Contains("RCMD=STOP"));
        Assert.Contains(traffic, l => l.StartsWith("E->H S2F42") && l.Contains("RCMD=STOP"));
    }

    [Fact]
    public async Task Unknown_remote_command_is_rejected()
    {
        var equipment = new SimulatedEquipment();
        var command = SecsMessage.Of(2, 41, "Host Command Send", "RCMD", "EXPLODE");

        var replies = new List<SecsMessage>();
        await foreach (var reply in equipment.ExecuteAsync(command))
            replies.Add(reply);

        var ack = Assert.Single(replies);
        Assert.Equal("S2F42", ack.Code);
        Assert.Equal("1", ack.Get("HCACK"));
    }

    [Fact]
    public async Task Unknown_message_gets_an_S9F5_error()
    {
        var equipment = new SimulatedEquipment();
        var message = SecsMessage.Of(1, 1, "Are You There");

        var replies = new List<SecsMessage>();
        await foreach (var reply in equipment.ExecuteAsync(message))
            replies.Add(reply);

        Assert.Equal("S9F5", Assert.Single(replies).Code);
    }

    [Fact]
    public void Message_text_shows_code_description_and_items()
    {
        var message = SecsMessage.Of(2, 42, "Host Command Ack", "RCMD", "START", "HCACK", "0");

        Assert.Equal("S2F42 Host Command Ack RCMD=START, HCACK=0", message.ToString());
    }
}
