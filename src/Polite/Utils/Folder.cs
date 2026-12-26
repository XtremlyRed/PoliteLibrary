using System.ComponentModel;
using System.Diagnostics;

namespace Polite;

/// <summary>
/// Represents a directory path and exposes well-known Windows special folders as predefined values.
/// </summary>
/// <remarks>
/// <see cref="Combine(params string[])"/> and <see cref="Combines(params string[])"/> build new paths from existing
/// values. Converting a <see cref="Folder"/> to a <see cref="string"/> can optionally create the directory on disk when
/// <see cref="AutoCreateFolder"/> is enabled. Equality comparisons are case-insensitive.
/// </remarks>
[DebuggerDisplay("{folder}")]
public readonly struct Folder : IEquatable<object>, IEquatable<Folder>
{
    /// <summary>
    /// Gets the virtual desktop folder that contains the items displayed on the desktop.
    /// </summary>
    public static readonly Folder Desktop = new(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));

    /// <summary>
    /// Gets the folder that contains the program groups shown in the Start menu.
    /// </summary>
    public static readonly Folder Programs = new(Environment.GetFolderPath(Environment.SpecialFolder.Programs));

    /// <summary>
    /// Gets the current user's personal documents folder.
    /// </summary>
    public static readonly Folder MyDocuments = new(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));

    /// <summary>
    /// Gets the current user's Favorites folder.
    /// </summary>
    public static readonly Folder Favorites = new(Environment.GetFolderPath(Environment.SpecialFolder.Favorites));

    /// <summary>
    /// Gets the startup program group for the current user.
    /// </summary>
    public static readonly Folder Startup = new(Environment.GetFolderPath(Environment.SpecialFolder.Startup));

    /// <summary>
    /// Gets the folder that contains the current user's most recently used documents.
    /// </summary>
    public static readonly Folder Recent = new(Environment.GetFolderPath(Environment.SpecialFolder.Recent));

    /// <summary>
    /// Gets the folder that contains the current user's Send To menu items.
    /// </summary>
    public static readonly Folder SendTo = new(Environment.GetFolderPath(Environment.SpecialFolder.SendTo));

    /// <summary>
    /// Gets the current user's Start menu folder.
    /// </summary>
    public static readonly Folder StartMenu = new(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu));

    /// <summary>
    /// Gets the current user's music folder.
    /// </summary>
    public static readonly Folder MyMusic = new(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic));

    /// <summary>
    /// Gets the current user's videos folder.
    /// </summary>
    public static readonly Folder MyVideos = new(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos));

    /// <summary>
    /// Gets the physical directory used to store files that appear on the desktop.
    /// </summary>
    public static readonly Folder DesktopDirectory = new(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));

    /// <summary>
    /// Gets the virtual My Computer folder.
    /// </summary>
    public static readonly Folder MyComputer = new(Environment.GetFolderPath(Environment.SpecialFolder.MyComputer));

    /// <summary>
    /// Gets the folder that contains network shortcut items.
    /// </summary>
    public static readonly Folder NetworkShortcuts = new(Environment.GetFolderPath(Environment.SpecialFolder.NetworkShortcuts));

    /// <summary>
    /// Gets the system fonts folder.
    /// </summary>
    public static readonly Folder Fonts = new(Environment.GetFolderPath(Environment.SpecialFolder.Fonts));

    /// <summary>
    /// Gets the folder that contains document templates for the current user.
    /// </summary>
    public static readonly Folder Templates = new(Environment.GetFolderPath(Environment.SpecialFolder.Templates));

    /// <summary>
    /// Gets the Start menu folder shared by all users.
    /// </summary>
    public static readonly Folder CommonStartMenu = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu));

    /// <summary>
    /// Gets the program groups shared by all users.
    /// </summary>
    public static readonly Folder CommonPrograms = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms));

    /// <summary>
    /// Gets the startup folder shared by all users.
    /// </summary>
    public static readonly Folder CommonStartup = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup));

    /// <summary>
    /// Gets the desktop directory shared by all users.
    /// </summary>
    public static readonly Folder CommonDesktopDirectory = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory));

    /// <summary>
    /// Gets the roaming application data folder for the current user.
    /// </summary>
    public static readonly Folder ApplicationData = new(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    /// <summary>
    /// Gets the folder that contains printer shortcut items.
    /// </summary>
    public static readonly Folder PrinterShortcuts = new(Environment.GetFolderPath(Environment.SpecialFolder.PrinterShortcuts));

    /// <summary>
    /// Gets the local, non-roaming application data folder for the current user.
    /// </summary>
    public static readonly Folder LocalApplicationData = new(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    /// <summary>
    /// Gets the folder that contains temporary Internet files.
    /// </summary>
    public static readonly Folder InternetCache = new(Environment.GetFolderPath(Environment.SpecialFolder.InternetCache));

    /// <summary>
    /// Gets the folder that contains Internet cookies.
    /// </summary>
    public static readonly Folder Cookies = new(Environment.GetFolderPath(Environment.SpecialFolder.Cookies));

    /// <summary>
    /// Gets the folder that contains the Internet history of the current user.
    /// </summary>
    public static readonly Folder History = new(Environment.GetFolderPath(Environment.SpecialFolder.History));

    /// <summary>
    /// Gets the application data folder shared by all users.
    /// </summary>
    public static readonly Folder CommonApplicationData = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));

    /// <summary>
    /// Gets the Windows installation directory.
    /// </summary>
    public static readonly Folder Windows = new(Environment.GetFolderPath(Environment.SpecialFolder.Windows));

    /// <summary>
    /// Gets the Windows system directory.
    /// </summary>
    public static readonly Folder System = new(Environment.GetFolderPath(Environment.SpecialFolder.System));

    /// <summary>
    /// Gets the Program Files directory.
    /// </summary>
    public static readonly Folder ProgramFiles = new(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));

    /// <summary>
    /// Gets the current user's pictures folder.
    /// </summary>
    public static readonly Folder MyPictures = new(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures));

    /// <summary>
    /// Gets the current user's profile folder.
    /// </summary>
    public static readonly Folder UserProfile = new(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>
    /// Gets the 32-bit Windows system directory on 64-bit Windows, or the normal system directory on 32-bit Windows.
    /// </summary>
    public static readonly Folder SystemX86 = new(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86));

    /// <summary>
    /// Gets the 32-bit Program Files directory on 64-bit Windows, or the normal Program Files directory on 32-bit
    /// Windows.
    /// </summary>
    public static readonly Folder ProgramFilesX86 = new(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));

    /// <summary>
    /// Gets the Program Files directory shared by all users.
    /// </summary>
    public static readonly Folder CommonProgramFiles = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles));

    /// <summary>
    /// Gets the 32-bit Program Files directory shared by all users on 64-bit Windows.
    /// </summary>
    public static readonly Folder CommonProgramFilesX86 = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86));

    /// <summary>
    /// Gets the document templates folder shared by all users.
    /// </summary>
    public static readonly Folder CommonTemplates = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonTemplates));

    /// <summary>
    /// Gets the documents folder shared by all users.
    /// </summary>
    public static readonly Folder CommonDocuments = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments));

    /// <summary>
    /// Gets the Administrative Tools folder shared by all users.
    /// </summary>
    public static readonly Folder CommonAdminTools = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonAdminTools));

    /// <summary>
    /// Gets the current user's Administrative Tools folder.
    /// </summary>
    public static readonly Folder AdminTools = new(Environment.GetFolderPath(Environment.SpecialFolder.AdminTools));

    /// <summary>
    /// Gets the music folder shared by all users.
    /// </summary>
    public static readonly Folder CommonMusic = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonMusic));

    /// <summary>
    /// Gets the pictures folder shared by all users.
    /// </summary>
    public static readonly Folder CommonPictures = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonPictures));

    /// <summary>
    /// Gets the videos folder shared by all users.
    /// </summary>
    public static readonly Folder CommonVideos = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonVideos));

    /// <summary>
    /// Gets the folder that contains resource data.
    /// </summary>
    public static readonly Folder Resources = new(Environment.GetFolderPath(Environment.SpecialFolder.Resources));

    /// <summary>
    /// Gets the folder that contains localized resource data.
    /// </summary>
    public static readonly Folder LocalizedResources = new(Environment.GetFolderPath(Environment.SpecialFolder.LocalizedResources));

    /// <summary>
    /// Gets the folder that contains OEM links shared by all users.
    /// </summary>
    public static readonly Folder CommonOemLinks = new(Environment.GetFolderPath(Environment.SpecialFolder.CommonOemLinks));

    /// <summary>
    /// Gets the staging area used before files are written to an optical disc.
    /// </summary>
    public static readonly Folder CDBurning = new(Environment.GetFolderPath(Environment.SpecialFolder.CDBurning));

    /// <summary>
    /// Gets the current working directory at the time the value is created.
    /// </summary>
    public static readonly Folder Current = new(Environment.CurrentDirectory);

    /// <summary>
    /// Controls whether converting a <see cref="Folder"/> to a <see cref="string"/> creates the directory when it does
    /// not exist.
    /// </summary>
    /// <remarks>
    /// The default is <see langword="true"/>. Set this field to <see langword="false"/> to suppress automatic directory
    /// creation during string conversion.
    /// </remarks>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool AutoCreateFolder = true;

    /// <summary>
    /// Initializes a new folder value with the specified path.
    /// </summary>
    /// <param name="folder">The directory path stored by the value.</param>
    private Folder(string folder)
    {
        this.folder = folder;
    }

    /// <summary>
    /// Stores the directory path represented by this value.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly string folder;

    /// <summary>
    /// Combines the current folder path with additional path segments.
    /// </summary>
    /// <param name="paths">One or more path segments to append to the current folder path.</param>
    /// <returns>A new <see cref="Folder"/> representing the combined path.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="paths"/> is <see langword="null"/> or empty.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when a path segment contains invalid path characters.
    /// </exception>
    public Folder Combine(params string[] paths)
    {
        if (paths is null || paths.Length == 0)
        {
            throw new ArgumentNullException(nameof(paths));
        }

        string[] newPaths = [folder, .. paths];

        return new Folder(Path.Combine(newPaths));
    }

    /// <summary>
    /// Combines one or more path segments into a single folder value.
    /// </summary>
    /// <remarks>
    /// The segments are joined with <see cref="Path.Combine(string[])"/> in the order they appear in the array.
    /// </remarks>
    /// <param name="paths">The path segments to combine.</param>
    /// <returns>A new <see cref="Folder"/> representing the combined path.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="paths"/> is <see langword="null"/> or empty.
    /// </exception>
    public static Folder Combines(params string[] paths)
    {
        if (paths is null || paths.Length == 0)
        {
            throw new ArgumentNullException(nameof(paths));
        }

        return new Folder(Path.Combine(paths));
    }

    /// <summary>
    /// Converts a <see cref="Folder"/> to its path string, optionally creating the directory on disk.
    /// </summary>
    /// <param name="folder">The folder value to convert.</param>
    /// <returns>The directory path represented by <paramref name="folder"/>.</returns>
    /// <remarks>
    /// When <see cref="AutoCreateFolder"/> is <see langword="true"/> and the directory does not exist, the directory is
    /// created before the path is returned.
    /// </remarks>
    public static implicit operator string(Folder folder)
    {
        if (AutoCreateFolder)
        {
            if (Directory.Exists(folder.folder) == false)
            {
                Directory.CreateDirectory(folder.folder);
            }
        }
        return folder.folder;
    }

    /// <summary>
    /// Creates a <see cref="Folder"/> from a directory path string without touching the file system.
    /// </summary>
    /// <param name="path">The directory path to wrap.</param>
    /// <returns>A folder value representing <paramref name="path"/>.</returns>
    public static implicit operator Folder(string path)
    {
        return new Folder(path);
    }

    /// <summary>
    /// Returns a hash code derived from the lower-cased folder path.
    /// </summary>
    /// <returns>A hash code consistent with the case-insensitive equality comparisons of this type.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override int GetHashCode()
    {
        return folder.ToLower().GetHashCode();
    }

    /// <summary>
    /// Determines whether the specified object is a <see cref="Folder"/> with the same path, ignoring case.
    /// </summary>
    /// <param name="obj">The object to compare with the current value.</param>
    /// <returns>
    /// <see langword="true"/> when <paramref name="obj"/> is a <see cref="Folder"/> whose path equals the current path
    /// case-insensitively; otherwise, <see langword="false"/>.
    /// </returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override bool Equals(object? obj)
    {
        return obj is Folder easyFolder && string.Compare(easyFolder.folder, folder, true) == 0;
    }

    /// <summary>
    /// Returns the folder path string through the implicit string conversion, including its automatic directory creation
    /// behavior.
    /// </summary>
    /// <returns>The directory path represented by this value.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override string ToString()
    {
        return this;
    }

    /// <summary>
    /// Determines whether another folder value represents the same path, ignoring case.
    /// </summary>
    /// <param name="obj">The folder value to compare with the current value.</param>
    /// <returns>
    /// <see langword="true"/> when both values have the same path ignoring case; otherwise, <see langword="false"/>.
    /// </returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Equals(Folder obj)
    {
        return string.Compare(obj.folder, folder, true) == 0;
    }

    /// <summary>
    /// Determines whether two folder values refer to the same path case-insensitively.
    /// </summary>
    /// <param name="left">The first folder value.</param>
    /// <param name="right">The second folder value.</param>
    /// <returns><see langword="true"/> when both paths are equal ignoring case; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Folder left, Folder right)
    {
        return string.Compare(left.folder, right.folder, true) == 0;
    }

    /// <summary>
    /// Determines whether two folder values refer to different paths case-insensitively.
    /// </summary>
    /// <param name="left">The first folder value.</param>
    /// <param name="right">The second folder value.</param>
    /// <returns><see langword="true"/> when the paths differ ignoring case; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Folder left, Folder right)
    {
        return string.Compare(left.folder, right.folder, true) != 0;
    }
}
