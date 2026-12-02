namespace FluentDialogs.Models;

/// <summary>
/// User-facing text used by the built-in dialogs, progress window and toasts.
/// </summary>
/// <remarks>
/// Replace the values to localize the library. Configure them once at startup through
/// <see cref="FluentDialogOptions.Strings"/>, or assign <see cref="Default"/> directly when
/// you do not use dependency injection.
/// </remarks>
/// <example>
/// <code>
/// services.AddFluentDialogs(options =>
/// {
///     options.Strings.Yes = "Ja";
///     options.Strings.No = "Nein";
///     options.Strings.Cancel = "Abbrechen";
/// });
/// </code>
/// </example>
public sealed class DialogStrings
{
    /// <summary>
    /// Gets or sets the strings used when no other instance is supplied.
    /// <see cref="ServiceCollectionExtensions.AddFluentDialogs"/> replaces this with
    /// <see cref="FluentDialogOptions.Strings"/>.
    /// </summary>
    public static DialogStrings Default { get; set; } = new();

    // Standard buttons
    public string Ok { get; set; } = "OK";
    public string Cancel { get; set; } = "Cancel";
    public string Yes { get; set; } = "Yes";
    public string No { get; set; } = "No";
    public string Retry { get; set; } = "Retry";
    public string Abort { get; set; } = "Abort";
    public string Ignore { get; set; } = "Ignore";
    public string Close { get; set; } = "Close";

    // Default titles for the convenience methods
    public string InformationTitle { get; set; } = "Information";
    public string ConfirmTitle { get; set; } = "Confirm";
    public string WarningTitle { get; set; } = "Warning";
    public string ErrorTitle { get; set; } = "Error";
    public string InputTitle { get; set; } = "Input";
    public string SelectTitle { get; set; } = "Select";
    public string ProgressTitle { get; set; } = "Progress";

    // Exception details
    public string ShowDetails { get; set; } = "Show details";
    public string HideDetails { get; set; } = "Hide details";
    public string CopyDetails { get; set; } = "Copy details";
    public string Copied { get; set; } = "Copied";

    /// <summary>Auto-close countdown. <c>{0}</c> is the number of seconds left.</summary>
    public string ClosesIn { get; set; } = "Closes in {0}s";

    /// <summary>Shown under license text until the reader reaches the end.</summary>
    public string ScrollToAccept { get; set; } = "Scroll to the end to continue.";

    /// <summary>Validation message for a required input left empty.</summary>
    public string RequiredField { get; set; } = "Enter a value to continue.";

    /// <summary>Cancel button text after the user asked to cancel a progress operation.</summary>
    public string Cancelling { get; set; } = "Cancelling…";

    /// <summary>Tooltip for the close and dismiss buttons.</summary>
    public string Dismiss { get; set; } = "Dismiss";

    /// <summary>
    /// Creates a copy of this instance.
    /// </summary>
    public DialogStrings Clone() => (DialogStrings)MemberwiseClone();

    private static int _localizationChecked;

    /// <summary>
    /// Returns the names of strings that still have their English default value.
    /// </summary>
    internal IReadOnlyList<string> GetUnlocalizedNames()
    {
        var defaults = new DialogStrings();
        return typeof(DialogStrings)
            .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string) && p.CanRead)
            .Where(p => Equals(p.GetValue(this), p.GetValue(defaults)))
            .Select(p => p.Name)
            .ToList();
    }

    /// <summary>
    /// Once per process, when a debugger is attached and the UI culture is not English, writes the
    /// strings that are still English to the debugger output. Does nothing otherwise.
    /// </summary>
    internal static void WarnIfNotLocalized(DialogStrings strings)
    {
        if (!System.Diagnostics.Debugger.IsAttached ||
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "en" or "iv" ||
            Interlocked.Exchange(ref _localizationChecked, 1) != 0)
        {
            return;
        }

        var names = strings.GetUnlocalizedNames();
        if (names.Count == 0)
        {
            return;
        }

        System.Diagnostics.Debugger.Log(0, "FluentDialogs",
            $"[FluentDialogs] The UI culture is {System.Globalization.CultureInfo.CurrentUICulture.Name}, but these " +
            $"DialogStrings are still English: {string.Join(", ", names)}. Set them through FluentDialogOptions.Strings.{Environment.NewLine}");
    }
}
