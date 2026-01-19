using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
public class UpdateService
{
    private readonly HttpClient _httpClient = new();
    private readonly string _tempDir;
    private readonly string _updateDir;
    private readonly string _backupDir;

    public UpdateService()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "CIRDB_Temp");
        _updateDir = Path.Combine(_tempDir, "Update");
        _backupDir = Path.Combine(_tempDir, "Backup");

        Directory.CreateDirectory(_tempDir);
        Directory.CreateDirectory(_updateDir);
        Directory.CreateDirectory(_backupDir);
    }

    public async Task<bool> CheckForUpdatesAsync()
    {
        try
        {
            var currentVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";
            var response = await _httpClient.GetAsync($"https://localhost:7211/api/update/check?currentVersion=={currentVersion}");

            if (!response.IsSuccessStatusCode) return false;

            var responseContent = await response.Content.ReadAsStringAsync();
            return bool.TryParse(responseContent, out var result) && result;
        }
        catch
        {
            return false;
        }
    }

    public async Task DownloadUpdateAsync()
    {
        var response = await _httpClient.GetAsync($"https://localhost:7211/api/update/");
        var zipPath = Path.Combine(_tempDir, "update.zip");

        // Сохраняем архив
        await using (var fs = File.Create(zipPath))
            await response.Content.CopyToAsync(fs);

        // Распаковываем
        if (File.Exists(zipPath))
        {
            ZipFile.ExtractToDirectory(zipPath, _updateDir, true);
            File.Delete(zipPath);
        }

        // Обновляем апдейтер если нужно
        var newUpdater = Path.Combine(_updateDir, "Temp", "Updater.exe");
        var targetUpdater = Path.Combine(_tempDir, "Updater.exe");

        if (File.Exists(newUpdater))
        {
            File.Copy(newUpdater, targetUpdater, true);
        }
    }

    public void StartUpdater()
    {
        var updaterPath = Path.Combine(_tempDir, "Updater.exe");
        if (!File.Exists(updaterPath))
            throw new FileNotFoundException("Updater.exe not found");

        var mainExe = Process.GetCurrentProcess().MainModule?.FileName;
        var arguments = $"\"{mainExe}\" \"{AppDomain.CurrentDomain.BaseDirectory}\" \"{_tempDir}\"";

        Process.Start(new ProcessStartInfo
        {
            FileName = updaterPath,
            Arguments = arguments,
            UseShellExecute = true
        });

        Environment.Exit(0);
    }
}