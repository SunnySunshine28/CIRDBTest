using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Templates;
using Avalonia.Media.Imaging;
using CIRDB.Entities;
using CIRDB.Models;
using CIRDB.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using NTwain;
using NTwain.Data;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Reflection.Metadata;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Input;

namespace CIRDB.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        private readonly Window _mainWindow;
        private ApiService _apiService;
        private readonly UpdateService _updateService;
        private readonly SchedulerService _schedulerService;

        [ObservableProperty]
        private bool _updateAvailable;

        private int _currentPage = 1;
        private int _pageSize = 10;
        private int _totalImages = 0;
        private int _totalPages = 0;

        #region Наблюдаемые поля

        [ObservableProperty]
        private ObservableCollection<ImageItem> _images = new();

        [ObservableProperty]
        private ObservableCollection<ImageItem> _selectedImages = new();

        [ObservableProperty]
        private bool _printerChoosen = false;

        [ObservableProperty]
        private DataSource _selectedScanner;

        #region Глубина
        [ObservableProperty]
        private bool _canEditDepth = false;

        [ObservableProperty]
        private List<PixelType> _depth = new();

        [ObservableProperty]
        private PixelType _selectedDepth = new();
        #endregion

        #region DPI
        [ObservableProperty]
        private bool _canEditDpi = false;

        [ObservableProperty]
        private List<TWFix32> _dpi = new();

        [ObservableProperty]
        private TWFix32 _selectedDpi = new();
        #endregion

        #region Размер Листа
        [ObservableProperty]
        private bool _canEditPaperSize = false;

        [ObservableProperty]
        private List<SupportedSize> _paperSize = new();

        [ObservableProperty]
        private SupportedSize _selectedPaperSize = new();
        #endregion

        #region Дуплекс
        [ObservableProperty]
        private bool _canEditDuplex = false;

        [ObservableProperty]
        private bool _useDuplex = false;
        #endregion

        #endregion

        #region Комманды
        public ICommand SelectScannerCommand { get; }
        public ICommand ScanImagesCommand { get; }
        public ICommand LoadImagesCommand { get; }
        public ICommand LoadImagesFromDbCommand { get; }
        public ICommand DeleteSelectedCommand { get; }
        public ICommand AddImagesToDbCommand { get; }
        public ICommand UpdateItemsCommand { get; }
        public ICommand MakePdfCommand { get; }
        public ICommand PreviousPageCommand { get; }
        public ICommand NextPageCommand { get; }
        public ICommand GetCommand {  get; }
        public ICommand PostCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand UpdateCommand { get; }
        #endregion

        #region Конструктор и Деструктор
        public MainWindowViewModel(Window mainWindow)
        {

            _apiService = new ApiService(new HttpClient());

            _updateService = new UpdateService();
            _schedulerService = new SchedulerService(_updateService);

            SelectScannerCommand = new AsyncRelayCommand(SelectScanner);
            ScanImagesCommand = new AsyncRelayCommand(ScanImages);
            LoadImagesCommand = new AsyncRelayCommand(LoadImages);
            DeleteSelectedCommand = new RelayCommand(DeleteSelected);
            AddImagesToDbCommand = new AsyncRelayCommand(AddImagesToDb);
            UpdateItemsCommand = new RelayCommand(LoadItemsFromSource);
            MakePdfCommand = new AsyncRelayCommand(CreatePdfAsync);
            PreviousPageCommand = new AsyncRelayCommand(PreviousPage);
            NextPageCommand = new AsyncRelayCommand(NextPage);
            GetCommand = new AsyncRelayCommand(Get);
            PostCommand = new AsyncRelayCommand(Post);
            EditCommand = new AsyncRelayCommand(Patch);
            DeleteCommand = new AsyncRelayCommand(Delete);

            UpdateCommand = new RelayCommand(ExecuteUpdate);

            _mainWindow = mainWindow;
            SetupTwain();
            LoadData();
            InitializeAsync();
        }

        private async void InitializeAsync()
        {
            // Проверка при запуске
            if (await _updateService.CheckForUpdatesAsync())
            {
                await _updateService.DownloadUpdateAsync();
                UpdateAvailable = true;
            }
            // Запуск планировщика
            await _schedulerService.StartAsync();
        }

        public async Task CheckForUpdates()
        {
            _updateAvailable = await _updateService.CheckForUpdatesAsync();
        }

        public static string GetCurrentVersion()
        {
            var version = Assembly.GetEntryAssembly()?
                .GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;

            return version ?? "0.0.1";
        }

        ~MainWindowViewModel()
        {
            CleanupTwain();
        }
        #endregion

        #region Настройки и параметры сканирования
        public ObservableCollection<DataSource> Scanners { get; set; } = new() { };

        private IntPtr GetWindowHandle()
        {
            if (_mainWindow == null) return IntPtr.Zero;

            // Используем публичный API для получения платформенного handle
            var platformHandle = _mainWindow.TryGetPlatformHandle();
            return platformHandle?.Handle ?? IntPtr.Zero;
        }
        #endregion

        #region Кнопки
        public async Task SelectScanner()
        {
            PrinterChoosen = true;

            var ssrc = SelectedScanner;
            if (ssrc.Open() == ReturnCode.Success)
            {
                DataSource src = _twain.CurrentSource;

                if (src.Capabilities.ICapPixelType.IsSupported)
                {
                    CanEditDepth = true;
                    Depth = src.Capabilities.ICapPixelType.GetValues().ToList();
                    SelectedDepth = Depth.FirstOrDefault();
                }
                if (src.Capabilities.ICapXResolution.IsSupported && src.Capabilities.ICapYResolution.IsSupported)
                {
                    CanEditDpi = true;
                    Dpi = src.Capabilities.ICapXResolution.GetValues().Where(dpi => (dpi % 50) == 0).ToList();
                    SelectedDpi = Dpi.FirstOrDefault();
                }
                if (src.Capabilities.CapDuplexEnabled.IsSupported)
                {
                    CanEditDuplex = true;
                }
                if (src.Capabilities.ICapSupportedSizes.IsSupported)
                {
                    CanEditPaperSize = true;
                    PaperSize = src.Capabilities.ICapSupportedSizes.GetValues().ToList();
                    SelectedPaperSize = PaperSize.FirstOrDefault();
                }
                
                if (src.Capabilities.CapFeederEnabled.CanSet)
                {
                    src.Capabilities.CapFeederEnabled.SetValue(BoolType.True);
                }
            }
        }
        public async Task ScanImages()
        {
            var handle = GetWindowHandle();

            if (_twain.CurrentSource.Capabilities.CapUIControllable.IsSupported)//.SupportedCaps.Contains(CapabilityId.CapUIControllable))
            {
                var result = _twain.CurrentSource.Enable(SourceEnableMode.NoUI, true, handle);

                // hide scanner ui if possible
                //if (_twain.CurrentSource.Enable(SourceEnableMode.NoUI, false, handle) == ReturnCode.Success)
                //{
                    //btnStopScan.Enabled = true;
                    //btnStartCapture.Enabled = false;
                    //panelOptions.Enabled = false;
                //}
            }
            else
            {
                if (_twain.CurrentSource.Enable(SourceEnableMode.ShowUI, true, handle) == ReturnCode.Success)
                {
                    //btnStopScan.Enabled = true;
                    //btnStartCapture.Enabled = false;
                    //panelOptions.Enabled = false;
                }
            }

        }
        private async Task LoadImages()
        {
            const string folderPath = @"C:\Images";

            if (!Directory.Exists(folderPath)) return;

            _images.Clear();

            foreach (var file in Directory.EnumerateFiles(folderPath))
            {
                _images.Add(new ImageItem(file));
            }
        }
        private void DeleteSelected()
        {
            var itemsToRemove = _images.Where(x => x.IsSelected).ToList();
            foreach (var item in itemsToRemove)
            {
                _images.Remove(item);
            }
        }
        private async Task AddImagesToDb()
        {
            List<ImageEntity> imageEntities = new List<ImageEntity>();

            var itemsToAdd = _images.Where(x => x.IsSelected).ToList();

            using var context = new AppDbContext();

            foreach (var imageItem in itemsToAdd)
            {
                // Проверяем существование файла
                if (!File.Exists(imageItem.FilePath))
                {
                    continue;
                }

                var imageEntity = new ImageEntity
                {
                    Name = Path.GetFileNameWithoutExtension(imageItem.FilePath),
                    Data = await File.ReadAllBytesAsync(imageItem.FilePath),
                    Id = Guid.NewGuid(),
                };

                await context.Images.AddAsync(imageEntity);
            }

            await context.SaveChangesAsync();
        }
        private void LoadItemsFromSource()
        {
            Scanners.Clear();
            foreach (var src in _twain)
            {
                Scanners.Add(src);
            }
        }
        private async Task CreatePdfAsync()
        {
            var dialog = new Avalonia.Controls.SaveFileDialog()
            {
                Title = "Сохранить PDF",
                Filters = new List<FileDialogFilter>
                {
                    new() { Name = "PDF Files", Extensions = { "pdf" } }
                },
                DefaultExtension = "pdf"
            };

            var outputPath = await dialog.ShowAsync(_mainWindow);

            if (!string.IsNullOrEmpty(outputPath))
            {
                await CreatePdfDocument(outputPath);
            }
        }
        private async Task CreatePdfDocument(string outputPath)
        {
            var itemsToPdf = _images.Where(x => x.IsSelected).ToList();
            using (var document = new PdfDocument())
            {
                foreach (var item in itemsToPdf)
                {
                    var page = document.AddPage();
                    using (var gfx = XGraphics.FromPdfPage(page))
                    using (var image = ConvertToXImage(item.Image))
                    {
                        double widthRatio = page.Width / image.PixelWidth;
                        double heightRatio = page.Height / image.PixelHeight;
                        double scale = Math.Min(widthRatio, heightRatio);

                        double newWidth = image.PixelWidth * scale;
                        double newHeight = image.PixelHeight * scale;

                        // Центрирование изображения
                        double x = (page.Width - newWidth) / 2;
                        double y = (page.Height - newHeight) / 2;

                        gfx.DrawImage(image, x, y, newWidth, newHeight);
                    }
                }
                document.Save(outputPath);
            }
        }
        private async Task NextPage()
        {
            if (_currentPage < _totalPages)
            {
                _currentPage++;
                await LoadData();
            }
        }
        private async Task PreviousPage()
        {
            if (_currentPage > 1)
            {
                _currentPage--;
                await LoadData();
            }
        }
        private void ExecuteUpdate()
        {
            try
            {
                // Путь к Updater.exe в папке Temp
                var tempPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp");
                var updaterPath = Path.Combine(tempPath, "Updater.exe");

                if (!File.Exists(updaterPath))
                {
                    // Логирование ошибки
                    Debug.WriteLine("Updater.exe not found in Temp folder");
                    return;
                }

                // Запуск Updater с аргументом - путь к основной папке приложения
                var processInfo = new ProcessStartInfo
                {
                    FileName = updaterPath,
                    Arguments = $"\"{AppDomain.CurrentDomain.BaseDirectory}\"",
                    UseShellExecute = true
                };
                Process.Start(processInfo);

                // Закрытие текущего приложения
                Environment.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Update failed: {ex.Message}");
            }
        }
        private async Task Get()
        {
            var x = await _apiService.GetItemAsync();
            int i = 0;
        }
        private async Task Post()
        {
            DtoItem dtoItem = new DtoItem() { Id = 10, Name = "Post" };
            await _apiService.CreateItemAsync(dtoItem);
        }
        private async Task Patch()
        {
            DtoItem dtoItem = new DtoItem() { Id = 1200, Name = "Put" };
            await _apiService.UpdateItemAsync(dtoItem);
        }
        private async Task Delete()
        {
            await _apiService.DeleteItemAsync();
        }

        #endregion

        #region Настройка Twain
        TwainSession _twain;

        private void SetupTwain()
        {
            var appId = TWIdentity.CreateFromAssembly(DataGroups.Image, Assembly.GetEntryAssembly());
            _twain = new TwainSession(appId);
            _twain.StateChanged += (s, e) =>
            {
                PlatformInfo.Current.Log.Info("State changed to " + _twain.State + " on thread " + Thread.CurrentThread.ManagedThreadId);
            };
            _twain.TransferError += (s, e) =>
            {
                PlatformInfo.Current.Log.Info("Got xfer error on thread " + Thread.CurrentThread.ManagedThreadId);
            };

            _twain.DataTransferred += (s, e) =>
            {
                PlatformInfo.Current.Log.Info("Transferred data event on thread " + Thread.CurrentThread.ManagedThreadId);

                // example on getting ext image info
                var infos = e.GetExtImageInfo(ExtendedImageInfo.Camera).Where(it => it.ReturnCode == ReturnCode.Success);
                foreach (var it in infos)
                {
                    var values = it.ReadValues();
                    PlatformInfo.Current.Log.Info(string.Format("{0} = {1}", it.InfoID, values.FirstOrDefault()));
                    break;
                }

                // handle image data
                System.Drawing.Image img = null;
                Bitmap imgg = null; 

                if (e.NativeData != IntPtr.Zero)
                {
                    var stream = e.GetNativeImageStream();
                    if (stream != null)
                    {
                        imgg = new Avalonia.Media.Imaging.Bitmap(stream);

                        //imgg = Avalonia.Controls.Image.FromStream(stream);

                        //img = System.Drawing.Image.FromStream(stream);
                        //img.

                        Images.Add(new ImageItem(imgg));
                    }
                }
            };
            

            _twain.SourceDisabled += (s, e) =>
            {
                PlatformInfo.Current.Log.Info("Source disabled event on thread " + Thread.CurrentThread.ManagedThreadId);
            };
            _twain.TransferReady += (s, e) =>
            {
                PlatformInfo.Current.Log.Info("Transferr ready event on thread " + Thread.CurrentThread.ManagedThreadId);
            };

            
            PlatformInfo.Current.Log.Info("Setup thread = " + Thread.CurrentThread.ManagedThreadId);
            _twain.SynchronizationContext = SynchronizationContext.Current;
            if (_twain.State < 3)
            {
                // use this for internal msg loop
                _twain.Open();
                // use this to hook into current app loop
                //_twain.Open(new WindowsFormsMessageLoopHook( this.Handle));
            }
        }

        //Там сканер сканирует только одно изображение, поэтому я делал это
        private void HandleDataTransferred(object sender, DataTransferredEventArgs e)
        {
            try
            {
                //Log($"Data transferred: NativeData={e.NativeData}, FilePath={e.FileDataPath}");

                Bitmap bitmap = null;

                // Обработка данных в памяти
                if (e.NativeData != IntPtr.Zero)
                {
                    using var stream = e.GetNativeImageStream();
                    if (stream != null)
                    {
                        bitmap = new Bitmap(stream);
                    }
                }
                // Обработка файлов
                else if (!string.IsNullOrEmpty(e.FileDataPath))
                {
                    using var fileStream = File.OpenRead(e.FileDataPath);
                    bitmap = new Bitmap(fileStream);

                    // Удаляем временный файл
                    try { File.Delete(e.FileDataPath); } catch { }
                }

                if (bitmap != null)
                {
                    // Добавляем изображение в UI-потоке
                    //Dispatcher.UIThread.Post(() =>
                    //{
                        Images.Add(new ImageItem(bitmap));
                        //Log($"Image added. Total: {Images.Count}");
                    //});
                }
            }
            catch (Exception ex)
            {
                //Log($"Error in HandleDataTransferred: {ex}");
            }
        }

        private void CleanupTwain()
        {
            if (_twain.State == 4)
            {
                _twain.CurrentSource.Close();
            }
            if (_twain.State == 3)
            {
                _twain.Close();
            }

            if (_twain.State > 2)
            {
                // normal close down didn't work, do hard kill
                _twain.ForceStepDown(2);
            }
        }

        #endregion

        private XImage ConvertToXImage(Bitmap avaloniaBitmap)
        {
            // Используем MemoryStream для преобразования
            using (var memoryStream = new MemoryStream())
            {
                // Сохраняем Avalonia Bitmap в поток в формате PNG
                avaloniaBitmap.Save(memoryStream); // Автоматически использует PNG

                // Сбрасываем позицию потока перед чтением
                memoryStream.Position = 0;

                return XImage.FromStream(memoryStream);
            }
        }

        private void CalculateTotalPages()
        {
            _totalPages = (int)Math.Ceiling((double)_totalImages / _pageSize);
            if (_totalPages == 0) _totalPages = 1;
        }

        private async Task<List<ImageEntity>> LoadCurrentPage(AppDbContext context)
        {
            return await context.Images
                .Skip((_currentPage-1)*_pageSize)
                .Take(_pageSize)
                .ToListAsync();
        }

        [RelayCommand]
        private void UpdateApplication()
        {
            _updateService.StartUpdater();
        }

        public async Task OnApplicationShutdown()
        {
            await _schedulerService.StopAsync();
        }

        private async Task LoadData()
        {
            using var context = new AppDbContext();
            var result = new ObservableCollection<ImageItem>();

            _totalImages = await context.Images.CountAsync();
            CalculateTotalPages();

            var dbImages = await LoadCurrentPage(context);

            foreach (var dbImage in dbImages)
            {
                // Создаем временный файл для Avalonia Bitmap
                var tempFile = Path.GetTempFileName();
                await File.WriteAllBytesAsync(tempFile, dbImage.Data);
                result.Add(new ImageItem(tempFile) { });
            }
            _images.Clear();

            foreach (var image in result)
            {
                _images.Add(image);
            }

        }
    }
}
