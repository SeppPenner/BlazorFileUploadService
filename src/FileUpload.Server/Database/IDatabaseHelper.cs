// --------------------------------------------------------------------------------------------------------------------
// <copyright file="IDatabaseHelper.cs" company="Hämmer Electronics">
//   The project is licensed under the MIT license.
// </copyright>
// <summary>
//   This interface contains methods to operate with the database.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace FileUpload.Server.Database;

/// <summary>
/// This interface contains methods to operate with the database.
/// </summary>
public interface IDatabaseHelper
{
    /// <summary>
    /// Creates the files folder if it doesn't exist.
    /// </summary>
    void CreateFilesFolderIfNotExist();

    /// <summary>
    /// Creates the database folder if it doesn't exist.
    /// </summary>
    void CreateDatabaseFolderIfNotExist();

    /// <summary>
    /// Creates the database folder and file if it doesn't exist.
    /// </summary>
    void CreateDatabaseIfNotExists();

    /// <summary>
    /// Creates the files table.
    /// </summary>
    /// <returns>A <see cref="Task" /> representing any asynchronous operation.</returns>
    Task CreateFilesTableIfNotExists();

    /// <summary>
    /// Gets the files path.
    /// </summary>
    /// <returns>The files path as <see cref="string"/>.</returns>
    string GetFilesPath();

    /// <summary>
    /// Gets the database path.
    /// </summary>
    /// <returns>The database path as <see cref="string"/>.</returns>
    string GetDatabasePath();

    /// <summary>
    /// Gets a file by its identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>A <see cref="Task" /> yielding the row, or <c>null</c> if the identifier is unknown.</returns>
    Task<FileEntry?> GetFileById(string identifier);

    /// <summary>
    /// Inserts a <see cref="FileEntry"/> into the table.
    /// </summary>
    /// <param name="fileEntry">The file entry.</param>
    /// <returns>A <see cref="Task" /> representing any asynchronous operation.</returns>
    Task InsertFile(FileEntry fileEntry);
}
