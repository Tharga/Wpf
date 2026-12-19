using System.Diagnostics;

namespace Tharga.Wpf.ApplicationUpdate;

/// <summary>
/// Builds the links the splash window opens for the update location.
/// </summary>
internal static class UpdateLocationLink
{
    internal const string ReleasesFileName = "RELEASES";

    /// <summary>
    /// The RELEASES file under the update location, with the path segment placed before any query string.
    /// </summary>
    public static Uri ReleasesUri(Uri location)
    {
        var builder = new UriBuilder(location);
        builder.Path = $"{builder.Path.TrimEnd('/')}/{ReleasesFileName}";
        return builder.Uri;
    }

    /// <summary>
    /// Opens the uri with the shell's default handler, without a command interpreter in between.
    /// </summary>
    public static ProcessStartInfo OpenInShell(Uri uri)
    {
        return new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true };
    }
}
