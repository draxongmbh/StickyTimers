using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace StickyTimers
{
  public sealed class TimerItem : INotifyPropertyChanged
  {
    private string _text = "";
    private string _editText = "";
    private string _timerEditText = "1"; // minutes in edit mode
    private int _remainingSeconds;
    private bool _isEditing;
    private int _baseMinutes = 1; // 1..480
    private bool _isNew;

    public string Text { get => _text; set { _text = value; OnChanged(); } }
    public string EditText { get => _editText; set { _editText = value; OnChanged(); } }

    public string TimerEditText { get => _timerEditText; set { _timerEditText = value; OnChanged(); } }

    public int BaseMinutes
    {
      get => _baseMinutes;
      set { _baseMinutes = Math.Clamp(value, 1, 480); OnChanged(); }
    }

    public int RemainingSeconds
    {
      get => _remainingSeconds;
      set
      {
        var v = Math.Max(0, value);
        if (_remainingSeconds == v) return;
        _remainingSeconds = v;
        OnChanged();
        OnChanged(nameof(FormattedTime));
        OnChanged(nameof(IsExpired));
      }
    }

    public bool IsEditing
    {
      get => _isEditing;
      set { _isEditing = value; OnChanged(); OnChanged(nameof(EditIcon)); }
    }

    public bool IsNew
    {
      get => _isNew;
      set { _isNew = value; OnChanged(); }
    }

    public bool IsExpired => _remainingSeconds == 0;

    public string FormattedTime
    {
      get
      {
        int h = _remainingSeconds / 3600;
        int m = (_remainingSeconds % 3600) / 60;
        int s = _remainingSeconds % 60;
        return $"{h:D2}:{m:D2}:{s:D2}";
      }
    }

    public string EditIcon => IsEditing ? "💾" : "✏️";

    public void ResetCountdownToBase()
    {
      RemainingSeconds = BaseMinutes * 60;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
  }
}
