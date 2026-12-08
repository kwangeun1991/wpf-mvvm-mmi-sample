using WpfMvvmSample.Models;
using WpfMvvmSample.ViewModels;

namespace WpfMvvmSample.Tests;

public class MainViewModelTests
{
    [Fact]
    public void New_viewmodel_has_four_waiting_jobs_and_idle_status()
    {
        var vm = new MainViewModel(new InstantEquipmentService());

        Assert.Equal(4, vm.Jobs.Count);
        Assert.All(vm.Jobs, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.Equal("Idle", vm.StatusText);
        Assert.False(vm.IsRunning);
    }

    [Fact]
    public void Turning_on_alarm_option_adds_an_alarm_step()
    {
        var vm = new MainViewModel(new InstantEquipmentService());

        vm.IncludeAlarmJob = true;

        Assert.Equal(5, vm.Jobs.Count);
        Assert.Contains(vm.Jobs, j => j.SimulateError);
    }

    [Fact]
    public async Task Run_completes_all_jobs_in_order()
    {
        var service = new InstantEquipmentService();
        var vm = new MainViewModel(service);

        await vm.RunAllAsync();

        Assert.Equal(new[] { "Load wafer", "Align", "Inspect", "Unload wafer" }, service.RunNames);
        Assert.All(vm.Jobs, j => Assert.Equal(JobStatus.Done, j.Status));
        Assert.Equal("Completed", vm.StatusText);
        Assert.False(vm.IsRunning);
    }

    [Fact]
    public async Task Alarm_stops_the_run_and_leaves_later_jobs_waiting()
    {
        var service = new InstantEquipmentService();
        var vm = new MainViewModel(service) { IncludeAlarmJob = true };

        await vm.RunAllAsync();

        var failed = vm.Jobs.Single(j => j.Status == JobStatus.Failed);
        Assert.Equal("Vacuum check", failed.Name);
        Assert.Equal("Alarm", vm.StatusText);
        Assert.False(vm.IsRunning);

        var afterFailed = vm.Jobs.SkipWhile(j => j != failed).Skip(1);
        Assert.All(afterFailed, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.DoesNotContain("Inspect", service.RunNames);
    }

    [Fact]
    public async Task Stop_cancels_the_running_job()
    {
        var vm = new MainViewModel(new BlockingEquipmentService());

        var run = vm.RunAllAsync();
        Assert.True(vm.IsRunning);
        Assert.Equal(JobStatus.Running, vm.Jobs[0].Status);

        vm.StopCommand.Execute(null);
        await run;

        Assert.Equal(JobStatus.Canceled, vm.Jobs[0].Status);
        Assert.Equal(JobStatus.Waiting, vm.Jobs[1].Status);
        Assert.Equal("Stopped", vm.StatusText);
        Assert.False(vm.IsRunning);
    }

    [Fact]
    public async Task Reset_returns_jobs_to_waiting()
    {
        var vm = new MainViewModel(new InstantEquipmentService());
        await vm.RunAllAsync();

        vm.ResetCommand.Execute(null);

        Assert.All(vm.Jobs, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.Equal("Idle", vm.StatusText);
    }

    [Fact]
    public async Task Log_has_newest_entry_first()
    {
        var vm = new MainViewModel(new InstantEquipmentService());

        await vm.RunAllAsync();

        Assert.Contains("Recipe completed.", vm.Logs[0]);
    }
}
