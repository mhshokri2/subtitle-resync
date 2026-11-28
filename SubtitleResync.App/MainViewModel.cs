using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using SubtitleResync.Core;

namespace SubtitleResync.App;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IFileDialogService fileDialogService;
    private readonly SubtitleFileService subtitleFileService;
    private readonly IUserDialogService userDialogService;
    private IReadOnlyList<SubtitleEntry> sourceEntries = Array.Empty<SubtitleEntry>();
    private readonly List<SubtitleEntryViewModel> searchMatches = [];
    private int currentMatchIndex = -1;

    public MainViewModel()
        : this(new WpfFileDialogService(), new SubtitleFileService(), new WpfUserDialogService())
    {
    }

    internal MainViewModel(
        IFileDialogService fileDialogService,
        SubtitleFileService subtitleFileService,
        IUserDialogService userDialogService)
    {
        this.fileDialogService = fileDialogService;
        this.subtitleFileService = subtitleFileService;
        this.userDialogService = userDialogService;
    }

    public ObservableCollection<SubtitleEntryViewModel> Entries { get; } = [];

    public ObservableCollection<ReferencePointViewModel> ReferencePoints { get; } = [];

    public IReadOnlyList<TransformModeOption> Modes { get; } =
    [
        new(TransformMode.Shift, "Shift"),
        new(TransformMode.LinearStretch, "Linear stretch")
    ];

    [ObservableProperty]
    private TransformModeOption selectedMode = new(TransformMode.Shift, "Shift");

    [ObservableProperty]
    private string shiftText = "00:00:00.000";

    [ObservableProperty]
    private ReferencePointViewModel? selectedReferencePoint;

    [ObservableProperty]
    private SubtitleEntryViewModel? selectedEntry;

    [ObservableProperty]
    private string? selectedFilePath;

    [ObservableProperty]
    private string statusMessage = "Open an SRT file to begin.";

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private string searchSummary = string.Empty;

    [RelayCommand]
    private void OpenFile()
    {
        var path = fileDialogService.OpenSubtitleFile();
        if (path is null)
        {
            return;
        }

        try
        {
            sourceEntries = subtitleFileService.Read(path);
            SelectedFilePath = path;
            Entries.Clear();
            foreach (var entry in sourceEntries)
            {
                Entries.Add(new SubtitleEntryViewModel(entry, entry));
            }

            RefreshSearch(resetCurrentMatch: true);
            StatusMessage = $"Loaded {Entries.Count} entries from {Path.GetFileName(path)} ({subtitleFileService.LastDetectedEncoding}).";
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not open subtitle file {Path}", path);
            StatusMessage = $"Could not open file: {exception.Message}";
            userDialogService.ShowError("Open subtitle failed", $"The subtitle file could not be opened.\n\n{exception.Message}");
        }
    }

    [RelayCommand]
    private void SaveFile()
    {
        if (Entries.Count == 0)
        {
            StatusMessage = "There are no subtitle entries to save.";
            return;
        }

        var path = fileDialogService.SaveSubtitleFile(SelectedFilePath);
        if (path is null)
        {
            return;
        }

        try
        {
            subtitleFileService.Write(path, Entries.Select(entry => entry.Adjusted), SelectedFilePath);
            SelectedFilePath = path;
            StatusMessage = $"Saved {Entries.Count} entries to {Path.GetFileName(path)}. Backup copies were created when an original existed.";
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not save subtitle file {Path}", path);
            StatusMessage = $"Could not save file: {exception.Message}";
            userDialogService.ShowError("Save subtitle failed", $"The adjusted subtitle could not be saved.\n\n{exception.Message}");
        }
    }

    [RelayCommand]
    private void ApplyTransform()
    {
        if (sourceEntries.Count == 0)
        {
            StatusMessage = "Open an SRT file before applying a transform.";
            return;
        }

        try
        {
            var transformed = SelectedMode.Value == TransformMode.Shift
                ? ApplyShift()
                : ApplyLinearStretch();

            for (var index = 0; index < Entries.Count; index++)
            {
                Entries[index].Update(transformed[index]);
            }

            StatusMessage = $"Applied {SelectedMode.Label} to {Entries.Count} entries.";
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not apply {Mode} transform", SelectedMode.Value);
            StatusMessage = $"Could not apply transform: {exception.Message}";
        }
    }

    [RelayCommand]
    private void AddReferencePoint()
    {
        var point = new ReferencePointViewModel("00:00:00.000", "00:00:00.000");
        ReferencePoints.Add(point);
        SelectedReferencePoint = point;
    }

    [RelayCommand(CanExecute = nameof(CanRemoveReferencePoint))]
    private void RemoveReferencePoint()
    {
        if (SelectedReferencePoint is null)
        {
            return;
        }

        ReferencePoints.Remove(SelectedReferencePoint);
        SelectedReferencePoint = ReferencePoints.LastOrDefault();
    }

    private bool CanRemoveReferencePoint() => SelectedReferencePoint is not null;

    partial void OnSelectedReferencePointChanged(ReferencePointViewModel? value)
    {
        RemoveReferencePointCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void NextMatch()
    {
        MoveToMatch(1);
    }

    [RelayCommand]
    private void PreviousMatch()
    {
        MoveToMatch(-1);
    }

    partial void OnSearchQueryChanged(string value)
    {
        RefreshSearch(resetCurrentMatch: true);
    }

    private void RefreshSearch(bool resetCurrentMatch)
    {
        searchMatches.Clear();
        foreach (var entry in Entries)
        {
            entry.IsMatch = !string.IsNullOrWhiteSpace(SearchQuery) &&
                            entry.Text.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase);
            entry.IsCurrentMatch = false;
            if (entry.IsMatch)
            {
                searchMatches.Add(entry);
            }
        }

        if (resetCurrentMatch)
        {
            currentMatchIndex = searchMatches.Count > 0 ? 0 : -1;
        }

        UpdateCurrentMatch();
        SearchSummary = string.IsNullOrWhiteSpace(SearchQuery)
            ? string.Empty
            : searchMatches.Count == 0
                ? "No matches"
                : $"{currentMatchIndex + 1} of {searchMatches.Count}";
    }

    private void MoveToMatch(int direction)
    {
        if (searchMatches.Count == 0)
        {
            SearchSummary = string.IsNullOrWhiteSpace(SearchQuery) ? "Enter a search phrase" : "No matches";
            return;
        }

        currentMatchIndex = (currentMatchIndex + direction + searchMatches.Count) % searchMatches.Count;
        UpdateCurrentMatch();
        SearchSummary = $"{currentMatchIndex + 1} of {searchMatches.Count}";
    }

    private void UpdateCurrentMatch()
    {
        for (var index = 0; index < searchMatches.Count; index++)
        {
            searchMatches[index].IsCurrentMatch = index == currentMatchIndex;
        }

        SelectedEntry = currentMatchIndex >= 0 ? searchMatches[currentMatchIndex] : null;
    }

    private IReadOnlyList<SubtitleEntry> ApplyShift()
    {
        if (!TimeText.TryParse(ShiftText, out var shift))
        {
            throw new FormatException("Enter the shift as HH:mm:ss.fff, for example -00:00:05.000.");
        }

        return TimeTransform.ApplyShift(sourceEntries, shift);
    }

    private IReadOnlyList<SubtitleEntry> ApplyLinearStretch()
    {
        if (ReferencePoints.Count < 2)
        {
            throw new InvalidOperationException("Linear stretch requires at least two reference points.");
        }

        var points = new List<TimeReferencePoint>(ReferencePoints.Count);
        foreach (var referencePoint in ReferencePoints)
        {
            if (!referencePoint.TryCreatePoint(out var point))
            {
                throw new FormatException("Each reference point must use HH:mm:ss.fff for both times.");
            }

            points.Add(point);
        }

        return TimeTransform.ApplyPiecewiseLinearMapping(sourceEntries, points);
    }
}
