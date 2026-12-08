# WPF MVVM Sample: MMI Recipe Runner

A small desktop app that runs a semiconductor-style recipe (load, align, inspect, unload) step by step.
It is a study project for C#, WPF and MVVM. The equipment is simulated.

## Run

Requires Windows and the .NET 8 SDK.

```
dotnet run
```

## Test

```
dotnet test WpfMvvmSample.Tests
```

Tests use a fake `IEquipmentService`, so no window and no real equipment are needed.
They cover: normal run, alarm, stop, reset, log order and `PropertyChanged`.

## Structure

| Folder | Role |
|---|---|
| `Models/` | `JobItem`: one recipe step and its status |
| `ViewModels/` | `MainViewModel`, `ViewModelBase`, `RelayCommand`, `AsyncRelayCommand` |
| `Views/` | `MainWindow.xaml`: bindings only, no business logic |
| `Services/` | `IEquipmentService` and `FakeEquipmentService` |

## MVVM points shown

- Data binding with `INotifyPropertyChanged` (`SetProperty`).
- Commands instead of click handlers (`StartCommand`, `StopCommand`, `ResetCommand`).
- `AsyncRelayCommand` blocks double execution while a recipe runs.
- `CancellationToken` for a safe Stop.
- Status colors by `DataTrigger`, with no code-behind.
- The ViewModel depends on `IEquipmentService`, so a real driver (for example SECS/GEM) can replace the fake one.

## Try

1. Press Start: steps turn blue, then green.
2. Check "Include alarm step" and press Start: the run stops with status `Alarm`.
3. Press Stop during a run: the current step becomes `Canceled`.

## Next steps

- Add unit tests for `MainViewModel` with a mock `IEquipmentService`.
- Save recipes to a database (SQLite).
- Replace `FakeEquipmentService` with a SECS/GEM driver.
