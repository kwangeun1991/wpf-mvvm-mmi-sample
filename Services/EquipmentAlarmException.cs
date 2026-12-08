namespace WpfMvvmSample.Services;

/// <summary>Raised when the equipment reports an alarm (S5F1) during a job.</summary>
public sealed class EquipmentAlarmException : Exception
{
    public EquipmentAlarmException(string alarmId, string text)
        : base($"Alarm {alarmId}: {text}")
    {
        AlarmId = alarmId;
    }

    public string AlarmId { get; }
}
