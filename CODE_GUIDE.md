# Code Guide

A walkthrough of how the app works, for reading and for interviews.

## 1. MVVM in one picture

```
View (MainWindow.xaml)  <--binding-->  ViewModel (MainViewModel)  --uses-->  Model (JobItem)
                                              |
                                              +--uses--> IEquipmentService (FakeEquipmentService)
```

| Part | Job | Knows about |
|---|---|---|
| View | Draws the screen | Only binding names |
| ViewModel | Holds screen state and commands | Model, service interface |
| Model | One recipe step and its status | Nothing else |
| Service | Talks to the equipment | Model |

The View never calls the equipment. The ViewModel never touches buttons.

## 2. File by file

### ViewModels/ViewModelBase.cs
`SetProperty` stores a new value and raises `PropertyChanged`. WPF listens to this event and refreshes the bound control.
`[CallerMemberName]` fills in the property name automatically.

### ViewModels/RelayCommand.cs
A button needs an `ICommand`. `RelayCommand` wraps a method into one.
- `CanExecute` decides if the button is enabled.
- `AsyncRelayCommand` sets `_isRunning` while the task runs, so a second click is blocked.
- It hooks `CommandManager.RequerySuggested` so WPF re-checks `CanExecute` on its own.

### Models/JobItem.cs
One recipe step with `Name`, `DurationMs`, and `Status`.
`Status` raises `PropertyChanged`, so the list row changes color when the status changes.

### Services/IEquipmentService.cs and FakeEquipmentService.cs
The interface has one method: `RunJobAsync(job, cancellationToken)`.
The fake version waits with `Task.Delay` and throws when `SimulateError` is true.
A real SECS/GEM driver would implement the same interface. The ViewModel stays unchanged.

### ViewModels/MainViewModel.cs
- `Jobs` and `Logs` are `ObservableCollection`, so adding or removing items updates the list.
- `Reset` builds the recipe. With `IncludeAlarmJob`, it adds a step that fails.
- `RunAllAsync` runs steps one by one:
  1. Create a `CancellationTokenSource`.
  2. For each step: set `Running`, await the service, set `Done`.
  3. `OperationCanceledException` means Stop was pressed: set `Canceled`, stop.
  4. Any other exception means an alarm: set `Failed`, stop.
  5. `finally` always resets `IsRunning` and disposes the token source.
- `StopCommand` calls `_cts.Cancel()`. The running `Task.Delay` throws at once.

### Views/MainWindow.xaml
- `Command="{Binding StartCommand}"`: the button calls the ViewModel.
- `ItemsSource="{Binding Jobs}"`: the list shows the collection.
- `DataTrigger` on `Status`: picks the text color. No code-behind needed.

### Views/MainWindow.xaml.cs
Creates the ViewModel and sets it as `DataContext`. This is the only place that chooses `FakeEquipmentService`.

## 3. Flow when Start is pressed

```
Click Start
  -> AsyncRelayCommand.Execute
  -> MainViewModel.RunAllAsync
  -> for each job: IEquipmentService.RunJobAsync
  -> job.Status changes -> PropertyChanged -> row color changes
  -> Logs.Insert -> log list updates
```

## 4. Interview Q&A

**Why MVVM?**
The screen and the logic are separated, so the logic can be tested without a window, and the UI can change without touching the logic.

**Why an interface for the equipment?**
So the fake driver can be swapped for a real one (for example SECS/GEM), and so tests can use a mock.

**How does Stop work?**
`CancellationToken`. Stop calls `Cancel()`, the awaiting call throws `OperationCanceledException`, and the ViewModel marks the step as canceled.

**Why `AsyncRelayCommand` instead of `async void` in a click handler?**
It blocks double execution and keeps the button state in sync with the running state.

**Why `ObservableCollection`?**
It raises change events when items are added or removed. A plain `List` would not update the screen.

**What would you do next?**
Unit tests for `MainViewModel` with a mock service, SQLite for recipes, and a real SECS/GEM driver.

**You have no C# work experience. How did you build this?**
I used an AI coding agent for the first draft, then read each file, ran it, and can explain every part. I use the same method for new languages at work.
