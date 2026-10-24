using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.Views;

namespace EquipmentTracking.App.ViewModels;

public sealed class DashboardViewModel : ObservableObject
{
    private static readonly string[] ChartPalette =
    [
        "#4E79A7", "#F28E2B", "#59A14F", "#E15759", "#76B7B2",
        "#B07AA1", "#EDC948", "#9C755F", "#FF9DA7", "#7F8C8D"
    ];

    public const string AllRecordsFilter = "All records";
    public const string ReadyForPickupFilter = "Ready for pickup";
    public const string OldFilter = "15+ days in shop";
    public const string TooOldFilter = "29+ days in shop";

    private readonly DatabaseService _database;
    private readonly SettingsService _settings;
    private readonly TransactionWorkflowService _workflow;
    private readonly AdobeService _adobe;
    private readonly PrintJobService _printJobs;
    private readonly TransactionDocumentService _documents;
    private readonly RecordCodeService _recordCodes;
    private readonly StatusService _status;
    private readonly FileLogger _logger;
    private int _activeDeviceCount;
    private int _returnedTodayCount;
    private int _activeTransactionCount;
    private int _archivedTransactionCount;
    private RecentTransactionItem? _selectedTransaction;
    private string _searchQuery = string.Empty;
    private string _selectedChartMetric = "Status";
    private string _selectedTransactionScope = "Active 1297s";
    private string _selectedQuickFilter = AllRecordsFilter;
    private string? _selectedSavedSearch;
    private string _appliedQuery = string.Empty;
    private DashboardRecordFilter _appliedFilter = DashboardRecordFilter.All;
    private CancellationTokenSource? _liveSearchCts;
    private int _loadVersion;
    private bool _liveSearchDeferred;
    private bool _isChartCollapsed;
    private bool _isBusy;

