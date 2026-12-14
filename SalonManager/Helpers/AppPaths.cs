namespace SalonManager.Helpers;

/// <summary>Пути к файлам программы. Данные лежат в %LocalAppData%\SalonManager.</summary>
public static class AppPaths
{
    public static string DataFolder { get; } =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SalonManager");

    public static string DatabaseFile => System.IO.Path.Combine(DataFolder, "salon.db");

    public static string BackupFolder => System.IO.Path.Combine(DataFolder, "Backups");

    public static string ConnectionString => $"Data Source={DatabaseFile}";
}
