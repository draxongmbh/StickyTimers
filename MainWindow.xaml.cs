using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using System.Windows.Media;

namespace StickyTimers
{
  public partial class MainWindow : Window
  {
    public ObservableCollection<TimerItem> Items { get; } = new();
    private readonly DispatcherTimer _tick;
    internal bool AllowClose { get; set; } = false;

    private System.Windows.Point _dragStart;
    private TimerItem? _dragItem;

    public MainWindow()
    {
      InitializeComponent();
      DataContext = this;

      _tick = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
      _tick.Tick += (_, __) =>
      {
        foreach (var it in Items.ToList())
          if (it.RemainingSeconds > 0) it.RemainingSeconds--;
      };
      _tick.Start();
      UpdateAddNewEnabled();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => Hide();

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
      if (!AllowClose) { e.Cancel = true; Hide(); }
    }

    private void UpdateAddNewEnabled()
    {
      AddNewBtn.IsEnabled = Items.Count < 10;
      AddNewBtn.Opacity = AddNewBtn.IsEnabled ? 1.0 : 0.35;
    }

    private void AddNew(object sender, RoutedEventArgs e)
    {
      if (Items.Count >= 10) return;
      var item = new TimerItem { Text = "", EditText = "", BaseMinutes = 1, IsEditing = true, IsNew = true };
      item.ResetCountdownToBase();
      Items.Add(item);
      List.SelectedItem = item;
      UpdateAddNewEnabled();
      Show(); Activate();
      FocusTextBoxForItem(item);
    }

    private void ToggleEdit(object sender, RoutedEventArgs e)
    {
      if ((sender as FrameworkElement)?.DataContext is not TimerItem item) return;

      if (!item.IsEditing)
      {
        item.ResetCountdownToBase();
        item.EditText = item.Text;
        item.TimerEditText = item.BaseMinutes.ToString();
        item.IsEditing = true;
        FocusTextBoxForItem(item);
      }
      else
      {
        item.Text = item.EditText?.Trim() ?? "";
        if (!int.TryParse(item.TimerEditText, out var mins)) mins = item.BaseMinutes;
        mins = Math.Clamp(mins, 1, 480);
        item.BaseMinutes = mins;
        item.ResetCountdownToBase();
        item.IsEditing = false;
        item.IsNew = false;
      }
    }

    private void DeleteRow(object sender, RoutedEventArgs e)
    {
      if ((sender as FrameworkElement)?.DataContext is not TimerItem item) return;

      var container = List.ItemContainerGenerator.ContainerFromItem(item) as System.Windows.Controls.ListViewItem;
      if (container == null) { Items.Remove(item); UpdateAddNewEnabled(); return; }

      var sb = new Storyboard();
      var fade = new DoubleAnimation(1, 0, new Duration(TimeSpan.FromMilliseconds(160)));
      Storyboard.SetTarget(fade, container);
      Storyboard.SetTargetProperty(fade, new PropertyPath("Opacity"));
      sb.Children.Add(fade);
      sb.Completed += (_, __) => { Items.Remove(item); UpdateAddNewEnabled(); };
      sb.Begin();
    }

    private void DragWindow(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
      if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }

