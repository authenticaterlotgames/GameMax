using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace GameDownloader
{
    public partial class SplashScreen : Window
    {
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOACTIVATE = 0x0010;

        public SplashScreen()
        {
            InitializeComponent();
            
            // Configurar janela para ser centralizada (não fullscreen)
            this.WindowState = WindowState.Normal;
            this.WindowStyle = WindowStyle.None;
            this.ResizeMode = ResizeMode.NoResize;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            
            // Forçar janela a ficar sempre no topo
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
        }

        private void BannerImage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var bannerPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banner.png");
                
                // Se não encontrar na pasta do executável, tentar na pasta raiz do projeto
                if (!File.Exists(bannerPath))
                {
                    var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.FullName;
                    if (!string.IsNullOrEmpty(projectRoot))
                    {
                        var alternativePath = Path.Combine(projectRoot, "banner.png");
                        if (File.Exists(alternativePath))
                        {
                            bannerPath = alternativePath;
                        }
                    }
                }
                
                if (File.Exists(bannerPath))
                {
                    Debug.WriteLine($"Carregando banner de: {bannerPath}");
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(bannerPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    
                    if (sender is Image image)
                    {
                        image.Source = bitmap;
                        
                        // Reduzir tamanho do banner (70% do tamanho original)
                        var scaledWidth = bitmap.PixelWidth * 0.7;
                        var scaledHeight = bitmap.PixelHeight * 0.7;
                        
                        // Ajustar tamanho da janela ao tamanho reduzido do banner
                        this.Width = scaledWidth;
                        this.Height = scaledHeight;
                        
                        if (BannerContainer != null)
                        {
                            BannerContainer.Width = scaledWidth;
                            BannerContainer.Height = scaledHeight;
                        }
                        
                        // Centralizar na tela
                        this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
                        this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;
                        
                        Debug.WriteLine($"Banner carregado: {bitmap.PixelWidth}x{bitmap.PixelHeight} (exibido em {scaledWidth}x{scaledHeight})");
                    }
                }
                else
                {
                    Debug.WriteLine($"Banner não encontrado em: {bannerPath}");
                    // Tentar carregar como recurso
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri("pack://application:,,,/banner.png", UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        
                        if (sender is Image image)
                        {
                            image.Source = bitmap;
                            
                            // Reduzir tamanho do banner (70% do tamanho original)
                            var scaledWidth = bitmap.PixelWidth * 0.7;
                            var scaledHeight = bitmap.PixelHeight * 0.7;
                            
                            // Ajustar tamanho da janela ao tamanho reduzido do banner
                            this.Width = scaledWidth;
                            this.Height = scaledHeight;
                            
                            if (BannerContainer != null)
                            {
                                BannerContainer.Width = scaledWidth;
                                BannerContainer.Height = scaledHeight;
                            }
                            
                            // Centralizar na tela
                            this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
                            this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;
                            
                            Debug.WriteLine($"Banner carregado como recurso (exibido em {scaledWidth}x{scaledHeight})");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao carregar banner como recurso: {ex.Message}");
                    }
                }
                
                // Não fechar automaticamente - será fechado pelo App.xaml.cs quando o programa estiver pronto
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao carregar banner: {ex.Message}");
                // Fechar imediatamente em caso de erro
                Task.Delay(500).ContinueWith(_ =>
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        this.Close();
                    });
                });
            }
        }
    }
}
