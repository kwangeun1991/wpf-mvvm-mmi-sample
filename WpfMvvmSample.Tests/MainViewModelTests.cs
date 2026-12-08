using WpfMvvmSample.Models;
using WpfMvvmSample.Services;
using WpfMvvmSample.ViewModels;

namespace WpfMvvmSample.Tests;

public class MainViewModelTests
{
    private static MainViewModel Create(
        IEquipmentService? equipment = null,
        IRecipeRepository? repository = null)
        => new(equipment ?? new InstantEquipmentService(), repository ?? new InMemoryRecipeRepository());

    [Fact]
    public void New_viewmodel_has_four_waiting_jobs_and_idle_status()
    {
        var vm = Create();

        Assert.Equal(4, vm.Jobs.Count);
        Assert.All(vm.Jobs, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.Equal("Idle", vm.StatusText);
        Assert.False(vm.IsRunning);
    }

    [Fact]
    public void First_start_saves_a_default_recipe()
    {
        var repository = new InMemoryRecipeRepository();

        var vm = Create(repository: repository);

        Assert.Equal(new[] { "Default" }, repository.GetRecipeNames());
        Assert.Equal("Default", vm.SelectedRecipe);
        Assert.Equal(4, repository.LoadRecipe("Default")!.Count);
    }

    [Fact]
    public async Task Run_completes_all_jobs_in_order()
    {
        var service = new InstantEquipmentService();
        var vm = Create(service);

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
        var vm = Create(service);
        vm.Jobs[1].SimulateError = true;

        await vm.RunAllAsync();

        var failed = vm.Jobs.Single(j => j.Status == JobStatus.Failed);
        Assert.Equal("Align", failed.Name);
        Assert.Equal("Alarm", vm.StatusText);
        Assert.False(vm.IsRunning);

        var afterFailed = vm.Jobs.SkipWhile(j => j != failed).Skip(1);
        Assert.All(afterFailed, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.DoesNotContain("Inspect", service.RunNames);
    }

    [Fact]
    public async Task Stop_cancels_the_running_job()
    {
        var vm = Create(new BlockingEquipmentService());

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
        var vm = Create();
        await vm.RunAllAsync();

        vm.ResetCommand.Execute(null);

        Assert.All(vm.Jobs, j => Assert.Equal(JobStatus.Waiting, j.Status));
        Assert.Equal("Idle", vm.StatusText);
    }

    [Fact]
    public async Task Log_has_newest_entry_first()
    {
        var vm = Create();

        await vm.RunAllAsync();

        Assert.Contains("Recipe completed.", vm.Logs[0]);
    }

    [Fact]
    public async Task Invalid_recipe_is_not_run()
    {
        var service = new InstantEquipmentService();
        var vm = Create(service);
        vm.Jobs[0].DurationMs = -5;

        await vm.RunAllAsync();

        Assert.Equal("Invalid recipe", vm.StatusText);
        Assert.Empty(service.RunNames);
        Assert.Empty(vm.History);
    }

    [Fact]
    public void Add_step_appends_and_selects_a_new_step()
    {
        var vm = Create();

        vm.AddStepCommand.Execute(null);

        Assert.Equal(5, vm.Jobs.Count);
        Assert.Same(vm.Jobs[4], vm.SelectedJob);
    }

    [Fact]
    public void Remove_step_removes_the_selected_step()
    {
        var vm = Create();
        vm.SelectedJob = vm.Jobs[1];

        vm.RemoveStepCommand.Execute(null);

        Assert.Equal(3, vm.Jobs.Count);
        Assert.DoesNotContain(vm.Jobs, j => j.Name == "Align");
        Assert.Null(vm.SelectedJob);
    }

    [Fact]
    public void Move_up_and_down_change_the_order()
    {
        var vm = Create();
        vm.SelectedJob = vm.Jobs[2];

        vm.MoveUpCommand.Execute(null);
        Assert.Equal("Inspect", vm.Jobs[1].Name);

        vm.MoveDownCommand.Execute(null);
        Assert.Equal("Inspect", vm.Jobs[2].Name);
    }

    [Fact]
    public void Saved_recipe_can_be_loaded_by_a_new_viewmodel()
    {
        var repository = new InMemoryRecipeRepository();
        var first = Create(repository: repository);
        first.Jobs.Add(new JobItem("Extra", 10));
        first.RecipeName = "Extended";

        first.SaveRecipeCommand.Execute(null);

        var second = Create(repository: repository);
        Assert.Contains("Extended", second.RecipeNames);
        second.SelectedRecipe = "Extended";
        Assert.Equal(5, second.Jobs.Count);
        Assert.Equal("Extra", second.Jobs[4].Name);
    }

    [Fact]
    public void Save_is_refused_for_an_empty_name()
    {
        var repository = new InMemoryRecipeRepository();
        var vm = Create(repository: repository);
        vm.RecipeName = "   ";

        vm.SaveRecipeCommand.Execute(null);

        Assert.Equal(new[] { "Default" }, repository.GetRecipeNames());
    }

    [Fact]
    public async Task Each_run_is_written_to_the_history()
    {
        var repository = new InMemoryRecipeRepository();
        var vm = Create(repository: repository);

        await vm.RunAllAsync();

        var record = Assert.Single(repository.GetHistory(10));
        Assert.Equal("Completed", record.Result);
        Assert.Equal("Default", record.RecipeName);
        Assert.Single(vm.History);
    }

    [Fact]
    public async Task Alarm_run_is_written_to_the_history_with_the_failed_step()
    {
        var repository = new InMemoryRecipeRepository();
        var vm = Create(repository: repository);
        vm.Jobs[2].SimulateError = true;

        await vm.RunAllAsync();

        var record = Assert.Single(repository.GetHistory(10));
        Assert.Equal("Alarm", record.Result);
        Assert.Contains("Inspect", record.Message);
    }
}
