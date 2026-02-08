using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Data.Sqlite;
using System.Diagnostics;

namespace GameDownloader
{
    public partial class App : Application
    {
        private static void Log(string message)
        {
            var logFile = Path.Combine(Path.GetTempPath(), "GameDownloader.log");
            var logMessage = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";
            Debug.WriteLine(logMessage);
            try
            {
                File.AppendAllText(logFile, logMessage + Environment.NewLine);
            }
            catch { }
        }

        protected override async void OnStartup(StartupEventArgs e)
        {
            Log("=== INÍCIO DO OnStartup ===");
            
            try
            {
                base.OnStartup(e);
                Log("base.OnStartup() executado com sucesso");
                
                // Mostrar banner de splash primeiro
                Log("Mostrando banner de splash...");
                var splashBanner = new SplashScreen();
                var splashStartTime = DateTime.Now;
                splashBanner.Show();
                splashBanner.Activate();
                splashBanner.Focus();
                Log("Banner de splash exibido e centralizado");
                
                // Processar eventos da UI para garantir que a splash seja renderizada
                await Task.Delay(100);
                Application.Current.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                
                // Verificar se o banco está completo
                var dbFile = Path.Combine(Path.GetTempPath(), "database", "games.db");
                Log($"Caminho do banco de dados: {dbFile}");
                
                var needsUpdate = !File.Exists(dbFile) || !IsDatabaseComplete(dbFile);
                Log($"NeedsUpdate: {needsUpdate}");
                
                if (needsUpdate)
                {
                    Log("Iniciando processo de atualização do banco de dados...");
                    // Mostrar splash screen de carregamento com barra de progresso
                    var splashData = CreateSplashScreen();
                    Log("Splash screen criado");
                    
                    try
                    {
                        splashData.Window.Show();
                        Log("Splash screen exibido");
                        
                        // Fazer scraping completo ANTES de abrir a janela principal
                        await DownloadCompleteDatabaseAsync(splashData);
                        Log("DownloadCompleteDatabaseAsync concluído");
                    }
                    catch (Exception ex)
                    {
                        Log($"ERRO em DownloadCompleteDatabaseAsync: {ex.Message}");
                        Log($"StackTrace: {ex.StackTrace}");
                        MessageBox.Show($"Erro ao baixar base de dados: {ex.Message}\n\nO programa continuará com dados limitados.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    finally
                    {
                        splashData.Window.Close();
                        Log("Splash screen fechado");
                    }
                }
                
                Log("Criando MainWindow (oculto)...");
                // Criar MainWindow mas mantê-lo completamente oculto
                var mainWindow = new MainWindow();
                Log("MainWindow criado");
                
                // Definir como janela principal da aplicação
                MainWindow = mainWindow;
                Log("MainWindow definido como janela principal");
                
                // Manter completamente oculto e bloqueado
                mainWindow.Visibility = Visibility.Hidden;
                mainWindow.ShowInTaskbar = false; // Não mostrar na barra de tarefas
                mainWindow.ResizeMode = ResizeMode.NoResize;
                mainWindow.WindowState = WindowState.Normal; // Mas não mostrar
                Log("MainWindow mantido oculto e bloqueado");
                
                // Aguardar pelo menos 30 segundos desde o início da splash screen
                var elapsedTime = (DateTime.Now - splashStartTime).TotalSeconds;
                var remainingTime = 30.0 - elapsedTime;
                
                if (remainingTime > 0)
                {
                    Log($"Aguardando {remainingTime:F1} segundos restantes para completar 30 segundos de splash screen...");
                    await Task.Delay(TimeSpan.FromSeconds(remainingTime));
                }
                
                // Fechar splash screen
                if (splashBanner != null && splashBanner.IsLoaded)
                {
                    splashBanner.Close();
                    Log("Banner de splash fechado - 30 segundos completos");
                    
                    // Aguardar um pouco para garantir que a splash foi completamente fechada
                    await Task.Delay(300);
                    Log("Aguardou 300ms após fechar splash");
                }
                
                // Mostrar tela de login
                Log("Mostrando tela de login...");
                var loginWindow = new LoginWindow();
                loginWindow.ShowDialog();
                Log("Tela de login fechada");
                
                // Verificar se o login foi bem-sucedido
                if (!loginWindow.IsAuthenticated)
                {
                    Log("Login não autenticado - encerrando aplicação");
                    Shutdown();
                    return;
                }
                
                Log("Login autenticado com sucesso");
                
                // Agora mostrar e permitir maximizar a janela principal
                mainWindow.ShowInTaskbar = true;
                mainWindow.ResizeMode = ResizeMode.CanResize;
                mainWindow.Visibility = Visibility.Visible;
                mainWindow.WindowState = WindowState.Normal;
                mainWindow.Show();
                Log("MainWindow mostrado e desbloqueado");
                
                // Verificar se a janela tem tamanho válido
                Log($"MainWindow Width: {mainWindow.Width}, Height: {mainWindow.Height}");
                Log($"MainWindow Left: {mainWindow.Left}, Top: {mainWindow.Top}");
                
                // Forçar posição centralizada manualmente se necessário
                if (double.IsNaN(mainWindow.Left) || double.IsNaN(mainWindow.Top))
                {
                    Log("Posição é NaN, calculando posição centralizada...");
                    var screenWidth = System.Windows.SystemParameters.PrimaryScreenWidth;
                    var screenHeight = System.Windows.SystemParameters.PrimaryScreenHeight;
                    mainWindow.Left = (screenWidth - mainWindow.Width) / 2;
                    mainWindow.Top = (screenHeight - mainWindow.Height) / 2;
                    Log($"Posição definida: Left={mainWindow.Left}, Top={mainWindow.Top}");
                }
                
                // Aguardar um pouco para garantir que a janela seja renderizada
                await Task.Delay(200);
                Log("Aguardou 200ms após Show()");
                
                // Verificar se a janela ainda está visível
                Log($"MainWindow.Visibility após Show: {mainWindow.Visibility}");
                Log($"MainWindow.IsVisible: {mainWindow.IsVisible}");
                Log($"MainWindow.IsLoaded: {mainWindow.IsLoaded}");
                Log($"MainWindow.WindowState: {mainWindow.WindowState}");
                
                if (mainWindow.Visibility != Visibility.Visible)
                {
                    Log("ERRO: Janela não está visível! Tentando corrigir...");
                    mainWindow.Visibility = Visibility.Visible;
                }
                
                if (!mainWindow.IsVisible)
                {
                    Log("ERRO: IsVisible é false! Tentando corrigir...");
                    mainWindow.Show();
                }
                
                mainWindow.Activate();
                Log("MainWindow.Activate() executado");
                
                mainWindow.Focus();
                Log("MainWindow.Focus() executado");
                
                mainWindow.BringIntoView();
                Log("MainWindow.BringIntoView() executado");
                
                // Forçar atualização da janela
                mainWindow.UpdateLayout();
                Log("MainWindow.UpdateLayout() executado");
                
                // Verificar novamente
                Log($"MainWindow.Visibility final: {mainWindow.Visibility}");
                Log($"MainWindow.IsVisible final: {mainWindow.IsVisible}");
                Log($"MainWindow.WindowState final: {mainWindow.WindowState}");
                
                Log("=== FIM DO OnStartup ===");
            }
            catch (Exception ex)
            {
                Log($"ERRO CRÍTICO no OnStartup: {ex.Message}");
                Log($"Tipo da exceção: {ex.GetType().FullName}");
                Log($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Log($"InnerException: {ex.InnerException.Message}");
                    Log($"InnerException StackTrace: {ex.InnerException.StackTrace}");
                }
                MessageBox.Show($"Erro ao iniciar aplicação: {ex.Message}\n\nVerifique o arquivo de log em: {Path.Combine(Path.GetTempPath(), "GameDownloader.log")}", "Erro Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }

        private bool IsDatabaseComplete(string dbFile)
        {
            try
            {
                Log($"Verificando se banco está completo: {dbFile}");
                if (!File.Exists(dbFile))
                {
                    Log("Arquivo do banco não existe");
                    return false;
                }
                    
                using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbFile}");
                connection.Open();
                Log("Conexão com banco aberta");
                
                // Verificar se a tabela existe
                var tableCheck = connection.CreateCommand();
                tableCheck.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Games'";
                var tableExists = tableCheck.ExecuteScalar() != null;
                Log($"Tabela Games existe: {tableExists}");
                
                if (!tableExists)
                    return false;
                
                var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM Games WHERE BannerUrl IS NOT NULL AND BannerUrl != '' AND MagnetLink IS NOT NULL AND MagnetLink != ''";
                var count = Convert.ToInt64(command.ExecuteScalar());
                Log($"Jogos com dados completos: {count}");
                
                // Considerar completo se tiver pelo menos 500 jogos com dados completos (capas e links magnéticos)
                var isComplete = count >= 500;
                Log($"Banco está completo: {isComplete}");
                return isComplete;
            }
            catch (Exception ex)
            {
                Log($"Erro ao verificar banco: {ex.Message}");
                return false;
            }
        }

        private class SplashScreenData
        {
            public Window Window { get; set; } = null!;
            public System.Windows.Controls.ProgressBar ProgressBar { get; set; } = null!;
            public System.Windows.Controls.TextBlock ProgressText { get; set; } = null!;
            public System.Windows.Controls.TextBlock EtaText { get; set; } = null!;
        }

        private SplashScreenData CreateSplashScreen()
        {
            var splash = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Black,
                Width = 500,
                Height = 250,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ShowInTaskbar = false
            };
            
            var grid = new System.Windows.Controls.Grid
            {
                Margin = new Thickness(30)
            };
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new System.Windows.GridLength(1, System.Windows.GridUnitType.Star) });
            
            var titleText = new System.Windows.Controls.TextBlock
            {
                Text = "Baixando base de dados completa...",
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };
            System.Windows.Controls.Grid.SetRow(titleText, 0);
            
            var progressBar = new System.Windows.Controls.ProgressBar
            {
                Height = 25,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Margin = new Thickness(0, 0, 0, 10)
            };
            System.Windows.Controls.Grid.SetRow(progressBar, 1);
            
            var progressText = new System.Windows.Controls.TextBlock
            {
                Text = "Iniciando...",
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 12,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 0, 0, 5)
            };
            System.Windows.Controls.Grid.SetRow(progressText, 2);
            
            var etaText = new System.Windows.Controls.TextBlock
            {
                Text = "",
                Foreground = System.Windows.Media.Brushes.Gray,
                FontSize = 11,
                TextAlignment = TextAlignment.Center
            };
            System.Windows.Controls.Grid.SetRow(etaText, 3);
            
            grid.Children.Add(titleText);
            grid.Children.Add(progressBar);
            grid.Children.Add(progressText);
            grid.Children.Add(etaText);
            
            splash.Content = grid;
            
            return new SplashScreenData
            {
                Window = splash,
                ProgressBar = progressBar,
                ProgressText = progressText,
                EtaText = etaText
            };
        }
        
