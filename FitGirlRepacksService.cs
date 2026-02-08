using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace GameDownloader
{
    public class GameInfo : System.ComponentModel.INotifyPropertyChanged
    {
        private string? _bannerUrl;
        
        public string Name { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string? BannerUrl 
        { 
            get => _bannerUrl;
            set
            {
                if (_bannerUrl != value)
                {
                    _bannerUrl = value;
                    OnPropertyChanged(nameof(BannerUrl));
                }
            }
        }
        public string? MagnetLink { get; set; }
        public string? Description { get; set; }
        public string? Version { get; set; }
        public string? Size { get; set; }
        
        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
        
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(propertyName));
        }
    }

    public class FitGirlRepacksService
    {
        private readonly HttpClient httpClient;
        private const string BaseUrl = "https://fitgirl-repacks.site/all-my-repacks-a-z/";
        private readonly string cacheDirectory;
        private readonly string dbFile;

        public FitGirlRepacksService(HttpClient httpClient)
        {
            this.httpClient = httpClient;
            this.httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            
            // Criar pasta database em %TEMP% se não existir
            cacheDirectory = Path.Combine(Path.GetTempPath(), "database");
            if (!Directory.Exists(cacheDirectory))
            {
                Directory.CreateDirectory(cacheDirectory);
            }
            
            dbFile = Path.Combine(cacheDirectory, "games.db");
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={dbFile}");
            connection.Open();
            
            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Games (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Title TEXT NOT NULL,
                    Url TEXT NOT NULL UNIQUE,
                    BannerUrl TEXT,
                    MagnetLink TEXT,
                    Description TEXT,
                    Version TEXT,
                    Size TEXT
                );
                
                CREATE INDEX IF NOT EXISTS idx_name ON Games(Name);
                CREATE INDEX IF NOT EXISTS idx_url ON Games(Url);
            ";
            command.ExecuteNonQuery();
        }

        public async Task<List<GameInfo>> GetAllGamesAsync(bool forceUpdate = false, System.Action<int, int, string>? progressCallback = null)
        {
            // Carregar do banco de dados se não for atualização forçada
            if (!forceUpdate)
            {
                var games = LoadGamesFromDatabase();
                if (games != null && games.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"Carregados {games.Count} jogos do banco de dados");
                    return games;
                }
            }
            
            // Se não tem dados ou forceUpdate, fazer scraping
            return await ScrapeAllGamesAsync(progressCallback);
        }

        private List<GameInfo> LoadGamesFromDatabase()
        {
            var games = new List<GameInfo>();
            
            try
            {
                using var connection = new SqliteConnection($"Data Source={dbFile}");
                connection.Open();
                
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Name, Title, Url, BannerUrl, MagnetLink, Description, Version, Size FROM Games ORDER BY Name";
                
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    games.Add(new GameInfo
                    {
                        Name = reader.GetString(0),
                        Title = reader.GetString(1),
                        Url = reader.GetString(2),
                        BannerUrl = reader.IsDBNull(3) ? null : reader.GetString(3),
                        MagnetLink = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Version = reader.IsDBNull(6) ? null : reader.GetString(6),
                        Size = reader.IsDBNull(7) ? null : reader.GetString(7)
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao carregar do banco: {ex.Message}");
            }
            
            return games;
        }

        public void SaveGamesToDatabase(List<GameInfo> games)
        {
            try
            {
                using var connection = new SqliteConnection($"Data Source={dbFile}");
                connection.Open();
                
                using var transaction = connection.BeginTransaction();
                
                // Limpar tabela
                var clearCommand = connection.CreateCommand();
                clearCommand.CommandText = "DELETE FROM Games";
                clearCommand.ExecuteNonQuery();
                
                // Inserir jogos
                var insertCommand = connection.CreateCommand();
                insertCommand.CommandText = @"
                    INSERT INTO Games (Name, Title, Url, BannerUrl, MagnetLink, Description, Version, Size)
                    VALUES ($name, $title, $url, $bannerUrl, $magnetLink, $description, $version, $size)
                ";
                
                foreach (var game in games)
                {
                    insertCommand.Parameters.Clear();
                    insertCommand.Parameters.AddWithValue("$name", game.Name);
                    insertCommand.Parameters.AddWithValue("$title", game.Title);
                    insertCommand.Parameters.AddWithValue("$url", game.Url);
                    insertCommand.Parameters.AddWithValue("$bannerUrl", (object?)game.BannerUrl ?? DBNull.Value);
                    insertCommand.Parameters.AddWithValue("$magnetLink", (object?)game.MagnetLink ?? DBNull.Value);
                    insertCommand.Parameters.AddWithValue("$description", (object?)game.Description ?? DBNull.Value);
                    insertCommand.Parameters.AddWithValue("$version", (object?)game.Version ?? DBNull.Value);
                    insertCommand.Parameters.AddWithValue("$size", (object?)game.Size ?? DBNull.Value);
                    
                    insertCommand.ExecuteNonQuery();
                }
                
                transaction.Commit();
                System.Diagnostics.Debug.WriteLine($"Salvos {games.Count} jogos no banco de dados");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao salvar no banco: {ex.Message}");
            }
        }

        private async Task<List<GameInfo>> ScrapeAllGamesAsync(System.Action<int, int, string>? progressCallback = null)
        {
            var allGames = new List<GameInfo>();
            var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            
            try
            {
                // Carregar todas as páginas (1 a 131)
                var totalPages = 131;
                var semaphore = new System.Threading.SemaphoreSlim(10); // Máximo 10 requisições simultâneas
                var processedPages = 0;
                
                System.Diagnostics.Debug.WriteLine($"Iniciando scraping de {totalPages} páginas...");
                
                var pageTasks = Enumerable.Range(1, totalPages).Select(async pageNum =>
                {
                    await semaphore.WaitAsync();
                    try
                    {
                        var pageUrl = $"{BaseUrl}?lcp_page0={pageNum}#lcp_instance_0";
                        var html = await httpClient.GetStringAsync(pageUrl);
                        
                        var pageGames = ParseGamesFromHtml(html, seenUrls);
                        lock (allGames)
                        {
                            allGames.AddRange(pageGames);
                            processedPages++;
                        }
                        
                        progressCallback?.Invoke(processedPages, totalPages, $"Baixando lista de jogos ({processedPages}/{totalPages} páginas)...");
                        
                        if (pageNum % 10 == 0)
                        {
                            System.Diagnostics.Debug.WriteLine($"Página {pageNum}/{totalPages} processada. Total de jogos: {allGames.Count}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Erro ao processar página {pageNum}: {ex.Message}");
                        lock (allGames)
                        {
                            processedPages++;
                        }
                        progressCallback?.Invoke(processedPages, totalPages, $"Baixando lista de jogos ({processedPages}/{totalPages} páginas)...");
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                });
                
                await Task.WhenAll(pageTasks);
                
                System.Diagnostics.Debug.WriteLine($"Scraping concluído. Total de jogos encontrados: {allGames.Count}");
                
                // Remover duplicatas baseado no nome e ordenar
                allGames = allGames
                    .GroupBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .OrderBy(g => g.Name)
                    .ToList();
                
                System.Diagnostics.Debug.WriteLine($"Após remover duplicatas: {allGames.Count} jogos únicos");
                
                // NÃO salvar ainda - vamos salvar apenas após coletar todos os detalhes (capas e links magnéticos)
                // SaveGamesToDatabase(allGames);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching games: {ex.Message}");
            }
            
            return allGames;
        }

        public async Task LoadBannersForGamesAsync(List<GameInfo> games, System.Action<int, int>? progressCallback = null)
        {
            // Não é mais necessário - banners já estão no banco de dados
            // Este método é mantido para compatibilidade mas não faz nada
            await Task.CompletedTask;
        }

        private List<GameInfo> ParseGamesFromHtml(string html, HashSet<string> seenUrls)
        {
            var games = new List<GameInfo>();
            
            // Buscar todos os links de jogos na lista
            // Padrão específico para capturar apenas os jogos da lista principal
            var gameLinkPattern = @"<li[^>]*>\s*<a\s+href=""([^""]+)""[^>]*>([^<]+)</a>";
            var matches = Regex.Matches(html, gameLinkPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            
            // Se não encontrar com o padrão acima, tentar padrão mais genérico
            if (matches.Count == 0)
            {
                gameLinkPattern = @"<a\s+href=""([^""]+)""[^>]*>([^<]+)</a>";
                matches = Regex.Matches(html, gameLinkPattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            }
            
            foreach (Match match in matches)
            {
                if (match.Groups.Count >= 3)
                {
                    var url = match.Groups[1].Value.Trim();
                    var name = System.Net.WebUtility.HtmlDecode(match.Groups[2].Value.Trim());
                    
                    // Filtrar apenas links de jogos válidos
                    if (string.IsNullOrWhiteSpace(name) || name.Length < 3) continue;
                    if (url.StartsWith("#") || url.Contains("mailto:") || url.Contains("javascript:")) continue;
                    if (url.Contains("/category/") || url.Contains("/tag/") || url.Contains("/author/")) continue;
                    if (url.Contains("/page/") || url.Contains("/search")) continue;
                    if (url.Contains("?lcp_page")) continue; // Ignorar links de paginação
                    
                    // Normalizar URL
                    if (!url.StartsWith("http"))
                    {
                        if (url.StartsWith("/"))
                            url = "https://fitgirl-repacks.site" + url;
                        else
                            url = "https://fitgirl-repacks.site/" + url;
                    }
                    
                    // Evitar duplicatas por URL
                    lock (seenUrls)
                    {
                        if (seenUrls.Contains(url)) continue;
                        seenUrls.Add(url);
                    }
                    
                    // Filtrar nomes que parecem ser menus ou navegação
                    if (name.Equals("Home", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("About", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("Contact", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("Skip to", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("Next", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("Previous", StringComparison.OrdinalIgnoreCase))
                        continue;
                    
                    var game = new GameInfo
                    {
                        Name = name,
                        Title = name,
                        Url = url
                    };
                    
                    games.Add(game);
                }
            }
            
            return games;
        }

        public async Task<GameInfo> GetGameDetailsAsync(string gameUrl)
        {
            var gameInfo = new GameInfo { Url = gameUrl };
            
            try
            {
                var html = await httpClient.GetStringAsync(gameUrl);
                
                // Extrair título do jogo
                var titleMatch = Regex.Match(html, @"<h1[^>]*class=""entry-title""[^>]*>([^<]+)</h1>", RegexOptions.IgnoreCase);
                if (titleMatch.Success)
                {
                    gameInfo.Title = System.Net.WebUtility.HtmlDecode(titleMatch.Groups[1].Value.Trim());
                    gameInfo.Name = gameInfo.Title;
                }
                
                // Extrair magnet link
                var magnetMatch = Regex.Match(html, @"magnet:\?[^""\s<>]+", RegexOptions.IgnoreCase);
                if (magnetMatch.Success)
                {
                    gameInfo.MagnetLink = magnetMatch.Value;
                }
                
                // Extrair banner/capa - buscar imagens com decoding="async" primeiro (são as principais)
                // Padrão específico para imagens com decoding="async" e class="alignleft" ou similares
                var imgPatterns = new[]
                {
                    // Prioridade 1: Imagem com decoding="async" e class="alignleft" (geralmente é a capa principal)
                    @"<img[^>]*decoding=""async""[^>]*class=""[^""]*align[^""]*""[^>]*src=""([^""]+)""[^>]*>",
                    // Prioridade 2: Qualquer imagem com decoding="async"
                    @"<img[^>]*decoding=""async""[^>]*src=""([^""]+)""[^>]*>",
                    // Prioridade 3: Imagem com class="alignleft" ou "aligncenter"
                    @"<img[^>]*class=""[^""]*align(?:left|center)[^""]*""[^>]*src=""([^""]+)""[^>]*>",
                    // Prioridade 4: Imagens dentro do conteúdo principal (entry-content)
                    @"<div[^>]*class=""[^""]*entry-content[^""]*""[^>]*>.*?<img[^>]*src=""([^""]+)""[^>]*>",
                    // Prioridade 5: Qualquer imagem com width maior que 200
                    @"<img[^>]*width=""(\d+)""[^>]*src=""([^""]+)""[^>]*>"
                };
                
                string? bestImageUrl = null;
                int maxWidth = 0;
                bool foundPriorityImage = false;
                
                foreach (var pattern in imgPatterns)
                {
                    if (foundPriorityImage && !pattern.Contains("width")) break; // Se já encontrou imagem prioritária, só verificar por width
                    
                    var matches = Regex.Matches(html, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline);
                    foreach (Match imgMatch in matches)
                    {
                        if (imgMatch.Groups.Count >= 2)
                        {
                            // Pegar a URL (geralmente o último grupo de captura)
                            var imgUrl = imgMatch.Groups[imgMatch.Groups.Count - 1].Value.Trim();
                            
                            // Verificar width se disponível
                            int width = 0;
                            if (imgMatch.Groups.Count >= 3)
                            {
                                // Tentar pegar width do grupo anterior
                                for (int i = imgMatch.Groups.Count - 2; i >= 1; i--)
                                {
                                    if (int.TryParse(imgMatch.Groups[i].Value, out width))
                                        break;
                                }
                            }
                            
                            // Filtrar imagens muito pequenas (provavelmente ícones)
                            if (width > 0 && width < 150) continue;
                            
                            // Filtrar imagens que não são banners/capas
                            var lowerUrl = imgUrl.ToLower();
                            if (lowerUrl.Contains("avatar") || 
                                lowerUrl.Contains("icon") || 
                                lowerUrl.Contains("logo") ||
                                lowerUrl.Contains("favicon") ||
                                (lowerUrl.Contains(".gif") && !lowerUrl.Contains("banner")) ||
                                lowerUrl.Contains("wp-content/themes") ||
                                lowerUrl.Contains("emoji"))
                                continue;
                            
                            // Normalizar URL
                            if (!imgUrl.StartsWith("http"))
                            {
                                if (imgUrl.StartsWith("//"))
                                    imgUrl = "https:" + imgUrl;
                                else if (imgUrl.StartsWith("/"))
                                    imgUrl = "https://fitgirl-repacks.site" + imgUrl;
                                else
                                    imgUrl = "https://fitgirl-repacks.site/" + imgUrl;
                            }
                            
                            // Se encontrou imagem com decoding="async", usar ela (prioridade alta)
                            if (pattern.Contains("decoding") && !foundPriorityImage)
                            {
                                bestImageUrl = imgUrl;
                                maxWidth = width;
                                foundPriorityImage = true;
                                break; // Parar de procurar, já encontrou a melhor
                            }
                            
                            // Preferir imagens maiores
                            if (width > maxWidth || (width == 0 && bestImageUrl == null && !foundPriorityImage))
                            {
                                bestImageUrl = imgUrl;
                                maxWidth = width;
                            }
                        }
                    }
                    
                    if (foundPriorityImage && !pattern.Contains("width")) break;
                }
                
                if (!string.IsNullOrWhiteSpace(bestImageUrl))
                {
                    gameInfo.BannerUrl = bestImageUrl;
                    System.Diagnostics.Debug.WriteLine($"Banner encontrado para {gameInfo.Name}: {bestImageUrl}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Nenhum banner encontrado para {gameInfo.Name}");
                }
                
                // Extrair versão
                var versionMatch = Regex.Match(html, @"v\d+\.\d+(?:\.\d+)?(?:[^\s<>""]+)?", RegexOptions.IgnoreCase);
                if (versionMatch.Success)
                {
                    gameInfo.Version = versionMatch.Value;
                }
                
                // Extrair tamanho do jogo (Repack Size ou Original Size)
                // Padrões: "Repack Size: X.X GB", "Original Size: X.X GB", "Size: X.X GB"
                var sizePatterns = new[]
                {
                    @"Repack\s+Size[:\s]+([\d,]+\.?\d*)\s*(GB|MB|TB)", // Repack Size: X GB
                    @"Original\s+Size[:\s]+([\d,]+\.?\d*)\s*(GB|MB|TB)", // Original Size: X GB
                    @"Size[:\s]+([\d,]+\.?\d*)\s*(GB|MB|TB)", // Size: X GB
                    @"([\d,]+\.?\d*)\s*(GB|MB|TB)\s*(?:repack|compressed|final)", // X GB repack
                };
                
                foreach (var pattern in sizePatterns)
                {
                    var sizeMatch = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                    if (sizeMatch.Success && sizeMatch.Groups.Count >= 3)
                    {
                        var sizeValue = sizeMatch.Groups[1].Value.Trim();
                        var sizeUnit = sizeMatch.Groups[2].Value.Trim().ToUpper();
                        gameInfo.Size = $"{sizeValue} {sizeUnit}";
                        break; // Usar o primeiro tamanho encontrado
                    }
                }
                
                // Se não encontrou, tentar padrão mais genérico
                if (string.IsNullOrWhiteSpace(gameInfo.Size))
                {
                    var genericSizeMatch = Regex.Match(html, @"([\d,]+\.?\d*)\s*(GB|MB|TB)", RegexOptions.IgnoreCase);
                    if (genericSizeMatch.Success && genericSizeMatch.Groups.Count >= 3)
                    {
                        var sizeValue = genericSizeMatch.Groups[1].Value.Trim();
                        var sizeUnit = genericSizeMatch.Groups[2].Value.Trim().ToUpper();
                        // Verificar se não é um tamanho muito pequeno (provavelmente não é o jogo)
                        if (sizeUnit == "GB" || (sizeUnit == "MB" && double.TryParse(sizeValue.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var mbSize) && mbSize > 100))
                        {
                            gameInfo.Size = $"{sizeValue} {sizeUnit}";
                        }
                    }
                }
                
                // Extrair descrição (primeiro parágrafo do conteúdo)
                var descMatch = Regex.Match(html, @"<p[^>]*>([^<]{50,500})</p>", RegexOptions.IgnoreCase);
                if (descMatch.Success)
                {
                    gameInfo.Description = System.Net.WebUtility.HtmlDecode(descMatch.Groups[1].Value.Trim());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching game details: {ex.Message}");
            }
            
            return gameInfo;
        }
    }
}
