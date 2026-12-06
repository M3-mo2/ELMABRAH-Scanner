using CommunityToolkit.Mvvm.ComponentModel;

namespace Elmabrah.App.ViewModels;

/// <summary>
/// Common state for every page view-model.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
    private bool _isBusy;
    private string _title = string.Empty;

    /// <summary>Gets or sets a value indicating whether the page is busy.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        protected set => SetProperty(ref _isBusy, value);
    }

    /// <summary>Gets or sets the page title.</summary>
    public string Title
    {
        get => _title;
        protected set => SetProperty(ref _title, value);
    }
}
