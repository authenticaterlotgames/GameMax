using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace GameDownloader
{
    public class RawgGameInfo
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? BackgroundImage { get; set; }
        public List<RawgScreenshot>? ShortScreenshots { get; set; }
        public RawgRating? Rating { get; set; }
        public double? RatingTop { get; set; }
        public int? RatingsCount { get; set; }
        public string? Released { get; set; }
        public List<RawgPlatform>? Platforms { get; set; }
        public List<RawgGenre>? Genres { get; set; }
        public List<RawgStore>? Stores { get; set; }
    }

    public class RawgScreenshot
    {
        public int Id { get; set; }
        public string? Image { get; set; }
    }

    public class RawgRating
    {
        public double? Rating { get; set; }
        public int? Count { get; set; }
    }

    public class RawgPlatform
    {
        public RawgPlatformDetail? Platform { get; set; }
    }

    public class RawgPlatformDetail
    {
        public string? Name { get; set; }
    }

    public class RawgGenre
    {
        public string? Name { get; set; }
    }

    public class RawgStore
    {
        public RawgStoreDetail? Store { get; set; }
    }

    public class RawgStoreDetail
    {
        public string? Name { get; set; }
    }

    public class RawgApiService
    {
        private readonly HttpClient httpClient;
        private const string BaseUrl = "https://api.rawg.io/api";
        // API key pública para uso básico (pode ser substituída por uma própria se necessário)
        private const string ApiKey = "c542e67aec3a4340908f9de9e43038a9"; // Chave pública de exemplo

        public RawgApiService(HttpClient httpClient)
        {
            this.httpClient = httpClient;
            this.httpClient.DefaultRequestHeaders.Add("User-Agent", "GameDownloader/1.0");
        }

        public async Task<RawgGameInfo?> SearchGameAsync(string gameName)
        {
            try
            {
                // Limpar o nome do jogo para melhor busca
                var cleanName = CleanGameNameForSearch(gameName);
                
                var url = $"{BaseUrl}/games?key={ApiKey}&search={Uri.EscapeDataString(cleanName)}&page_size=1";
                var response = await httpClient.GetStringAsync(url);
                
                var jsonDoc = JsonDocument.Parse(response);
                var results = jsonDoc.RootElement.GetProperty("results");
                
                if (results.GetArrayLength() > 0)
                {
                    var firstResult = results[0];
                    var gameId = firstResult.GetProperty("id").GetInt32();
                    
                    // Buscar detalhes completos do jogo
                    return await GetGameDetailsAsync(gameId);
                }
                
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao buscar jogo na RAWG: {ex.Message}");
                return null;
            }
        }

        public async Task<RawgGameInfo?> GetGameDetailsAsync(int gameId)
        {
            try
            {
                var url = $"{BaseUrl}/games/{gameId}?key={ApiKey}";
                var response = await httpClient.GetStringAsync(url);
                
                var game = JsonSerializer.Deserialize<RawgGameInfo>(response, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                // Buscar screenshots separadamente
                if (game != null)
                {
                    game.ShortScreenshots = await GetGameScreenshotsAsync(gameId);
                }
                
                return game;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao buscar detalhes do jogo na RAWG: {ex.Message}");
                return null;
            }
        }

        private async Task<List<RawgScreenshot>> GetGameScreenshotsAsync(int gameId)
        {
            try
            {
                var url = $"{BaseUrl}/games/{gameId}/screenshots?key={ApiKey}&page_size=10";
                System.Diagnostics.Debug.WriteLine($"Buscando screenshots: {url}");
                var response = await httpClient.GetStringAsync(url);
                
                var jsonDoc = JsonDocument.Parse(response);
                
                // Verificar se tem a propriedade "results"
                if (!jsonDoc.RootElement.TryGetProperty("results", out var results))
                {
                    System.Diagnostics.Debug.WriteLine("Resposta não contém 'results'");
                    return new List<RawgScreenshot>();
                }
                
                var screenshots = new List<RawgScreenshot>();
                foreach (var item in results.EnumerateArray())
                {
                    var screenshot = new RawgScreenshot
                    {
                        Id = item.TryGetProperty("id", out var id) ? id.GetInt32() : 0
                    };
                    
                    // Tentar diferentes propriedades para a URL da imagem
                    if (item.TryGetProperty("image", out var img))
                    {
                        screenshot.Image = img.GetString();
                    }
                    else if (item.TryGetProperty("url", out var urlProp))
                    {
                        screenshot.Image = urlProp.GetString();
                    }
                    
                    if (!string.IsNullOrWhiteSpace(screenshot.Image))
                    {
                        screenshots.Add(screenshot);
                        System.Diagnostics.Debug.WriteLine($"Screenshot encontrado: {screenshot.Image}");
                    }
                }
                
                System.Diagnostics.Debug.WriteLine($"Total de screenshots encontrados: {screenshots.Count}");
                return screenshots;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao buscar screenshots: {ex.Message}\n{ex.StackTrace}");
                return new List<RawgScreenshot>();
            }
        }

        private string CleanGameNameForSearch(string gameName)
        {
            // Remover informações extras como versões, DLC, etc.
            var cleaned = gameName;
            
            // Remover padrões comuns
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*-\s*v?\d+\.\d+.*$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*\[.*?\]", "");
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*\(.*?\)", "");
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*DLC.*$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*Build.*$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            cleaned = System.Text.RegularExpressions.Regex.Replace(cleaned, @"\s*Repack.*$", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            return cleaned.Trim();
        }
    }
}
