using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GameDownloader
{
    public partial class GameLibraryView : UserControl
    {
        public event EventHandler<GameInfo>? GameSelected;

        private List<GameInfo> allGames = new();
        private List<GameInfo> filteredGames = new();
        private const int GamesPerPage = 10;
        
        public static readonly DependencyProperty CurrentPageProperty =
            DependencyProperty.Register("CurrentPage", typeof(int), typeof(GameLibraryView), new PropertyMetadata(1));

        public int CurrentPage
        {
            get { return (int)GetValue(CurrentPageProperty); }
            set { SetValue(CurrentPageProperty, value); }
        }
        
        private int totalPages = 1;

        public GameLibraryView()
        {
            InitializeComponent();
        }

        public void LoadGames(List<GameInfo> games)
        {
            allGames = games;
            filteredGames = games;
            CurrentPage = 1;
            
            // Verificar quantos jogos têm banners
            var gamesWithBanners = games.Count(g => !string.IsNullOrWhiteSpace(g.BannerUrl));
            System.Diagnostics.Debug.WriteLine($"Total de jogos: {games.Count}, Jogos com banners: {gamesWithBanners}");
            
            UpdatePagination();
        }
        
        public void RefreshGamesList()
        {
            // Usar BeginInvoke para não bloquear a UI
            Application.Current.Dispatcher.BeginInvoke(new System.Action(() =>
            {
                GamesList.Items.Refresh();
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private System.Windows.Threading.DispatcherTimer? searchTimer;
        
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Debounce: aguardar 150ms antes de filtrar
            if (searchTimer == null)
            {
                searchTimer = new System.Windows.Threading.DispatcherTimer();
                searchTimer.Interval = TimeSpan.FromMilliseconds(150);
                searchTimer.Tick += (s, args) =>
                {
                    searchTimer.Stop();
                    PerformSearch();
                };
            }
            
            searchTimer.Stop();
            searchTimer.Start();
        }
        
        private void PerformSearch()
        {
            var searchText = SearchBox.Text?.ToLower() ?? string.Empty;
            
            if (string.IsNullOrWhiteSpace(searchText))
            {
                filteredGames = allGames;
            }
            else
            {
                filteredGames = allGames
                    .Where(g => g.Name.ToLower().Contains(searchText) || 
                               (g.Title?.ToLower().Contains(searchText) ?? false))
                    .ToList();
            }
            
            CurrentPage = 1;
            UpdatePagination();
        }
        
        private void UpdatePagination()
        {
            totalPages = (int)Math.Ceiling((double)filteredGames.Count / GamesPerPage);
            if (totalPages == 0) totalPages = 1;
            
            if (CurrentPage > totalPages)
                CurrentPage = totalPages;
            
            // Atualizar lista de jogos da página atual
            var startIndex = (CurrentPage - 1) * GamesPerPage;
            var pageGames = filteredGames.Skip(startIndex).Take(GamesPerPage).ToList();
            GamesList.ItemsSource = null; // Limpar primeiro para forçar re-renderização
            GamesList.ItemsSource = pageGames;
            
            // Atualizar botões de navegação
            PrevButton.IsEnabled = CurrentPage > 1;
            NextButton.IsEnabled = CurrentPage < totalPages;
            
            // Atualizar números de página
            UpdatePageNumbers();
            
            // Aguardar renderização e carregar banners
            Application.Current.Dispatcher.BeginInvoke(new System.Action(() =>
            {
                LoadBannersForCurrentPage();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
        
        private void LoadBannersForCurrentPage()
        {
            try
            {
                // Aguardar um pouco mais para garantir que os elementos foram renderizados
                System.Threading.Thread.Sleep(100);
                
                // Encontrar todos os Borders renderizados no ItemsControl
                var borders = FindVisualChildren<Border>(GamesList);
                System.Diagnostics.Debug.WriteLine($"LoadBannersForCurrentPage: Encontrados {borders.Count} Borders no ItemsControl");
                
                int loadedCount = 0;
                foreach (var border in borders)
                {
                    if (border.DataContext is GameInfo game)
                    {
                        var image = FindVisualChild<Image>(border);
                        if (image != null)
                        {
                            if (!string.IsNullOrWhiteSpace(game.BannerUrl))
                            {
                                System.Diagnostics.Debug.WriteLine($"Carregando banner para {game.Name}: {game.BannerUrl}");
                                image.DataContext = game;
                                LoadGameBanner(image, game);
                                loadedCount++;
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"Jogo {game.Name} não tem BannerUrl");
                            }
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"Imagem não encontrada no Border para {game.Name}");
                        }
                    }
                }
                
                System.Diagnostics.Debug.WriteLine($"LoadBannersForCurrentPage: {loadedCount} banners iniciados para carregamento");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro em LoadBannersForCurrentPage: {ex.Message}\n{ex.StackTrace}");
            }
        }
        
        private void UpdatePageNumbers()
        {
            var pageNumbers = new List<int>();
            
            // Mostrar até 7 números de página
            int startPage = Math.Max(1, CurrentPage - 3);
            int endPage = Math.Min(totalPages, startPage + 6);
            
            // Ajustar se estiver no final
            if (endPage - startPage < 6)
            {
                startPage = Math.Max(1, endPage - 6);
            }
            
            for (int i = startPage; i <= endPage; i++)
            {
                pageNumbers.Add(i);
            }
            
            PageNumbersContainer.ItemsSource = null; // Limpar primeiro
            PageNumbersContainer.ItemsSource = pageNumbers;
            
            // Atualizar estilo dos botões após renderização
            Application.Current.Dispatcher.BeginInvoke(new System.Action(() =>
            {
                UpdatePageButtonStyles();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
        
        private void UpdatePageButtonStyles()
        {
            foreach (var item in PageNumbersContainer.Items)
            {
                var container = PageNumbersContainer.ItemContainerGenerator.ContainerFromItem(item);
                if (container != null)
                {
                    var button = FindVisualChild<Button>(container);
                    if (button != null && button.Tag is int pageNum)
                    {
                        if (pageNum == CurrentPage)
                        {
                            button.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 20, 60)); // AccentBrush (vermelho #DC143C)
                            button.Foreground = System.Windows.Media.Brushes.White;
                            button.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 20, 60));
                        }
                        else
                        {
                            button.Background = System.Windows.Media.Brushes.Transparent;
                            button.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(199, 213, 224)); // PrimaryTextBrush
                            button.BorderBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 71, 94)); // BorderBrush
                        }
                    }
                }
            }
        }
        
        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    return result;
                
                var childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                    return childOfChild;
            }
            return null;
        }
        
        private static List<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            var results = new List<T>();
            if (parent == null) return results;
            
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                    results.Add(result);
                
                results.AddRange(FindVisualChildren<T>(child));
            }
            return results;
        }
        
        private void PrevButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                UpdatePagination();
            }
        }
        
        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentPage < totalPages)
            {
                CurrentPage++;
                UpdatePagination();
            }
        }
        
        private void PageNumberButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int pageNum)
            {
                CurrentPage = pageNum;
                UpdatePagination();
            }
        }

        private void GameCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is GameInfo game)
            {
                GameSelected?.Invoke(this, game);
            }
        }

        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left && e.ClickCount == 1)
            {
                var window = Window.GetWindow(this);
                if (window != null)
                {
                    window.DragMove();
                }
            }
        }
        
        private void GameCard_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is Border border && border.DataContext is GameInfo game)
            {
                System.Diagnostics.Debug.WriteLine($"GameCard_Loaded: {game.Name}, BannerUrl: {game.BannerUrl ?? "NULL"}");
                
                // Encontrar a imagem dentro do Border
                var image = FindVisualChild<Image>(border);
                if (image != null)
                {
                    // Definir DataContext da imagem explicitamente
                    image.DataContext = game;
                    
                    // Aguardar um pouco para garantir que o DataContext está definido
                    Application.Current.Dispatcher.BeginInvoke(new System.Action(() =>
                    {
                        LoadGameBanner(image, game);
                    }), System.Windows.Threading.DispatcherPriority.Loaded);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Imagem não encontrada no Border para {game.Name}");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"GameCard_Loaded: DataContext não é GameInfo ou Border é null");
            }
        }
        
        private void LoadGameBanner(Image image, GameInfo game)
        {
            System.Diagnostics.Debug.WriteLine($"LoadGameBanner chamado para: {game.Name}, BannerUrl: {game.BannerUrl ?? "NULL"}");
            
            if (string.IsNullOrWhiteSpace(game.BannerUrl))
            {
                System.Diagnostics.Debug.WriteLine($"BannerUrl vazio para {game.Name}");
                image.Source = null;
                return;
            }
            
            try
            {
                // Carregar imagem de forma assíncrona sem bloquear a UI
                _ = Task.Run(async () =>
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"Iniciando download do banner: {game.BannerUrl} para {game.Name}");
                        
                        // Baixar imagem em background
                        using var httpClient = new System.Net.Http.HttpClient();
                        httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
                        httpClient.Timeout = TimeSpan.FromSeconds(15);
                        
                        var imageBytes = await httpClient.GetByteArrayAsync(game.BannerUrl);
                        System.Diagnostics.Debug.WriteLine($"Banner baixado: {imageBytes.Length} bytes para {game.Name}");
                        
                        // Criar bitmap na thread da UI
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                // Verificar se ainda é o mesmo jogo (pode ter mudado durante o carregamento)
                                if (image.DataContext != game)
                                {
                                    System.Diagnostics.Debug.WriteLine($"DataContext mudou durante carregamento de {game.Name}");
                                    return;
                                }
                                
                                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                                using (var stream = new System.IO.MemoryStream(imageBytes))
                                {
                                    bitmap.BeginInit();
                                    bitmap.StreamSource = stream;
                                    bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                                    bitmap.DecodePixelWidth = 400; // Limitar para performance
                                    bitmap.DecodePixelHeight = 300;
                                    bitmap.EndInit();
                                    bitmap.Freeze();
                                }
                                
                                // Verificar novamente antes de aplicar
                                if (image.DataContext == game)
                                {
                                    image.Source = bitmap;
                                    System.Diagnostics.Debug.WriteLine($"Banner aplicado com sucesso: {game.Name}");
                                }
                                else
                                {
                                    System.Diagnostics.Debug.WriteLine($"DataContext mudou antes de aplicar banner para {game.Name}");
                                }
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"Erro ao criar bitmap para {game.BannerUrl}: {ex.Message}\n{ex.StackTrace}");
                            }
                        });
                    }
                    catch (System.Net.Http.HttpRequestException httpEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erro HTTP ao baixar banner {game.BannerUrl} para {game.Name}: {httpEx.Message}");
                    }
                    catch (TaskCanceledException timeoutEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Timeout ao baixar banner {game.BannerUrl} para {game.Name}: {timeoutEx.Message}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erro ao baixar banner {game.BannerUrl} para {game.Name}: {ex.Message}\n{ex.StackTrace}");
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao processar banner para {game.Name}: {ex.Message}\n{ex.StackTrace}");
            }
        }
    }
}
