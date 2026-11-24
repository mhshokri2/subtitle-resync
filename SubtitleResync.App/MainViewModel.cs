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
    private IReadOnlyList<SubtitleEntry> sourceEntries = Array.Empty<SubtitleEntry>();

    public MainViewModel()
        : this(new WpfFileDialogService(), new SubtitleFileService())
    {
    }

    internal MainViewModel(IFileDialogService fileDialogService, SubtitleFileService subtitleFileService)
    {
        this.fileDialogService = fileDialogService;
        this.subtitleFileService = subtitleFileService;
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

            StatusMessage = $"Loaded {Entries.Count} entries from {Path.GetFileName(path)}.";
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not open subtitle file {Path}", path);
            StatusMessage = $"Could not open file: {exception.Message}";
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
            subtitleFileService.Write(path, Entries.Select(entry => entry.Adjusted));
            SelectedFilePath = path;
            StatusMessage = $"Saved {Entries.Count} entries to {Path.GetFileName(path)}.";
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not save subtitle file {Path}", path);
            StatusMessage = $"Could not save file: {exception.Message}";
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
