namespace Tharga.Wpf.ApplicationUpdate;

/// <summary>
/// Event arguments containing update information messages.
/// </summary>
public class UpdateInfoEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateInfoEventArgs"/> class.
    /// </summary>
    /// <param name="message">The update information message.</param>
    public UpdateInfoEventArgs(string message)
        : this(message, false)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateInfoEventArgs"/> class.
    /// </summary>
    /// <param name="message">The update information message.</param>
    /// <param name="replacesPrevious">True when the message is a new state of the previous message, such as the next step of a counter, and should replace it rather than be added after it.</param>
    public UpdateInfoEventArgs(string message, bool replacesPrevious)
    {
        Message = message;
        ReplacesPrevious = replacesPrevious;
    }

    /// <summary>Gets the update information message.</summary>
    public string Message { get; }

    /// <summary>Gets a value indicating whether the message replaces the previous message, as the next step of a counter does, rather than being added after it.</summary>
    public bool ReplacesPrevious { get; }
}
