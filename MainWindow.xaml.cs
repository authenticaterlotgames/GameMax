using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace GameDownloader
{
    public partial class MainWindow : Window
    {

        private readonly HttpClient httpClient;
        private readonly GameDataService gameDataService;
        private readonly FitGirlRepacksService fitGirlService;
        private readonly RawgApiService rawgApiService;
        private MagnetLinkInfo? magnetInfo;
        private GameData? gameData;
        private GameInfo? currentGame;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        private static void Log(string message)
        {
            var logFile = Path.Combine(Path.GetTempPath(), "GameDownloader.log");
            var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [MainWindow] {message}";
            Debug.WriteLine(logMessage);
            try
            {
                File.AppendAllText(logFile, logMessage + Environment.NewLine);
            }
            catch { }
        }

        public MainWindow()
        {
            Log("=== MainWindow Constructor ===");
            try
            {
                Log("Chamando InitializeComponent()...");
                InitializeComponent();
                Log("InitializeComponent() concluído");
                
                Log("Criando HttpClient...");
                httpClient = new HttpClient();
                Log("HttpClient criado");
                
                Log("Criando GameDataService...");
                gameDataService = new GameDataService(httpClient);
                Log("GameDataService criado");
                
                Log("Criando FitGirlRepacksService...");
                fitGirlService = new FitGirlRepacksService(httpClient);
                Log("FitGirlRepacksService criado");
                
                Log("Criando RawgApiService...");
                rawgApiService = new RawgApiService(httpClient);
                Log("RawgApiService criado");

                Log("Registrando evento Loaded...");
                Loaded += MainWindow_Loaded;
                Log("Evento Loaded registrado");
                
                // Iniciar animação do spinner de loading
                Loaded += (s, e) => StartLoadingSpinnerAnimation();
                
                // Registrar evento de fechamento para log
                Closing += (s, e) =>
                {
                    Log("=== MainWindow está sendo FECHADO ===");
                    Log($"Cancel: {e.Cancel}");
                };
                
                Closed += (s, e) =>
                {
                    Log("=== MainWindow foi FECHADO ===");
                };
                
                // NÃO mostrar a janela ainda - será mostrada pelo App.xaml.cs após a splash fechar
                Visibility = Visibility.Hidden;
                Log("Visibility definido como Hidden (será mostrado após splash)");
                
                ShowInTaskbar = false; // Não mostrar na barra de tarefas até a splash fechar
                Log("ShowInTaskbar definido como false (será ativado após splash)");
                
                // Bloquear qualquer tentativa de restaurar/maximizar
                StateChanged += MainWindow_StateChanged;
                
                Log("=== MainWindow Constructor concluído ===");
            }
            catch (Exception ex)
            {
                Log($"ERRO no construtor: {ex.Message}");
                Log($"Tipo: {ex.GetType().FullName}");
                Log($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Log($"InnerException: {ex.InnerException.Message}");
                }
                MessageBox.Show($"Erro ao inicializar janela principal: {ex.Message}\n\nVerifique o arquivo de log em: {Path.Combine(Path.GetTempPath(), "GameDownloader.log")}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Log("=== MainWindow_Loaded iniciado ===");
            try
            {
                Log("Chamando CheckTorrentClientsAsync()...");
                await CheckTorrentClientsAsync();
                Log("CheckTorrentClientsAsync() concluído");
                
                Log("Chamando LoadGamesLibraryAsync()...");
                // Carregar lista de jogos
                await LoadGamesLibraryAsync();
                Log("LoadGamesLibraryAsync() concluído");
                Log("=== MainWindow_Loaded concluído ===");
            }
            catch (Exception ex)
            {
                Log($"ERRO no MainWindow_Loaded: {ex.Message}");
                Log($"Tipo: {ex.GetType().FullName}");
                Log($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Log($"InnerException: {ex.InnerException.Message}");
                }
                Debug.WriteLine($"Erro no MainWindow_Loaded: {ex.Message}\n{ex.StackTrace}");
                MessageBox.Show($"Erro ao carregar dados: {ex.Message}\n\nVerifique o arquivo de log em: {Path.Combine(Path.GetTempPath(), "GameDownloader.log")}", "Erro", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async Task LoadGamesLibraryAsync()
        {
            Log("LoadGamesLibraryAsync iniciado");
            try
            {
                Log("Iniciando Task.Run para GetAllGamesAsync...");
                // Carregar jogos do cache completo (já foi baixado antes de abrir)
                var games = await Task.Run(async () =>
                {
                    Log("Dentro do Task.Run, chamando GetAllGamesAsync...");
                    var result = await fitGirlService.GetAllGamesAsync(false);
                    Log($"GetAllGamesAsync retornou {result?.Count ?? 0} jogos");
                    return result;
                });
                Log($"Jogos carregados: {games?.Count ?? 0}");

                Log("Atualizando UI no Dispatcher...");
                Application.Current.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        Log("Dentro do Dispatcher.Invoke");
                        Log($"LoadingIndicator existe: {LoadingIndicator != null}");
                        Log($"LibraryView existe: {LibraryView != null}");
                        
                        if (LoadingIndicator != null)
                        {
                            LoadingIndicator.Visibility = Visibility.Collapsed;
                            Log("LoadingIndicator ocultado");
                        }
                        
                        // Carregar dados na biblioteca mas não mostrar ainda
                        if (LibraryView != null && games != null)
                        {
                            LibraryView.LoadGames(games);
                            Log($"LoadGames chamado com {games.Count} jogos");
                            Debug.WriteLine($"Biblioteca carregada: {games.Count} jogos");
                        }
                        
                        // Mostrar a Home
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            if (HomeView != null)
                            {
                                HomeView.Visibility = Visibility.Visible;
                                Log("HomeView visível");
                            }
                            if (LibraryView != null)
                            {
                                LibraryView.Visibility = Visibility.Collapsed;
                                Log("LibraryView oculto (Home será mostrada primeiro)");
                            }
                        });
                    }
                    catch (Exception ex2)
                    {
                        Log($"ERRO dentro do Dispatcher.Invoke: {ex2.Message}");
                        Log($"StackTrace: {ex2.StackTrace}");
                        throw;
                    }
                });
                Log("LoadGamesLibraryAsync concluído com sucesso");
            }
            catch (Exception ex)
            {
                Log($"ERRO em LoadGamesLibraryAsync: {ex.Message}");
                Log($"Tipo: {ex.GetType().FullName}");
                Log($"StackTrace: {ex.StackTrace}");
                Debug.WriteLine($"Error loading games library: {ex.Message}");
                Application.Current.Dispatcher.Invoke(() =>
                {
                    try
                    {
                        LoadingIndicator.Visibility = Visibility.Collapsed;
                        MessageBox.Show($"Erro ao carregar biblioteca: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    catch (Exception ex2)
                    {
                        Log($"ERRO ao mostrar mensagem de erro: {ex2.Message}");
                    }
                });
            }
        }

        private async void LibraryView_GameSelected(object? sender, GameInfo game)
        {
            currentGame = game;
            
            // Carregar detalhes completos do jogo (incluindo tamanho)
            var gameDetails = await fitGirlService.GetGameDetailsAsync(game.Url);
            
            // Se o jogo já tinha alguns dados, preservar
            if (string.IsNullOrWhiteSpace(gameDetails.BannerUrl) && !string.IsNullOrWhiteSpace(game.BannerUrl))
            {
                gameDetails.BannerUrl = game.BannerUrl;
            }
            if (string.IsNullOrWhiteSpace(gameDetails.MagnetLink) && !string.IsNullOrWhiteSpace(game.MagnetLink))
            {
                gameDetails.MagnetLink = game.MagnetLink;
            }
            
            currentGame = gameDetails;
            
            // Navegar para tela de detalhes
            Application.Current.Dispatcher.Invoke(() =>
            {
                HomeView.Visibility = Visibility.Collapsed;
                LibraryView.Visibility = Visibility.Collapsed;
                GameDetailsView.Visibility = Visibility.Visible;
                BackButton.Visibility = Visibility.Visible;
                
                // Carregar dados do jogo selecionado
                LoadSelectedGame(gameDetails);
            });
        }

        private async void LoadSelectedGame(GameInfo game)
        {
            try
            {
                Debug.WriteLine($"LoadSelectedGame: {game.Name}, BannerUrl: {game.BannerUrl ?? "NULL"}");
                
                GameTitle.Text = game.Title.ToUpper();
                
                // Botão de download usa imagem (carregada no Loaded event)
                
                // Atualizar tamanho do jogo no card
                if (FileSizeCard != null)
                {
                    FileSizeCard.Visibility = Visibility.Visible;
                }
                if (GameSizeText != null)
                {
                    if (!string.IsNullOrWhiteSpace(game.Size))
                    {
                        GameSizeText.Text = game.Size;
                        GameSizeText.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["PrimaryTextBrush"];
                    }
                    else
                    {
                        GameSizeText.Text = "Tamanho não disponível";
                        GameSizeText.Foreground = (System.Windows.Media.Brush)Application.Current.Resources["SecondaryTextBrush"];
                    }
                }
                
                // Carregar banner
                if (!string.IsNullOrWhiteSpace(game.BannerUrl))
                {
                    Debug.WriteLine($"Carregando banner: {game.BannerUrl}");
                    try
                    {
                        // Carregar imagem de forma assíncrona
                        await Task.Run(async () =>
                        {
                            try
                            {
                                using var httpClient = new HttpClient();
                                httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                                httpClient.Timeout = TimeSpan.FromSeconds(15);
                                
                                var imageBytes = await httpClient.GetByteArrayAsync(game.BannerUrl);
                                
                                Application.Current.Dispatcher.Invoke(() =>
                                {
                                    try
                                    {
                                        var bitmap = new BitmapImage();
                                        using (var stream = new MemoryStream(imageBytes))
                                        {
                                            bitmap.BeginInit();
                                            bitmap.StreamSource = stream;
                                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                            bitmap.DecodePixelWidth = 1200;
                                            bitmap.DecodePixelHeight = 700;
                                            bitmap.EndInit();
                                            bitmap.Freeze();
                                        }
                                        
                                        BannerImage.Source = bitmap;
                                        Debug.WriteLine($"Banner carregado com sucesso para {game.Name}");
                                    }
                                    catch (Exception ex)
                                    {
                                        Debug.WriteLine($"Erro ao criar bitmap: {ex.Message}");
                                    }
                                });
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Erro ao baixar banner: {ex.Message}");
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao processar banner: {ex.Message}");
                    }
                }
                else
                {
                    Debug.WriteLine($"BannerUrl vazio para {game.Name}");
                    BannerImage.Source = null;
                }
                
                // Buscar informações da RAWG API
                try
                {
                    Debug.WriteLine($"Buscando informações na RAWG para: {game.Name}");
                    var rawgInfo = await rawgApiService.SearchGameAsync(game.Name);
                    if (rawgInfo != null)
                    {
                        Debug.WriteLine($"RAWG info encontrada: {rawgInfo.Name}, Rating: {rawgInfo.Rating?.Rating}");
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            LoadRawgGameInfo(rawgInfo);
                        });
                    }
                    else
                    {
                        Debug.WriteLine($"Nenhuma informação encontrada na RAWG para: {game.Name}");
                        // Card de Screenshots removido
                        // Application.Current.Dispatcher.Invoke(() =>
                        // {
                        //     ScreenshotsList.ItemsSource = null;
                        // });
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Erro ao buscar informações da RAWG: {ex.Message}");
                    // Card de Screenshots removido
                    // Application.Current.Dispatcher.Invoke(() =>
                    // {
                    //     ScreenshotsList.ItemsSource = null;
                    // });
                }
                
                // Carregar requisitos do sistema
                if (!string.IsNullOrWhiteSpace(game.MagnetLink))
                {
                    Debug.WriteLine($"Carregando requisitos para {game.Name}");
                    try
                    {
                        magnetInfo = MagnetLinkParser.Parse(game.MagnetLink);
                        gameData = await gameDataService.FetchGameDataAsync(magnetInfo.Name, magnetInfo.Hash, game.BannerUrl);
                        Debug.WriteLine($"GameData recebido: SystemRequirements = {gameData?.SystemRequirements ?? "NULL"}");
                        LoadSystemRequirements();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao carregar requisitos: {ex.Message}");
                        // Tentar carregar requisitos genéricos mesmo sem magnet link
                        LoadSystemRequirements();
                    }
                }
                else
                {
                    Debug.WriteLine($"MagnetLink vazio para {game.Name}, carregando requisitos genéricos");
                    // Carregar requisitos genéricos mesmo sem magnet link
                    gameData = new GameData
                    {
                        Name = game.Name,
                        SystemRequirements = "Requisitos do sistema não disponíveis para este jogo."
                    };
                    LoadSystemRequirements();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading selected game: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void LibraryButton_Click(object sender, RoutedEventArgs e)
        {
            HomeView.Visibility = Visibility.Collapsed;
            LoadingIndicator.Visibility = Visibility.Collapsed;
            LibraryView.Visibility = Visibility.Visible;
            GameDetailsView.Visibility = Visibility.Collapsed;
            BackButton.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameDetailsView.Visibility == Visibility.Visible)
            {
                // Voltar da página de detalhes para a biblioteca
                LibraryView.Visibility = Visibility.Visible;
                GameDetailsView.Visibility = Visibility.Collapsed;
                BackButton.Visibility = Visibility.Visible;
            }
            else
            {
                // Voltar da biblioteca para a home
                HomeView.Visibility = Visibility.Visible;
                LibraryView.Visibility = Visibility.Collapsed;
                GameDetailsView.Visibility = Visibility.Collapsed;
                BackButton.Visibility = Visibility.Collapsed;
            }
            BackButton.Visibility = Visibility.Collapsed;
        }


        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                ReleaseCapture();
                SendMessage(new System.Windows.Interop.WindowInteropHelper(this).Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
            }
        }

        private void StartLoadingSpinnerAnimation()
        {
            try
            {
                // Aguardar um pouco para garantir que os elementos foram carregados
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    try
                    {
                        // Encontrar os elementos do spinner usando FindName recursivo
                        var spinnerTransform = FindVisualChild<RotateTransform>(LoadingIndicator, "LoadingSpinnerTransform");
                        var spinnerInner = FindVisualChild<RotateTransform>(LoadingIndicator, "LoadingSpinnerInner");

                        if (spinnerTransform != null)
                        {
                            // Animação para o círculo externo
                            var outerAnimation = new DoubleAnimation
                            {
                                From = 0,
                                To = 360,
                                Duration = new Duration(TimeSpan.FromSeconds(1.5)),
                                RepeatBehavior = RepeatBehavior.Forever
                            };
                            spinnerTransform.BeginAnimation(RotateTransform.AngleProperty, outerAnimation);

                            // Animação para o círculo interno (sentido contrário)
                            if (spinnerInner != null)
                            {
                                var innerAnimation = new DoubleAnimation
                                {
                                    From = 180,
                                    To = 540,
                                    Duration = new Duration(TimeSpan.FromSeconds(1.2)),
                                    RepeatBehavior = RepeatBehavior.Forever
                                };
                                spinnerInner.BeginAnimation(RotateTransform.AngleProperty, innerAnimation);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log($"Erro ao iniciar animação do spinner: {ex.Message}");
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
            catch (Exception ex)
            {
                Log($"Erro ao agendar animação do spinner: {ex.Message}");
            }
        }

        private T? FindVisualChild<T>(DependencyObject parent, string name) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                
                if (child is T && (child as FrameworkElement)?.Name == name)
                {
                    return child as T;
                }

                var childOfChild = FindVisualChild<T>(child, name);
                if (childOfChild != null)
                    return childOfChild;
            }
            return null;
        }


        private void LoadRawgGameInfo(RawgGameInfo rawgInfo)
        {
            // Atualizar subtítulo com informações da RAWG
            var subtitleParts = new List<string>();
            
            if (rawgInfo.Genres != null && rawgInfo.Genres.Count > 0)
            {
                var genres = string.Join(" • ", rawgInfo.Genres.Take(3).Select(g => g.Name));
                if (!string.IsNullOrWhiteSpace(genres))
                    subtitleParts.Add(genres);
            }
            
            if (rawgInfo.Released != null)
            {
                if (DateTime.TryParse(rawgInfo.Released, out var releaseDate))
                {
                    subtitleParts.Add(releaseDate.Year.ToString());
                }
            }
            
            if (subtitleParts.Count > 0)
            {
                GameSubtitle.Text = string.Join(" • ", subtitleParts);
            }
            
            // Não atualizar mais ratings - removido
            
            // Atualizar screenshots
            if (rawgInfo.ShortScreenshots != null && rawgInfo.ShortScreenshots.Count > 0)
            {
                var screenshotUrls = rawgInfo.ShortScreenshots
                    .Where(s => !string.IsNullOrWhiteSpace(s.Image))
                    .Select(s => s.Image!)
                    .Take(10)
                    .ToList();
                
                Debug.WriteLine($"Encontrados {screenshotUrls.Count} screenshots para carregar");
                foreach (var url in screenshotUrls)
                {
                    Debug.WriteLine($"  Screenshot URL: {url}");
                }
                
                // Card de Screenshots removido
                // ScreenshotsList.ItemsSource = screenshotUrls;
                Debug.WriteLine($"Screenshots disponíveis: {screenshotUrls.Count} (card removido)");
            }
            else
            {
                Debug.WriteLine("Nenhum screenshot disponível");
                // ScreenshotsList.ItemsSource = null;
            }
        }
        
        private void LoadSystemRequirements()
        {
            if (gameData?.SystemRequirements == null) return;

            var requirements = new List<RequirementItem>();
            var lines = gameData.SystemRequirements.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed)) continue;

                string icon = "•";
                if (trimmed.StartsWith("OS:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("Operating System:", StringComparison.OrdinalIgnoreCase))
                    icon = "🖥️";
                else if (trimmed.StartsWith("Processor:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("CPU:", StringComparison.OrdinalIgnoreCase))
                    icon = "⚙️";
                else if (trimmed.StartsWith("Memory:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("RAM:", StringComparison.OrdinalIgnoreCase))
                    icon = "💾";
                else if (trimmed.StartsWith("Graphics:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("GPU:", StringComparison.OrdinalIgnoreCase))
                    icon = "🎮";
                else if (trimmed.StartsWith("Storage:", StringComparison.OrdinalIgnoreCase) ||
                         trimmed.StartsWith("Hard Drive:", StringComparison.OrdinalIgnoreCase))
                    icon = "💿";
                else if (trimmed.StartsWith("DirectX:", StringComparison.OrdinalIgnoreCase))
                    icon = "📦";
                else if (trimmed.StartsWith("Network:", StringComparison.OrdinalIgnoreCase))
                    icon = "🌐";
                else if (trimmed.StartsWith("Sound Card:", StringComparison.OrdinalIgnoreCase))
                    icon = "🔊";
                else if (trimmed.StartsWith("Additional Notes:", StringComparison.OrdinalIgnoreCase))
                    icon = "📝";

                requirements.Add(new RequirementItem { Icon = icon, Text = trimmed });
            }

            RequirementsList.ItemsSource = requirements;
        }

        private async void DownloadButton_Click(object sender, RoutedEventArgs e)
        {
            var client = TorrentClientChecker.CheckForInstalledClients();
            
            if (client == null)
            {
                var result = MessageBox.Show(
                    "No torrent client found. Would you like to install qBittorrent?",
                    "Torrent Client Required",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    await TorrentClientChecker.InstallQBittorrentAsync();
                }
            }
            else
            {
                try
                {
                    var magnetLink = currentGame?.MagnetLink;
                    if (!string.IsNullOrWhiteSpace(magnetLink))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = magnetLink,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        MessageBox.Show("Magnet link não disponível para este jogo.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error opening magnet link: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task CheckTorrentClientsAsync()
        {
            Log("CheckTorrentClientsAsync iniciado");
            try
            {
                await Task.Run(() =>
                {
                    Log("Verificando clientes torrent...");
                    var client = TorrentClientChecker.CheckForInstalledClients();
                    Log($"Cliente encontrado: {client != null}");
                });
                Log("CheckTorrentClientsAsync concluído");
            }
            catch (Exception ex)
            {
                Log($"ERRO em CheckTorrentClientsAsync: {ex.Message}");
                throw;
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // Fechar todas as janelas e encerrar o aplicativo completamente
            Application.Current.Shutdown();
        }
        
        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            // Bloquear qualquer tentativa de restaurar/maximizar enquanto estiver oculto
            if (this.Visibility == Visibility.Hidden)
            {
                this.WindowState = WindowState.Normal;
                this.Visibility = Visibility.Hidden;
                Debug.WriteLine("Tentativa de restaurar MainWindow bloqueada - ainda aguardando splash");
            }
        }
        
        private void DownloadButton_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var downloadImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "download.png");
                
                if (!File.Exists(downloadImagePath))
                {
                    var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.FullName;
                    if (!string.IsNullOrEmpty(projectRoot))
                    {
                        var alternativePath = Path.Combine(projectRoot, "download.png");
                        if (File.Exists(alternativePath))
                        {
                            downloadImagePath = alternativePath;
                        }
                    }
                }
                
                if (File.Exists(downloadImagePath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(downloadImagePath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    // Redimensionar para manter proporção (1112x273 -> 320x79)
                    var aspectRatio = 273.0 / 1112.0; // altura/largura
                    bitmap.DecodePixelWidth = 320;
                    bitmap.DecodePixelHeight = (int)(320 * aspectRatio);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    
                    if (DownloadButtonImage != null)
                    {
                        DownloadButtonImage.Source = bitmap;
                        Debug.WriteLine($"Imagem de download carregada com sucesso (redimensionada para {bitmap.PixelWidth}x{bitmap.PixelHeight})");
                    }
                }
                else
                {
                    Debug.WriteLine($"download.png não encontrado em: {downloadImagePath}");
                    // Tentar carregar como recurso
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri("pack://application:,,,/download.png", UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        // Redimensionar para manter proporção (1112x273 -> 320x79)
                        var aspectRatio = 273.0 / 1112.0; // altura/largura
                        bitmap.DecodePixelWidth = 320;
                        bitmap.DecodePixelHeight = (int)(320 * aspectRatio);
                        bitmap.EndInit();
                        bitmap.Freeze();
                        
                        if (DownloadButtonImage != null)
                        {
                            DownloadButtonImage.Source = bitmap;
                            Debug.WriteLine($"Imagem de download carregada como recurso (redimensionada para {bitmap.PixelWidth}x{bitmap.PixelHeight})");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao carregar download.png como recurso: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao carregar imagem de download: {ex.Message}");
            }
        }
        
        private void HomeBannerImage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var bannerPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banner_home.png");
                
                // Se não encontrar na pasta do executável, tentar na pasta raiz do projeto
                if (!File.Exists(bannerPath))
                {
                    var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.FullName;
                    if (!string.IsNullOrEmpty(projectRoot))
                    {
                        var alternativePath = Path.Combine(projectRoot, "banner_home.png");
                        if (File.Exists(alternativePath))
                        {
                            bannerPath = alternativePath;
                        }
                    }
                }
                
                if (File.Exists(bannerPath))
                {
                    Debug.WriteLine($"Carregando banner home de: {bannerPath}");
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(bannerPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    
                    if (sender is Image image)
                    {
                        image.Source = bitmap;
                        Debug.WriteLine("Banner home carregado com sucesso");
                    }
                }
                else
                {
                    Debug.WriteLine($"Banner home não encontrado em: {bannerPath}");
                    // Tentar carregar como recurso
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri("pack://application:,,,/banner_home.png", UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        
                        if (sender is Image image)
                        {
                            image.Source = bitmap;
                            Debug.WriteLine("Banner home carregado como recurso");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao carregar banner home como recurso: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao carregar banner home: {ex.Message}");
            }
        }

        private void LogoImage_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo.png");
                
                // Se não encontrar na pasta do executável, tentar na pasta raiz do projeto
                if (!File.Exists(logoPath))
                {
                    var projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.Parent?.Parent?.FullName;
                    if (!string.IsNullOrEmpty(projectRoot))
                    {
                        var alternativePath = Path.Combine(projectRoot, "logo.png");
                        if (File.Exists(alternativePath))
                        {
                            logoPath = alternativePath;
                        }
                    }
                }
                
                if (File.Exists(logoPath))
                {
                    Debug.WriteLine($"Carregando logo de: {logoPath}");
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(logoPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    
                    if (sender is Image image)
                    {
                        image.Source = bitmap;
                        Debug.WriteLine("Logo carregada com sucesso");
                    }
                }
                else
                {
                    Debug.WriteLine($"Logo não encontrada em: {logoPath}");
                    // Tentar carregar como recurso
                    try
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri("pack://application:,,,/logo.png", UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        
                        if (sender is Image image)
                        {
                            image.Source = bitmap;
                            Debug.WriteLine("Logo carregada como recurso");
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao carregar logo como recurso: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erro ao carregar logo: {ex.Message}");
                Log($"Erro ao carregar logo: {ex.Message}");
            }
        }
        
        // Card de Screenshots removido
        /*
        private void ScreenshotImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Image image && image.DataContext is string url && !string.IsNullOrWhiteSpace(url))
            {
                // Carregar imagem de forma assíncrona
                _ = Task.Run(async () =>
                {
                    try
                    {
                        Debug.WriteLine($"Carregando screenshot: {url}");
                        using var httpClient = new HttpClient();
                        httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                        httpClient.Timeout = TimeSpan.FromSeconds(15);
                        
                        var imageBytes = await httpClient.GetByteArrayAsync(url);
                        
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                // Verificar se ainda é a mesma URL
                                if (image.DataContext as string != url) return;
                                
                                var bitmap = new BitmapImage();
                                using (var stream = new MemoryStream(imageBytes))
                                {
                                    bitmap.BeginInit();
                                    bitmap.StreamSource = stream;
                                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                    bitmap.DecodePixelWidth = 600;
                                    bitmap.DecodePixelHeight = 360;
                                    bitmap.EndInit();
                                    bitmap.Freeze();
                                }
                                
                                if (image.DataContext as string == url)
                                {
                                    image.Source = bitmap;
                                    Debug.WriteLine($"Screenshot carregado: {url}");
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Erro ao criar bitmap do screenshot: {ex.Message}");
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Erro ao baixar screenshot {url}: {ex.Message}");
                    }
                });
            }
        }
        */
    }

    public class RequirementItem
    {
        public string Icon { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}
