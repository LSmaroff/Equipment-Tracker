using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;

namespace EquipmentTracking.App.Views;

public partial class DashboardView : UserControl
{
    private readonly RecordCodeService _recordCodes = new();
    private Window? _hostWindow;
    private DashboardViewModel? _viewModel;
    private bool _pendingExactRecordSearch;
    private string? _pendingRecordId;
    private bool _searchCommandInFlight;
    private bool _selectAllWhenSearchCompletes;
    private string? _submittedRecordId;

    public DashboardView()
    {
        InitializeComponent();
        DataContextChanged += DashboardView_OnDataContextChanged;
        Loaded += DashboardView_OnLoaded;
        Unloaded += DashboardView_OnUnloaded;
    }

    private void DashboardView_OnDataContextChanged(
        object sender,
        DependencyPropertyChangedEventArgs e)
    {
        if (IsLoaded)
        {
            AttachViewModel(e.NewValue as DashboardViewModel);
        }
    }

    private void DashboardView_OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachViewModel(DataContext as DashboardViewModel);

        var hostWindow = Window.GetWindow(this);
        if (ReferenceEquals(_hostWindow, hostWindow))
        {
            return;
        }

        DetachHostWindow();
        _hostWindow = hostWindow;
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewTextInput += HostWindow_OnPreviewTextInput;
        }
    }

    private void DashboardView_OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachHostWindow();
        DetachViewModel();
        _pendingExactRecordSearch = false;
        _pendingRecordId = null;
        _searchCommandInFlight = false;
        _selectAllWhenSearchCompletes = false;
    }

    private void AttachViewModel(DashboardViewModel? viewModel)
    {
        if (ReferenceEquals(_viewModel, viewModel))
        {
            return;
        }

        DetachViewModel();
        _viewModel = viewModel;
        if (_viewModel is not null)
        {
            _viewModel.SearchCommand.CanExecuteChanged += SearchCommand_OnCanExecuteChanged;
            _viewModel.PropertyChanged += ViewModel_OnPropertyChanged;
            UpdateScopeColumns();
        }
    }

    private void ViewModel_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardViewModel.IsArchiveView))
        {
            UpdateScopeColumns();
        }
    }

    private void UpdateScopeColumns()
    {
        var archive = _viewModel?.IsArchiveView == true;
        ClosedColumn.Visibility = archive ? Visibility.Visible : Visibility.Collapsed;
        DaysOpenColumn.Visibility = archive ? Visibility.Collapsed : Visibility.Visible;
    }

    private void DetachViewModel()
    {
        if (_viewModel is not null)
        {
            _viewModel.SearchCommand.CanExecuteChanged -= SearchCommand_OnCanExecuteChanged;
            _viewModel.PropertyChanged -= ViewModel_OnPropertyChanged;
            _viewModel = null;
        }
    }

    private void DetachHostWindow()
    {
        if (_hostWindow is not null)
        {
            _hostWindow.PreviewTextInput -= HostWindow_OnPreviewTextInput;
            _hostWindow = null;
        }
    }

    private void HostWindow_OnPreviewTextInput(
        object sender,
        TextCompositionEventArgs e)
    {
        var focusedControlOwnsTextInput =
            TransactionSearchBox.IsKeyboardFocusWithin ||
            Keyboard.FocusedElement is TextBoxBase or PasswordBox or ComboBox or ComboBoxItem;
        var commandModifierPressed =
            (Keyboard.Modifiers &
             (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) !=
            ModifierKeys.None;
        if (!DashboardSearchInputRouter.TryCreateInitialQuery(
                e.Text,
                commandModifierPressed,
                focusedControlOwnsTextInput,
                out var initialQuery))
        {
            return;
        }

        if (!TransactionSearchBox.Focus())
        {
            return;
        }

        Keyboard.Focus(TransactionSearchBox);
        if (!TransactionSearchBox.IsKeyboardFocusWithin)
        {
            return;
        }

        // An off-box keystroke starts a fresh query. This prevents an old manual
        // query or prior QR code from being prefixed to the next scanner value.
        // SetCurrentValue preserves the XAML BindingExpression. Assigning Text
        // directly would replace the binding and leave SearchCommand reading a
        // stale view-model query after the focus transfer.
        TransactionSearchBox.SetCurrentValue(TextBox.TextProperty, initialQuery);
        TransactionSearchBox.CaretIndex = initialQuery.Length;
        e.Handled = true;
    }

    private void TransactionSearchBox_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox textBox)
        {
            return;
        }

        if (!_recordCodes.TryParse(textBox.Text, out var recordId))
        {
            // If a valid scan was waiting for a busy refresh/search, editing or
            // replacing that code cancels the deferred lookup. Never execute a
            // stale scanner request after the visible query has changed.
            _pendingExactRecordSearch = false;
            _pendingRecordId = null;
            return;
        }

        // TextChanged can run before the binding listener. Commit the full scanner
        // payload before SearchCommand reads SearchQuery.
        textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        if (_searchCommandInFlight &&
            string.Equals(recordId, _submittedRecordId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _pendingExactRecordSearch = true;
        _pendingRecordId = recordId;
        TryExecutePendingExactRecordSearch();
    }

    private void TransactionSearchBox_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_viewModel?.ClearSearchCommand.CanExecute(null) == true)
            {
                ClearPendingSearchState();
                _viewModel.ClearSearchCommand.Execute(null);
                e.Handled = true;
            }

            return;
        }

        if (e.Key != Key.Enter)
        {
            return;
        }

        e.Handled = true;
        if (sender is TextBox textBox)
        {
            textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        ExecuteSearch(selectAllWhenComplete: true);
    }

    private DataGridRow? RowFromEvent(RoutedEventArgs e) =>
        ItemsControl.ContainerFromElement(TransactionGrid, e.OriginalSource as DependencyObject) as DataGridRow;

    private void TransactionGrid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Rows only; double-clicking a column header still just sorts.
        if (RowFromEvent(e) is null || _viewModel?.DocumentsCommand.CanExecute(null) != true)
        {
            return;
        }

        e.Handled = true;
        _viewModel.DocumentsCommand.Execute(null);
    }

    private void TransactionGrid_OnPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Right-click acts on the row under the pointer, so select it first.
        if (RowFromEvent(e) is { } row)
        {
            TransactionGrid.SelectedItem = row.Item;
        }
    }

    private void TransactionGrid_OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter ||
            Keyboard.Modifiers != ModifierKeys.None ||
            _viewModel?.OpenSelectedPdfCommand.CanExecute(null) != true)
        {
            return;
        }

        e.Handled = true;
        _viewModel.OpenSelectedPdfCommand.Execute(null);
    }

    private void CopyTransactionId_OnClick(object sender, RoutedEventArgs e)
    {
        var id = _viewModel?.SelectedTransaction?.TransactionId;
        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        try
        {
            Clipboard.SetText(id);
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // The clipboard can be briefly locked by another program; copying is optional.
        }
    }

    private void ClearSearchButton_OnClick(object sender, RoutedEventArgs e)
    {
        ClearPendingSearchState();
        TransactionSearchBox.Focus();
        Keyboard.Focus(TransactionSearchBox);
    }

    private void ClearPendingSearchState()
    {
        // A cleared box must never run a queued scan or select-all afterwards.
        _pendingExactRecordSearch = false;
        _pendingRecordId = null;
        _selectAllWhenSearchCompletes = false;
    }

    private void TryExecutePendingExactRecordSearch()
    {
        if (!_pendingExactRecordSearch ||
            _viewModel is null ||
            !_viewModel.SearchCommand.CanExecute(null))
        {
            return;
        }

        _pendingExactRecordSearch = false;
        _submittedRecordId = _pendingRecordId;
        _pendingRecordId = null;
        ExecuteSearch(selectAllWhenComplete: true);
    }

    private bool ExecuteSearch(bool selectAllWhenComplete)
    {
        if (_viewModel is null || !_viewModel.SearchCommand.CanExecute(null))
        {
            return false;
        }

        _searchCommandInFlight = true;
        _selectAllWhenSearchCompletes = selectAllWhenComplete;
        _viewModel.SearchCommand.Execute(null);
        return true;
    }

    private void SearchCommand_OnCanExecuteChanged(object? sender, EventArgs e)
    {
        if (_viewModel is null || !_viewModel.SearchCommand.CanExecute(null))
        {
            return;
        }

        _searchCommandInFlight = false;
        if (_pendingExactRecordSearch)
        {
            TryExecutePendingExactRecordSearch();
            return;
        }

        if (!_selectAllWhenSearchCompletes)
        {
            return;
        }

        _selectAllWhenSearchCompletes = false;
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            new Action(() =>
            {
                if (TransactionSearchBox.IsKeyboardFocusWithin)
                {
                    TransactionSearchBox.SelectAll();
                }
            }));
    }
}
