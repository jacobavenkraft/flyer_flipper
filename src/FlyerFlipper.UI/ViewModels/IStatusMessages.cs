namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// The status bubble over the images (decision 28f): shared, so problems other than saving (a damaged preset,
/// decision 32i) are reported in the same place. <see cref="SaveImageViewModel"/> owns it.
/// </summary>
public interface IStatusMessages
{
    /// <summary>Shows an error that stays until dismissed or replaced.</summary>
    void ShowError(string message);
}
