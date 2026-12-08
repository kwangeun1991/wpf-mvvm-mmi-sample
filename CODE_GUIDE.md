# Code Guide (v2)

How the app works, for reading and for interviews.

## 1. Big picture

```
View (MainWindow.xaml) <-binding-> MainViewModel --> JobItem (Model)
                                        |
                                        +--> IEquipmentService --> SecsGemEquipmentService --> SimulatedEquipment
                                        +--> IRecipeRepository --> SqliteRecipeRepository
```

| Part | Job | Knows about |
|---|---|---|
| View | Draws the screen | Binding names only |
| ViewModel | Holds screen state and commands | Two interfaces, not their implementations |
| Model | Steps, records, messages | Nothing else |
| Services | Equipment and storage | Models |

`MainWindow.xaml.cs` is the only place that picks the implementations.

## 2. Files

### ViewModels
- `ViewModelBase.SetProperty`: stores a value and raises `PropertyChanged`. WPF refreshes the bound control.
- `RelayCommand`, `AsyncRelayCommand`: turn methods into `ICommand` for buttons. The async one blocks double clicks.
- `MainViewModel`:
  - `Jobs`: the steps in the grid. `Logs`, `SecsLog`, `History`, `RecipeNames`: lists for the screen.
  - Recipe editing: `AddStep`, `RemoveStep`, `MoveStep`, `SaveRecipe`, `LoadRecipe`.
  - `ValidateRecipe`: needs at least one step, a name per step, time 0 to 600000 ms.
  - `RunAllAsync`: validates, resets statuses, runs steps one by one, stops on Stop (Canceled) or on an error (Failed), and always writes a history record in `finally`.

### Models
- `JobItem`: one step. Name, time and alarm flag are editable and raise `PropertyChanged`.
- `RecipeStep`: the stored form of a step. `RunRecord`: one history line.
- `SecsMessage`: stream, function, description and named items. `Code` gives text like `S2F41`.

### Services: storage
- `IRecipeRepository`: names, load, save, add history, get history.
- `SqliteRecipeRepository`:
  - Tables: `Recipes`, `RecipeSteps` (with `Position` to keep order), `RunHistory`.
  - All values go through parameters (`$name`), so quotes in names cannot break SQL.
  - Save runs in one transaction: delete old steps, insert new steps.

### Services: equipment
- `IEquipmentService`: `RunJobAsync(job, cancellationToken)`.
- `SecsGemEquipmentService` (host side) for one job:
  1. Send `S2F41` START.
  2. Read replies from the equipment: `S2F42` ack, `S6F11` events (host answers `S6F12`), `S5F1` alarm (host answers `S5F2`, then throws `EquipmentAlarmException`).
  3. On cancel: send `S2F41` STOP, then rethrow.
  4. Reports every message through the `Traffic` event.
- `SimulatedEquipment` (equipment side): an `async IAsyncEnumerable` that yields the replies. It waits the step time with `Task.Delay`, then yields a completion event or an alarm.
- `ITrafficSource`: lets the ViewModel show the message log without knowing the concrete service.

## 3. Flow when Start is pressed

```
Start -> RunAllAsync -> validate -> for each step: RunJobAsync
  -> S2F41 / S2F42 / S6F11 ... messages appear in the SECS/GEM tab
  -> job.Status changes -> row color changes
  -> finally: history record saved to SQLite -> History tab updated
```

## 4. Tests (xUnit)

Run `dotnet test WpfMvvmSample.Tests`.

| File | What it checks |
|---|---|
| `MainViewModelTests.cs` | Default recipe, run, alarm, stop, reset, log order, validation, add/remove/move, save/load, history |
| `SecsGemTests.cs` | Message flow, alarm and ack, cancel sends STOP, unknown command, unknown message, message text |
| `SqliteRecipeRepositoryTests.cs` | Round trip, replace, missing recipe, sorted names, reopen, quote safety, history order and limit |
| `JobItemTests.cs` | `PropertyChanged` rules |
| `TestDoubles.cs` | Instant, blocking and in-memory fakes |

## 5. Interview Q&A

**Why MVVM?** The screen and the logic are separate, so the logic is testable without a window.

**Why interfaces for equipment and storage?** To swap a real SECS/GEM driver or another database in without touching the ViewModel, and to use fakes in tests.

**How does Stop work?** `CancellationToken`. Cancel makes the awaiting `Task.Delay` throw. The host sends STOP to the equipment and rethrows. The ViewModel marks the step Canceled.

**How is the alarm handled?** The equipment yields `S5F1`. The host acknowledges with `S5F2` and throws `EquipmentAlarmException`. The ViewModel marks the step Failed and stops the run.

**Is this real SECS/GEM?** No. It is a simplified model of the message flow (stream, function, acks, events, alarms). Real SECS/GEM uses binary SECS-II data over HSMS (TCP) or SECS-I (serial), plus state machines and connection handling. I would use a library for that.

**How do you prevent SQL injection?** Parameterized queries. There is a test with a malicious recipe name.

**What would you do next?** A real SECS/GEM library, recipe parameters, user roles, and an AI helper that reads alarm logs and suggests causes.

**You have no C# work experience. How did you build this?** I used an AI coding agent for the first draft, then read each file, ran it, tested it, and can explain every part. I use the same method for new languages at work.