    public DashboardViewModel(
        DatabaseService database,
        TransactionWorkflowService workflow,
        AdobeService adobe,
        PrintJobService printJobs,
        RecordCodeService recordCodes,
        StatusService status,
        FileLogger logger,
        TransactionDocumentService documents,
        SettingsService settings)
    {
        _database = database;
        _settings = settings;
        _workflow = workflow;
        _adobe = adobe;
        _printJobs = printJobs;
        _documents = documents;
        _recordCodes = recordCodes;
        _status = status;
        _logger = logger;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsBusy);
        OpenSelectedPdfCommand = new AsyncRelayCommand(OpenSelectedPdfAsync, () => !IsBusy && SelectedTransaction is not null);
        PrintTwoCopiesCommand = new AsyncRelayCommand(
            PrintTwoCopiesAsync,
            () => !IsBusy && SelectedTransaction is not null);
        CloseoutSelectedCommand = new AsyncRelayCommand(
            CloseoutSelectedAsync,
            () => !IsBusy && !IsArchiveView);
        PartialPickupCommand = new AsyncRelayCommand(PartialPickupSelectedAsync,
            () => !IsBusy && !IsArchiveView && SelectedTransaction is { IsArchived: false });
        DocumentsCommand = new AsyncRelayCommand(ShowDocumentsAsync,
            () => !IsBusy && SelectedTransaction is not null);
        ClearSearchCommand = new RelayCommand(ClearSearch, () => HasSearchQuery);
        SaveSearchCommand = new AsyncRelayCommand(SaveCurrentSearchAsync, CanSaveCurrentSearch);
        RemoveSavedSearchCommand = new AsyncRelayCommand(
            RemoveSelectedSavedSearchAsync,
            () => SelectedSavedSearch is not null);
        ToggleChartCommand = new AsyncRelayCommand(ToggleChartAsync);
        _isChartCollapsed = _settings.Current.DashboardChartCollapsed;
        ReloadSavedSearches();
    }

    public IReadOnlyList<string> TransactionScopes { get; } = ["Active 1297s", "Archive"];
    public IReadOnlyList<string> QuickFilters { get; } = [AllRecordsFilter, ReadyForPickupFilter, OldFilter, TooOldFilter];
    public ObservableCollection<string> SavedSearches { get; } = [];
    public RelayCommand ClearSearchCommand { get; }
    public AsyncRelayCommand SaveSearchCommand { get; }
    public AsyncRelayCommand RemoveSavedSearchCommand { get; }
    public AsyncRelayCommand ToggleChartCommand { get; }

    // Technicians can fold away Device distribution so the 1297 table gets the
    // full width; the choice is saved with this workstation's settings.
    public bool IsChartCollapsed
    {
        get => _isChartCollapsed;
        private set
        {
            if (SetProperty(ref _isChartCollapsed, value))
            {
                OnPropertyChanged(nameof(IsChartVisible));
            }
        }
    }

    public bool IsChartVisible => !IsChartCollapsed;

    // Suggested next step for the selected record (shown above the table). It
    // only points at existing commands and their shortcuts; nothing runs on its own.
    public bool HasNextStep => SelectedTransaction is not null;

    public string NextStepMessage
    {
        get
        {
            var selected = SelectedTransaction;
            if (selected is null)
            {
                return string.Empty;
            }

            if (selected.IsArchived)
            {
                return $"Ticket {selected.TicketNumber} is archived. Its intake, pickup, and closeout copies are under Documents.";
            }

            var ready = selected.ReadyForPickupCount;
            var outstanding = selected.OutstandingDeviceCount;
            if (ready == 0)
            {
                return $"Ticket {selected.TicketNumber}: no devices are ready for pickup yet ({outstanding} still in work).";
            }

            return ready >= outstanding
                ? $"Ticket {selected.TicketNumber}: all {outstanding} remaining device(s) are ready for pickup. Use Close out (Alt+C) instead for a full closeout."
                : $"Ticket {selected.TicketNumber}: {ready} of {outstanding} remaining device(s) are ready for pickup.";
        }
    }

    public AsyncRelayCommand? NextStepCommand => SelectedTransaction switch
    {
        null => null,
        { IsArchived: true } => DocumentsCommand,
        { ReadyForPickupCount: > 0 } => PartialPickupCommand,
        _ => null
    };

    public string NextStepActionLabel => NextStepCommand == DocumentsCommand
        ? "Documents (Alt+D)"
        : NextStepCommand == PartialPickupCommand ? "Start pickup (Alt+S)" : string.Empty;

    public bool HasNextStepAction => NextStepCommand is not null;

    private async Task ToggleChartAsync()
    {
        var collapsed = !IsChartCollapsed;
        IsChartCollapsed = collapsed;
        try
        {
            var updated = _settings.Current.Clone();
            updated.DashboardChartCollapsed = collapsed;
            await _settings.SaveAsync(updated);
        }
        catch (Exception ex)
        {
            // The panel still toggles for this session; only the remembered choice failed.
            _logger.Warning($"Dashboard chart preference could not be saved: {ex.GetType().Name}.");
        }
    }

    // The pause after the last keystroke before Dashboard reloads. Keeping this
    // short feels live while preventing one database query per scanner character.
    public TimeSpan LiveSearchDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    // The most recently started live search; exposed so tests can await it.
    public Task LiveSearchTask { get; private set; } = Task.CompletedTask;
    public IReadOnlyList<string> ChartMetrics { get; } = ["Model", "Customer", "Status"];
    public ObservableCollection<RecentTransactionItem> Transactions { get; } = [];
    public ObservableCollection<PieChartSlice> ChartSlices { get; } = [];
    public AsyncRelayCommand RefreshCommand { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand OpenSelectedPdfCommand { get; }
    public AsyncRelayCommand PrintTwoCopiesCommand { get; }
    public AsyncRelayCommand CloseoutSelectedCommand { get; }
    public AsyncRelayCommand PartialPickupCommand { get; }
    public AsyncRelayCommand DocumentsCommand { get; }

    public int ActiveDeviceCount { get => _activeDeviceCount; private set => SetProperty(ref _activeDeviceCount, value); }
    public int ReturnedTodayCount { get => _returnedTodayCount; private set => SetProperty(ref _returnedTodayCount, value); }
    public int ActiveTransactionCount
    {
        get => _activeTransactionCount;
        private set
        {
            if (SetProperty(ref _activeTransactionCount, value)) OnPropertyChanged(nameof(ResultCountText));
        }
    }

    public int ArchivedTransactionCount
    {
        get => _archivedTransactionCount;
        private set
        {
            if (SetProperty(ref _archivedTransactionCount, value)) OnPropertyChanged(nameof(ResultCountText));
        }
    }

    public bool HasTransactions => Transactions.Count > 0;
    public bool HasNoTransactions => !HasTransactions;
    public bool HasChartData => ChartSlices.Any(slice => slice.Value > 0);
    public bool HasNoChartData => !HasChartData;

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (!SetProperty(ref _searchQuery, value ?? string.Empty))
            {
                return;
            }

            OnPropertyChanged(nameof(HasSearchQuery));
            if (_selectedSavedSearch is not null &&
                !string.Equals(_selectedSavedSearch, _searchQuery.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                _selectedSavedSearch = null;
                OnPropertyChanged(nameof(SelectedSavedSearch));
                RemoveSavedSearchCommand.RaiseCanExecuteChanged();
            }

            ClearSearchCommand.RaiseCanExecuteChanged();
            SaveSearchCommand.RaiseCanExecuteChanged();
            ScheduleLiveSearch();
        }
    }

    public bool HasSearchQuery => SearchQuery.Length > 0;

    public string SelectedQuickFilter
    {
        get => _selectedQuickFilter;
        set
        {
            var normalized = QuickFilters.FirstOrDefault(filter =>
                string.Equals(filter, value, StringComparison.OrdinalIgnoreCase)) ?? AllRecordsFilter;
            if (SetProperty(ref _selectedQuickFilter, normalized))
            {
                CancelPendingLiveSearch();
                StartLiveSearch(TimeSpan.Zero);
            }
        }
    }

    // Ready-for-pickup and age filters only describe open records, so Archive always shows all.
    public bool IsQuickFilterEnabled => !IsArchiveView;

    public string QuickFilterDescription =>
        "Ready for pickup: active 1297s with at least one device ready. " +
        $"{OldFilter} / {TooOldFilter}: active 1297s open at least that many days, oldest first.";

    public string? SelectedSavedSearch
    {
        get => _selectedSavedSearch;
        set
        {
            if (!SetProperty(ref _selectedSavedSearch, value))
            {
                return;
            }

            RemoveSavedSearchCommand.RaiseCanExecuteChanged();
            if (value is not null)
            {
                SearchQuery = value;
            }
        }
    }

    public string ResultCountText
    {
        get
        {
            var shown = Transactions.Count;
            var total = Math.Max(shown, IsArchiveView ? ArchivedTransactionCount : ActiveTransactionCount);
            var noun = total == 1 ? "record" : "records";
            // Also show "of M" when the load limit hides older records.
            return _appliedQuery.Length > 0 || _appliedFilter != DashboardRecordFilter.All || shown < total
                ? $"{shown} of {total} {noun}"
                : $"{shown} {(shown == 1 ? "record" : "records")}";
        }
    }

    private DashboardRecordFilter EffectiveRecordFilter => IsArchiveView
        ? DashboardRecordFilter.All
        : SelectedQuickFilter switch
        {
            ReadyForPickupFilter => DashboardRecordFilter.ReadyForPickup,
            OldFilter => DashboardRecordFilter.Old,
            TooOldFilter => DashboardRecordFilter.TooOld,
            _ => DashboardRecordFilter.All
        };

    public string SelectedTransactionScope
    {
        get => _selectedTransactionScope;
        set
        {
            if (SetProperty(ref _selectedTransactionScope, value ?? "Active 1297s"))
            {
                OnPropertyChanged(nameof(IsArchiveView));
                OnPropertyChanged(nameof(CloseoutAvailabilityMessage));
                CloseoutSelectedCommand.RaiseCanExecuteChanged();
                PartialPickupCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(IsQuickFilterEnabled));
                CancelPendingLiveSearch();
                StartLiveSearch(TimeSpan.Zero);
            }
        }
    }

    public bool IsArchiveView => string.Equals(SelectedTransactionScope, "Archive", StringComparison.OrdinalIgnoreCase);

    public string CloseoutAvailabilityMessage
    {
        get
        {
            if (IsBusy)
            {
                return "Please wait for the current dashboard operation to finish.";
            }

            if (IsArchiveView)
            {
                return "Archived 1297s are already closed and cannot be closed out again.";
            }

            if (SelectedTransaction is null)
            {
                return "Select an active 1297 row for a pickup or full closeout. Documents are available for active and archived records.";
            }

            if (SelectedTransaction.IsArchived)
            {
                return "The selected 1297 is already archived.";
            }

            return $"Ticket {SelectedTransaction.TicketNumber}: choose Partial pickup to collect selected devices with a signed copy.";
        }
    }

    public string PrintAvailabilityMessage
    {
        get
        {
            if (IsBusy)
            {
                return "Please wait for the current dashboard operation to finish.";
            }

            return SelectedTransaction is null
                ? "Select an active or archived 1297 row to print two copies on one US Letter sheet."
                : $"Print two copies of ticket {SelectedTransaction.TicketNumber} on one US Letter sheet.";
        }
    }

    public string SelectedChartMetric
    {
        get => _selectedChartMetric;
        set
        {
            if (SetProperty(ref _selectedChartMetric, value ?? "Status"))
            {
                _ = RefreshChartAsync();
            }
        }
    }

    public RecentTransactionItem? SelectedTransaction
    {
        get => _selectedTransaction;
        set
        {
            if (SetProperty(ref _selectedTransaction, value))
            {
                OpenSelectedPdfCommand.RaiseCanExecuteChanged();
                PrintTwoCopiesCommand.RaiseCanExecuteChanged();
                CloseoutSelectedCommand.RaiseCanExecuteChanged();
                PartialPickupCommand.RaiseCanExecuteChanged();
                DocumentsCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(CloseoutAvailabilityMessage));
                OnPropertyChanged(nameof(PrintAvailabilityMessage));
                OnPropertyChanged(nameof(HasNextStep));
                OnPropertyChanged(nameof(NextStepMessage));
                OnPropertyChanged(nameof(NextStepCommand));
                OnPropertyChanged(nameof(NextStepActionLabel));
                OnPropertyChanged(nameof(HasNextStepAction));
            }
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                OpenSelectedPdfCommand.RaiseCanExecuteChanged();
                SearchCommand.RaiseCanExecuteChanged();
                PrintTwoCopiesCommand.RaiseCanExecuteChanged();
                CloseoutSelectedCommand.RaiseCanExecuteChanged();
                PartialPickupCommand.RaiseCanExecuteChanged();
                DocumentsCommand.RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(CloseoutAvailabilityMessage));
                OnPropertyChanged(nameof(PrintAvailabilityMessage));

                // Text typed while another Dashboard operation was running is
                // searched as soon as that operation finishes.
                if (!value && _liveSearchDeferred)
                {
                    _liveSearchDeferred = false;
                    StartLiveSearch(TimeSpan.Zero);
                }
            }
        }
    }

    private void ScheduleLiveSearch()
    {
        CancelPendingLiveSearch();

        // A complete printed QR code is resolved by the exact-record search,
        // which can also switch between Active and Archive.
        if (_recordCodes.TryParse(SearchQuery, out _))
        {
            return;
        }

        StartLiveSearch(LiveSearchDelay);
    }

    private void StartLiveSearch(TimeSpan delay)
    {
        var cancellation = new CancellationTokenSource();
        _liveSearchCts = cancellation;
        LiveSearchTask = RunLiveSearchAsync(delay, cancellation.Token);
    }

    private void CancelPendingLiveSearch()
    {
        _liveSearchDeferred = false;
        if (_liveSearchCts is null)
        {
            return;
        }

        _liveSearchCts.Cancel();
        _liveSearchCts.Dispose();
        _liveSearchCts = null;
    }

    private async Task RunLiveSearchAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            if (IsBusy)
            {
                _liveSearchDeferred = true;
                return;
            }

            await LoadTransactionsAsync();
        }
        catch (OperationCanceledException)
        {
            // A newer keystroke replaced this search.
        }
        catch (Exception ex)
        {
            // Never interrupt typing with a dialog; Enter/Search still reports details.
            _logger.Warning($"Dashboard live search failed: {ex.GetType().Name}.");
            _status.Message = "Dashboard search failed. Press Enter to retry and see details.";
        }
    }

    private void ClearSearch()
    {
        if (!HasSearchQuery)
        {
            return;
        }

        SearchQuery = string.Empty;
        CancelPendingLiveSearch();
        StartLiveSearch(TimeSpan.Zero);
        _status.Message = "Search cleared.";
    }

    private bool CanSaveCurrentSearch()
    {
        var query = SearchQuery.Trim();
        return query.Length > 0 &&
               query.Length <= AppSettings.MaximumSavedDashboardSearchLength &&
               SavedSearches.Count < AppSettings.MaximumSavedDashboardSearches &&
               !SavedSearches.Contains(query, StringComparer.OrdinalIgnoreCase);
    }

    private async Task SaveCurrentSearchAsync()
    {
        if (!CanSaveCurrentSearch())
        {
            return;
        }

        var query = SearchQuery.Trim();
        try
        {
            await PersistSavedSearchesAsync(SavedSearches.Append(query).ToList());
            SelectedSavedSearch = SavedSearches.FirstOrDefault(item =>
                string.Equals(item, query, StringComparison.OrdinalIgnoreCase));
            _status.Message = $"Saved search \"{query}\".";
        }
        catch (Exception ex) { ShowError("Save search", ex); }
    }

    private async Task RemoveSelectedSavedSearchAsync()
    {
        var selected = SelectedSavedSearch;
        if (selected is null)
        {
            return;
        }

        try
        {
            await PersistSavedSearchesAsync(SavedSearches
                .Where(item => !string.Equals(item, selected, StringComparison.OrdinalIgnoreCase))
                .ToList());
            _status.Message = $"Removed saved search \"{selected}\".";
        }
        catch (Exception ex) { ShowError("Remove saved search", ex); }
    }

    private async Task PersistSavedSearchesAsync(List<string> searches)
    {
        var updated = _settings.Current.Clone();
        updated.SavedDashboardSearches = searches;
        await _settings.SaveAsync(updated);
        ReloadSavedSearches();
    }

    private void ReloadSavedSearches()
    {
        var selected = _selectedSavedSearch;
        SavedSearches.Clear();
        foreach (var search in _settings.Current.SavedDashboardSearches)
        {
            SavedSearches.Add(search);
        }

        _selectedSavedSearch = SavedSearches.FirstOrDefault(item =>
            string.Equals(item, selected, StringComparison.OrdinalIgnoreCase));
        OnPropertyChanged(nameof(SelectedSavedSearch));
        RemoveSavedSearchCommand.RaiseCanExecuteChanged();
        SaveSearchCommand.RaiseCanExecuteChanged();
    }

    private async Task PartialPickupSelectedAsync()
    {
        if (SelectedTransaction is null || SelectedTransaction.IsArchived) return;
        try
        {
            IsBusy = true;
            var result = await new PartialPickupDialogService(_database, _workflow, _adobe)
                .SelectAndCompleteAsync(SelectedTransaction.TransactionId);
            if (result is null) return;
            IsBusy = false;
            await RefreshAsync();
            var message = PartialPickupDialogService.CompletionMessage(result);
            _status.Message = message.Replace("\n\n", " ", StringComparison.Ordinal);
            MessageBox.Show(message, "Pickup completed", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (SignatureValidationException ex)
        {
            _logger.Error("Partial pickup signature validation failed.", ex);
            DiagnosticDetailsDialog.Show("Pickup signature could not be verified", ex.Message,
                ex.Diagnostics.ToDisplayText());
        }
        catch (Exception ex) { ShowError("Partial pickup", ex); }
        finally { IsBusy = false; }
    }

    private async Task ShowDocumentsAsync()
    {
        if (SelectedTransaction is null) return;
        try
        {
            IsBusy = true;
            var transaction = await _database.GetTransactionByIdAsync(SelectedTransaction.TransactionId)
                ?? throw new InvalidOperationException("The selected 1297 could not be found.");
            var artifacts = await _database.GetFileArtifactsAsync(transaction.Id);
            var pickups = await _database.GetPickupReceiptsAsync(transaction.Id);
            var devices = await _database.GetTransactionDeviceStatusItemsAsync(transaction.Id);
            new TransactionDocumentsDialog
            {
                Owner = Application.Current.MainWindow,
                DataContext = new TransactionDocumentsDialogViewModel(transaction, artifacts, pickups, devices, _adobe,
                    _documents, _printJobs)
            }.ShowDialog();
        }
        catch (Exception ex) { ShowError("1297 documents", ex); }
        finally { IsBusy = false; }
    }

    public async Task RefreshAsync()
    {
        if (IsBusy) return;
        try
        {
            IsBusy = true;
            var summary = await _database.GetDashboardSummaryAsync();
            ActiveDeviceCount = summary.ActiveDeviceCount;
            ReturnedTodayCount = summary.ReturnedTodayCount;
            ActiveTransactionCount = summary.ActiveTransactionCount;
            ArchivedTransactionCount = summary.ArchivedTransactionCount;
            await LoadTransactionsAsync();
            await RefreshChartAsync();
            _status.Message = "Dashboard refreshed.";
        }
        catch (Exception ex) { ShowError("Dashboard refresh", ex); }
        finally { IsBusy = false; }
    }

    public async Task SearchAsync()
    {
        if (IsBusy) return;
        try
        {
            IsBusy = true;
            CancelPendingLiveSearch();
            if (_recordCodes.TryParse(SearchQuery, out var recordId))
            {
                SearchQuery = recordId;
                var exactTransaction = await _database.GetTransactionByIdAsync(recordId);
                if (exactTransaction is not null)
                {
                    // A scanned record must be visible even if a quick filter would hide it.
                    if (!string.Equals(_selectedQuickFilter, AllRecordsFilter, StringComparison.Ordinal))
                    {
                        _selectedQuickFilter = AllRecordsFilter;
                        OnPropertyChanged(nameof(SelectedQuickFilter));
                    }

                    var requiredScope = exactTransaction.IsArchived ? "Archive" : "Active 1297s";
                    if (!string.Equals(
                            _selectedTransactionScope,
                            requiredScope,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedTransactionScope = requiredScope;
                        OnPropertyChanged(nameof(SelectedTransactionScope));
                        OnPropertyChanged(nameof(IsArchiveView));
                        OnPropertyChanged(nameof(CloseoutAvailabilityMessage));
                        OnPropertyChanged(nameof(IsQuickFilterEnabled));
                        CloseoutSelectedCommand.RaiseCanExecuteChanged();
                    }
                }
            }
            await LoadTransactionsAsync();
            if (_recordCodes.TryParse(SearchQuery, out var selectedRecordId))
            {
                SelectedTransaction = Transactions.FirstOrDefault(item =>
                    string.Equals(
                        item.TransactionId,
                        selectedRecordId,
                        StringComparison.OrdinalIgnoreCase));
            }
            _status.Message = $"Found {Transactions.Count} matching 1297 transaction(s).";
        }
        catch (Exception ex) { ShowError("Search 1297s", ex); }
        finally { IsBusy = false; }
    }

    private async Task LoadTransactionsAsync()
    {
        // Loads can overlap (live typing, Refresh, scope changes). Only the most
        // recently started load may replace the visible rows.
        var version = ++_loadVersion;
        var query = SearchQuery;
        var filter = EffectiveRecordFilter;
        var results = await _database.SearchTransactionsAsync(
            query,
            IsArchiveView,
            filter);
        if (version != _loadVersion)
        {
            return;
        }

        var selectedTransactionId = SelectedTransaction?.TransactionId;
        _appliedQuery = query.Trim();
        _appliedFilter = filter;
        Transactions.Clear();
        foreach (var item in results) Transactions.Add(item);

        OnPropertyChanged(nameof(HasTransactions));
        OnPropertyChanged(nameof(HasNoTransactions));
        OnPropertyChanged(nameof(ResultCountText));

        SelectedTransaction = string.IsNullOrWhiteSpace(selectedTransactionId)
            ? null
            : Transactions.FirstOrDefault(item =>
                string.Equals(item.TransactionId, selectedTransactionId, StringComparison.OrdinalIgnoreCase));
    }

    private async Task RefreshChartAsync()
    {
        try
        {
            var points = await _database.GetDeviceChartDataAsync(SelectedChartMetric);
            var total = points.Sum(point => point.Value);
            ChartSlices.Clear();
            for (var index = 0; index < points.Count; index++)
            {
                var point = points[index];
                ChartSlices.Add(new PieChartSlice
                {
                    Label = point.Label,
                    Value = point.Value,
                    Percentage = total == 0 ? 0 : point.Value * 100d / total,
                    Brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ChartPalette[index % ChartPalette.Length]))
                });
            }

            OnPropertyChanged(nameof(HasChartData));
            OnPropertyChanged(nameof(HasNoChartData));
        }
        catch (Exception ex)
        {
            ChartSlices.Clear();
            OnPropertyChanged(nameof(HasChartData));
            OnPropertyChanged(nameof(HasNoChartData));
            _logger.Warning($"Dashboard chart refresh failed: {ex.GetType().Name}.");
        }
    }

    private async Task OpenSelectedPdfAsync()
    {
        if (SelectedTransaction is null) return;
        try
        {
            IsBusy = true;
            var path = await _documents.CreateCurrentCopyAsync(SelectedTransaction.TransactionId, forPrinting: false);
            _adobe.OpenPdf(path);
            _status.Message = "Opened current 1297 status. Completed pickups are crossed out; preserved signed PDFs are under Documents.";
        }
        catch (Exception ex) { ShowError("Open PDF", ex); }
        finally { IsBusy = false; }
    }

    private async Task PrintTwoCopiesAsync()
    {
        if (SelectedTransaction is null)
        {
            MessageBox.Show(
                "Select an active or archived 1297 row before printing.",
                "Select a 1297",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        string? printPath = null;
        string? printedTicketNumber = null;
        var printingPromptCompleted = false;
        try
        {
            IsBusy = true;
            var selected = SelectedTransaction;
            printedTicketNumber = selected.TicketNumber;
            printPath = await _documents.CreateCurrentCopyAsync(selected.TransactionId, forPrinting: true);
            var printDialogRequested = _adobe.OpenPdfForPrinting(printPath);
            _status.Message = printDialogRequested
                ? $"1297 print dialog opened for ticket {selected.TicketNumber}."
                : $"1297 print sheet opened for ticket {selected.TicketNumber}.";

            var viewerInstructions = printDialogRequested
                ? "The print dialog is open for the temporary 1297 sheet. "
                : "The temporary 1297 sheet is open in the default PDF application. " +
                  "Press Ctrl+P or use that application's Print command. ";
            MessageBox.Show(
                viewerInstructions +
                "Keep this message open until printing is finished. " +
                "Use US Letter, portrait, one-sided printing, and a printer copy count of 1. " +
                "When you close this message, the temporary print PDF will be deleted.",
                "1297 print sheet opened",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            printingPromptCompleted = true;
        }
        catch (Exception ex)
        {
            ShowError("Print 1297's", ex);
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(printPath))
            {
                try
                {
                    var deleted = await _printJobs.DeleteTemporaryPrintJobAsync(printPath);
                    if (printingPromptCompleted && !string.IsNullOrWhiteSpace(printedTicketNumber))
                    {
                        _status.Message = deleted
                            ? $"Printing finished and the temporary copy for ticket {printedTicketNumber} was deleted."
                            : $"Printing finished. The temporary copy for ticket {printedTicketNumber} will be deleted when the PDF viewer releases it.";
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warning(
                        $"Temporary print-job cleanup failed after printing: {ex.GetType().Name}.");
                }
            }

            IsBusy = false;
        }
    }

    private async Task CloseoutSelectedAsync()
    {
        if (SelectedTransaction is null)
        {
            MessageBox.Show(
                "Select an active 1297 row before starting closeout.",
                "Select a 1297",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        if (SelectedTransaction.IsArchived || IsArchiveView)
        {
            MessageBox.Show(
                "Archived 1297s are already closed and cannot be closed out again.",
                "1297 already archived",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        try
        {
            IsBusy = true;
            var transaction = await _database.GetTransactionByIdAsync(SelectedTransaction.TransactionId)
                ?? throw new InvalidOperationException("The selected transaction could not be found.");
            var suggestions = await _database.GetTechnicianSuggestionsAsync();

            var preparation = await _workflow.BeginCloseoutAsync(
                transaction,
                DateTimeOffset.Now);
            _adobe.OpenPdf(transaction.PdfPath);

            var dialogViewModel = new CloseoutDialogViewModel(
                transaction,
                suggestions.Select(item => item.NameGrade),
                _adobe);
            var dialog = new CloseoutDialog
            {
                Owner = Application.Current.MainWindow,
                DataContext = dialogViewModel
            };
            IsBusy = false;
            if (dialog.ShowDialog() != true)
            {
                _status.Message = "Closeout remains available in Recovery until it is resumed or rolled back.";
                return;
            }

            IsBusy = true;
            await _workflow.PrepareCloseoutAsync(transaction, dialogViewModel.Technician);
            var result = await _workflow.FinalizeCloseoutAsync(new CloseoutRequest
            {
                Transaction = transaction,
                Technician = dialogViewModel.Technician,
                ClosedAt = DateTimeOffset.Now,
                SignatureSearchStartedAt = preparation.SignatureSearchStartedAt,
                ExistingSignatureFingerprints = preparation.ExistingSignatureFingerprints
            });
            IsBusy = false;
            await RefreshAsync();
            MessageBox.Show(
                $"1297 {result.Transaction.TicketNumber} was closed and moved to:\n\n{result.ArchivedPdfPath}",
                "1297 archived",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (SignatureValidationException ex)
        {
            _logger.Error("Closeout signature validation failed.", ex);
            _status.Message = "Pickup Signature could not be verified. Review the diagnostic details.";
            DiagnosticDetailsDialog.Show(
                "Pickup Signature could not be verified",
                ex.Message,
                ex.Diagnostics.ToDisplayText());
        }
        catch (Exception ex)
        {
            ShowError("Close out 1297", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowError(string title, Exception exception)
    {
        _logger.Error(title, exception);
        _status.Message = $"{title} failed.";
        MessageBox.Show(exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
