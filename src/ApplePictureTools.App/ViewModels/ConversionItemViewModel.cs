using ApplePictureTools.Core.Models;

namespace ApplePictureTools.App.ViewModels;

public sealed class ConversionItemViewModel(ConversionItem model) : ObservableObject
{
    public ConversionItem Model { get; } = model;

    public Guid Id => Model.Id;

    public string FileName => Model.FileName;

    public string FolderName => Path.GetFileName(Path.GetDirectoryName(Model.SourcePath)) ?? string.Empty;

    public string FolderPath
    {
        get
        {
            var outputPath = Model.OutputPaths.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                return Path.GetDirectoryName(outputPath) ?? string.Empty;
            }

            return Path.GetDirectoryName(Model.SourcePath) ?? string.Empty;
        }
    }

    public string FileType => Model.FileType.ToString();

    public string Status => Model.Status.ToString();

    public string ResultText
    {
        get
        {
            if (Model.OutputPaths.Count == 0)
            {
                return Model.ErrorMessage ?? string.Empty;
            }

            var outputs = string.Join("; ", Model.OutputPaths);
            if (!string.IsNullOrWhiteSpace(Model.ErrorMessage))
            {
                return $"{outputs} ({Model.ErrorMessage})";
            }

            return string.IsNullOrWhiteSpace(Model.WarningMessage)
                ? outputs
                : $"{outputs} ({Model.WarningMessage})";
        }
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(FileType));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(ResultText));
        OnPropertyChanged(nameof(FolderPath));
    }
}