    private void CloseApp(object sender, RoutedEventArgs e) => Hide();
    private void Minimize(object sender, RoutedEventArgs e) => Hide();

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (List.SelectedItem is not TimerItem item || item.IsEditing) return;
      bool ctrl = System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.LeftCtrl)
               || System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.RightCtrl);
      bool shift = System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.LeftShift)
                || System.Windows.Input.Keyboard.IsKeyDown(System.Windows.Input.Key.RightShift);
      if (!ctrl) return;

      int delta = shift ? 3600 : 60;
      if (e.Key == System.Windows.Input.Key.Up) { item.RemainingSeconds += delta; e.Handled = true; }
      else if (e.Key == System.Windows.Input.Key.Down) { item.RemainingSeconds -= delta; e.Handled = true; }
    }

    private void TimerMinutes_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
    {
      e.Handled = !IsAllDigits(e.Text);
    }

    private void TimerMinutes_OnPaste(object sender, DataObjectPastingEventArgs e)
    {
      if (e.DataObject.GetDataPresent(typeof(string)))
      {
        var text = (string)e.DataObject.GetData(typeof(string))!;
        if (!IsAllDigits(text)) e.CancelCommand();
      }
      else e.CancelCommand();
    }

    private static bool IsAllDigits(string s)
    {
      for (int i = 0; i < s.Length; i++) if (s[i] < '0' || s[i] > '9') return false;
      return s.Length > 0;
    }

    private void List_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
      _dragStart = e.GetPosition(null);
      var element = e.OriginalSource as System.Windows.DependencyObject;
      while (element != null && element is not System.Windows.Controls.ListViewItem)
        element = System.Windows.Media.VisualTreeHelper.GetParent(element);

      if (element is System.Windows.Controls.ListViewItem lvi)
        _dragItem = (TimerItem)List.ItemContainerGenerator.ItemFromContainer(lvi);
      else
        _dragItem = null;
    }

    private void List_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
      if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed || _dragItem == null) return;

      var pos = e.GetPosition(null);
      if (Math.Abs(pos.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
          Math.Abs(pos.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;

      System.Windows.DragDrop.DoDragDrop(List, _dragItem, System.Windows.DragDropEffects.Move);
    }

    private void List_DragOver(object sender, System.Windows.DragEventArgs e)
    {
      if (!e.Data.GetDataPresent(typeof(TimerItem))) { e.Effects = System.Windows.DragDropEffects.None; e.Handled = true; return; }
      e.Effects = System.Windows.DragDropEffects.Move;
      e.Handled = true;
    }

    private void List_Drop(object sender, System.Windows.DragEventArgs e)
    {
      if (!e.Data.GetDataPresent(typeof(TimerItem))) return;
      var sourceItem = (TimerItem)e.Data.GetData(typeof(TimerItem))!;
      var target = GetItemAtCurrentPosition(e.GetPosition);

      if (target == null || target == sourceItem)
      {
        MoveItem(sourceItem, Items.Count - 1);
        return;
      }

      int from = Items.IndexOf(sourceItem);
      int to = Items.IndexOf(target);

      if (from == to) return;

      var container = (System.Windows.Controls.ListViewItem)List.ItemContainerGenerator.ContainerFromItem(target);
      var rel = e.GetPosition(container);
      if (rel.Y > container.ActualHeight / 2) to++;

      MoveItem(sourceItem, to);
    }

    private TimerItem? GetItemAtCurrentPosition(Func<System.Windows.IInputElement, System.Windows.Point> getPos)
    {
      for (int i = 0; i < Items.Count; i++)
      {
        var lvi = (System.Windows.Controls.ListViewItem?)List.ItemContainerGenerator.ContainerFromIndex(i);
        if (lvi == null) continue;
        var bounds = new System.Windows.Rect(lvi.TranslatePoint(new System.Windows.Point(0, 0), List),
                                             new System.Windows.Size(lvi.ActualWidth, lvi.ActualHeight));
        var p = getPos(List);
        if (bounds.Contains(p)) return (TimerItem)List.Items[i];
      }
      return null;
    }

    private void MoveItem(TimerItem item, int targetIndex)
    {
      int from = Items.IndexOf(item);
      if (from < 0) return;

      targetIndex = Math.Max(0, Math.Min(targetIndex, Items.Count - 1));
      if (from == targetIndex) return;

      Items.RemoveAt(from);
      if (targetIndex > from) targetIndex--;
      Items.Insert(targetIndex, item);
      List.SelectedItem = null;
    }

    private void Editor_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (sender is not FrameworkElement fe || fe.DataContext is not TimerItem item) return;

      if (e.Key == System.Windows.Input.Key.Return || e.Key == System.Windows.Input.Key.Enter)
      {
        item.Text = item.EditText?.Trim() ?? "";
        if (!int.TryParse(item.TimerEditText, out var mins)) mins = item.BaseMinutes;
        mins = Math.Clamp(mins, 1, 480);
        item.BaseMinutes = mins;
        item.ResetCountdownToBase();
        item.IsEditing = false;
        item.IsNew = false;
        e.Handled = true;
      }
      else if (e.Key == System.Windows.Input.Key.Escape)
      {
        if (item.IsNew)
        {
          Items.Remove(item);
          UpdateAddNewEnabled();
        }
        else
        {
          item.EditText = item.Text;
          item.TimerEditText = item.BaseMinutes.ToString();
          item.IsEditing = false;
        }
        e.Handled = true;
      }
    }

    private void MinutesEditor_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
      if (sender is not FrameworkElement fe || fe.DataContext is not TimerItem item) return;

      if (e.Key == System.Windows.Input.Key.Return || e.Key == System.Windows.Input.Key.Enter)
      {
        item.Text = item.EditText?.Trim() ?? "";
        if (!int.TryParse(item.TimerEditText, out var mins)) mins = item.BaseMinutes;
        mins = Math.Clamp(mins, 1, 480);
        item.BaseMinutes = mins;
        item.ResetCountdownToBase();
        item.IsEditing = false;
        item.IsNew = false;
        e.Handled = true;
      }
      else if (e.Key == System.Windows.Input.Key.Escape)
      {
        if (item.IsNew)
        {
          Items.Remove(item);
          UpdateAddNewEnabled();
        }
        else
        {
          item.TimerEditText = item.BaseMinutes.ToString();
          item.IsEditing = false;
        }
        e.Handled = true;
      }
    }

    private void FocusTextBoxForItem(TimerItem item)
    {
      Dispatcher.BeginInvoke(new Action(() =>
      {
        var container = List.ItemContainerGenerator.ContainerFromItem(item) as System.Windows.Controls.ListViewItem;
        if (container == null) return;
        var textBox = FindVisualChild<System.Windows.Controls.TextBox>(container);
        textBox?.Focus();
        textBox?.SelectAll();
      }), DispatcherPriority.ApplicationIdle);
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
      for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
      {
        var child = VisualTreeHelper.GetChild(parent, i);
        if (child is T tChild)
          return tChild;
        var result = FindVisualChild<T>(child);
        if (result != null)
          return result;
      }
      return null;
    }
  }

  public sealed class InverseBooleanToVisibilityConverter : System.Windows.Data.IValueConverter
  {
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      => value is bool b && b ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
      => (value is System.Windows.Visibility v) && v != System.Windows.Visibility.Visible;
  }
}
