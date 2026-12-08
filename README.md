# WPF MVVM Sample: MMI Recipe Runner (v2)

A desktop app that runs a semiconductor-style recipe (load, align, inspect, unload) step by step.
It is a study project for C#, WPF, MVVM, SQLite and SECS/GEM-style messaging.
The equipment is simulated. The messages are a simplified teaching model, not a real SECS/GEM stack.

## What is new in v2

| Feature | Where |
|---|---|
| Recipe editor: add, remove, reorder, edit name/time/alarm in a grid | `Views/MainWindow.xaml`, `MainViewModel` |
| SQLite storage for recipes and run history | `Services/SqliteRecipeRepository.cs` |
| SECS/GEM-style host and equipment messages (S1/S2/S5/S6/S9) | `Services/SecsGemEquipmentService.cs`, `SimulatedEquipment.cs` |
| Message viewer tab and run history tab | `Views/MainWindow.xaml` |

## Run

Requires Windows and the .NET 8 SDK.

```
dotnet run
```

The database file is `%LocalAppData%\WpfMvvmSample\recipes.db`.

## Test

```
dotnet test WpfMvvmSample.Tests
```

Tests need no window and no real equipment: the ViewModel gets a fake service and an in-memory repository.
The SQLite tests use a temporary database file.

## Structure

| Folder | Role |
|---|---|
| `Models/` | `JobItem`, `RecipeStep`, `RunRecord`, `SecsMessage` |
| `ViewModels/` | `MainViewModel`, `ViewModelBase`, `RelayCommand`, `AsyncRelayCommand` |
| `Views/` | `MainWindow.xaml`: bindings only, no business logic |
| `Services/` | Equipment (`IEquipmentService`) and storage (`IRecipeRepository`) |

## SECS/GEM-style flow (one step)

```
Host                                  Equipment
 S2F41 Host Command (START)  ------>
                             <------  S2F42 Ack (HCACK=0)
                             <------  S6F11 Event: JobStarted     (host sends S6F12 ack)
                             <------  S6F11 Event: JobCompleted   (host sends S6F12 ack)
   or
                             <------  S5F1 Alarm Report           (host sends S5F2 ack, run stops)
 Stop pressed: S2F41 (STOP) -------->
                             <------  S2F42 Ack
```

Real SECS/GEM sends binary data over HSMS (TCP) or SECS-I (serial). Here the messages are in-process objects.
To use a real driver, implement `IEquipmentService` with a SECS/GEM library. The ViewModel stays the same.

## Try

1. Press Start. Steps turn blue, then green. Open the "SECS/GEM messages" tab to see the traffic.
2. Tick "Alarm" on a step and press Start. The run stops with status `Alarm`.
3. Press Stop during a run. The current step becomes `Canceled` and a STOP command is sent.
4. Edit steps, type a name, press Save. Restart the app and pick the recipe in the list.
5. Open the "History" tab to see past runs.

## Limits

- The equipment is a simulation, and the message model is simplified.
- Recipes have no parameters beyond name, time and an alarm flag.
- No user login, no multi-equipment support.
