using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

/// <summary>
/// Boundary to the equipment. The ViewModel only knows this interface,
/// so a real driver (for example SECS/GEM) can replace the fake one without touching the UI.
/// </summary>
public interface IEquipmentService
{
    Task RunJobAsync(JobItem job, CancellationToken cancellationToken);
}
