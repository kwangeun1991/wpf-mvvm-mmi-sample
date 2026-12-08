using WpfMvvmSample.Models;

namespace WpfMvvmSample.Tests;

public class JobItemTests
{
    [Fact]
    public void Changing_status_raises_PropertyChanged()
    {
        var job = new JobItem("Align", 100);
        var changed = new List<string?>();
        job.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        job.Status = JobStatus.Running;

        Assert.Equal(new[] { nameof(JobItem.Status) }, changed);
    }

    [Fact]
    public void Setting_the_same_status_does_not_raise_PropertyChanged()
    {
        var job = new JobItem("Align", 100);
        var count = 0;
        job.PropertyChanged += (_, _) => count++;

        job.Status = JobStatus.Waiting;

        Assert.Equal(0, count);
    }

    [Fact]
    public void Editable_properties_raise_PropertyChanged()
    {
        var job = new JobItem("Align", 100);
        var changed = new List<string?>();
        job.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        job.Name = "Align 2";
        job.DurationMs = 200;
        job.SimulateError = true;

        Assert.Equal(
            new[] { nameof(JobItem.Name), nameof(JobItem.DurationMs), nameof(JobItem.SimulateError) },
            changed);
    }
}