        private async Task DownloadCompleteDatabaseAsync(SplashScreenData splashData)
        {
            var progressBar = splashData.ProgressBar;
            var progressText = splashData.ProgressText;
            var etaText = splashData.EtaText;
            
            var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            
            var fitGirlService = new FitGirlRepacksService(httpClient);
            
            var startTime = DateTime.Now;
            var processedItems = 0;
            var totalItems = 131; // 131 páginas inicialmente
            
            // Atualizar progresso
            Application.Current.Dispatcher.Invoke(() =>
            {
                progressText.Text = "Baixando lista de jogos (0/131 páginas)...";
                progressBar.Value = 0;
            });
            
            // Fazer scraping de todas as páginas com progresso
            List<GameInfo>? games = null;
            try
            {
                games = await fitGirlService.GetAllGamesAsync(true, (current, total, message) =>
                {
                    processedItems = current;
                    totalItems = total;
                    
                    var elapsed = DateTime.Now - startTime;
                    var itemsPerSecond = processedItems > 0 ? processedItems / elapsed.TotalSeconds : 0;
                    var remainingItems = totalItems - processedItems;
                    var etaSeconds = itemsPerSecond > 0 ? remainingItems / itemsPerSecond : 0;
                    var eta = TimeSpan.FromSeconds(etaSeconds);
                    
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var progress = totalItems > 0 ? (processedItems * 50.0 / totalItems) : 0; // 50% para páginas
                        progressBar.Value = progress;
                        progressText.Text = message ?? "Processando...";
                        etaText.Text = eta.TotalSeconds > 0 ? $"Tempo restante: {eta.Minutes:D2}:{eta.Seconds:D2}" : "";
                    });
                });
            }
            catch (Exception ex)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    progressText.Text = $"Erro: {ex.Message}";
                });
                throw;
            }
            
            if (games == null || games.Count == 0)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    progressText.Text = "Nenhum jogo encontrado!";
                });
                return;
            }
            
            Application.Current.Dispatcher.Invoke(() =>
            {
                progressText.Text = $"Encontrados {games.Count} jogos. Baixando detalhes...";
            });
            
            // Baixar detalhes completos de cada jogo (banner, magnet, tamanho)
            var totalGames = games.Count;
            
            var processed = 0;
            var semaphore = new System.Threading.SemaphoreSlim(3);
            var detailsStartTime = DateTime.Now;
            
            var tasks = games!.Select(async game =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var details = await fitGirlService.GetGameDetailsAsync(game.Url);
                    
                    // Atualizar com detalhes completos
                    game.BannerUrl = details.BannerUrl ?? game.BannerUrl;
                    game.MagnetLink = details.MagnetLink ?? game.MagnetLink;
                    game.Size = details.Size ?? game.Size;
                    game.Version = details.Version ?? game.Version;
                    game.Description = details.Description ?? game.Description;
                    
                    var currentProcessed = System.Threading.Interlocked.Increment(ref processed);
                    var elapsed = DateTime.Now - detailsStartTime;
                    var itemsPerSecond = currentProcessed > 0 ? currentProcessed / elapsed.TotalSeconds : 0;
                    var remaining = totalGames - currentProcessed;
                    var etaSeconds = itemsPerSecond > 0 ? remaining / itemsPerSecond : 0;
                    var eta = TimeSpan.FromSeconds(etaSeconds);
                    
                    // Progresso geral: 50% para páginas, 50% para detalhes
                    var pagesProgress = 50.0; // Já completado
                    var detailsProgress = (currentProcessed * 50.0 / totalGames);
                    var overallProgress = pagesProgress + detailsProgress;
                    
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        progressBar.Value = overallProgress;
                        progressText.Text = $"Processando detalhes: {currentProcessed}/{totalGames} jogos...";
                        etaText.Text = eta.TotalSeconds > 0 ? $"Tempo restante: {eta.Minutes:D2}:{eta.Seconds:D2}" : "";
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Erro ao processar {game.Name}: {ex.Message}");
                }
                finally
                {
                    semaphore.Release();
                }
            });
            
            await Task.WhenAll(tasks);
            
            // Salvar base de dados completa no SQLite
            Application.Current.Dispatcher.Invoke(() =>
            {
                progressText.Text = "Salvando base de dados...";
                progressBar.Value = 95;
                etaText.Text = "";
            });
            
            fitGirlService.SaveGamesToDatabase(games);
            
            Application.Current.Dispatcher.Invoke(() =>
            {
                progressText.Text = "Concluído!";
                progressBar.Value = 100;
                etaText.Text = "";
            });
            
            await Task.Delay(500);
        }
    }
}
