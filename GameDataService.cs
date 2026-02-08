using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace GameDownloader
{
    public class GameData
    {
        public string Name { get; set; } = string.Empty;
        public string CoverUrl { get; set; } = string.Empty;
        public string SystemRequirements { get; set; } = string.Empty;
    }

    public class GameDataService
    {
        private readonly HttpClient httpClient;

        public GameDataService(HttpClient httpClient)
        {
            this.httpClient = httpClient;
            this.httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        }

        public async Task<GameData> FetchGameDataAsync(string gameName, string torrentHash, string? bannerUrl = null)
        {
            var gameData = new GameData
            {
                Name = gameName
            };

            try
            {
                // Limpa o nome do jogo removendo tags como [FitGirl Repack]
                var cleanName = CleanGameName(gameName);

                // Se uma URL de banner foi fornecida, usa ela diretamente
                if (!string.IsNullOrWhiteSpace(bannerUrl))
                {
                    gameData.CoverUrl = bannerUrl;
                }
                else
                {
                    // Tenta buscar capa do jogo usando IGDB API ou busca por imagem
                    gameData.CoverUrl = await SearchGameCoverAsync(cleanName);
                }

                // Busca requisitos do sistema
                gameData.SystemRequirements = await SearchSystemRequirementsAsync(cleanName);

                return gameData;
            }
            catch (Exception ex)
            {
                // Se falhar, retorna dados básicos
                gameData.SystemRequirements = $"Erro ao buscar requisitos do sistema: {ex.Message}";
                return gameData;
            }
        }

        private string CleanGameName(string name)
        {
            // Remove tags comuns de repacks e releases
            name = Regex.Replace(name, @"\[.*?\]", "", RegexOptions.IgnoreCase);
            name = Regex.Replace(name, @"\(.*?\)", "", RegexOptions.IgnoreCase);
            name = name.Trim();
            return name;
        }

        private async Task<string> SearchGameCoverAsync(string gameName)
        {
            try
            {
                // Tenta buscar no Steam Store
                var steamUrl = $"https://store.steampowered.com/search/?term={Uri.EscapeDataString(gameName)}";
                var response = await httpClient.GetStringAsync(steamUrl);
                
                // Procura por link do app no Steam
                var appMatch = Regex.Match(response, @"data-ds-appid=""(\d+)""", RegexOptions.IgnoreCase);
                if (appMatch.Success)
                {
                    var appId = appMatch.Groups[1].Value;
                    // URL da capa do jogo no Steam
                    var coverUrl = $"https://cdn.cloudflare.steamstatic.com/steam/apps/{appId}/header.jpg";
                    return coverUrl;
                }

                // Tenta buscar imagem de capa diretamente no HTML
                var imgMatch = Regex.Match(response, @"<img[^>]*src=""([^""]*header[^""]*)""", RegexOptions.IgnoreCase);
                if (imgMatch.Success)
                {
                    var imgUrl = imgMatch.Groups[1].Value;
                    if (imgUrl.StartsWith("http"))
                    {
                        return imgUrl;
                    }
                }

                // Se não encontrar, retorna vazio (será tratado no Form1)
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private async Task<string> SearchSystemRequirementsAsync(string gameName)
        {
            try
            {
                // Busca requisitos do sistema em sites de jogos
                // Pode usar Steam Store, PCGamingWiki, ou outras fontes

                // Tenta buscar no PCGamingWiki
                var wikiUrl = $"https://www.pcgamingwiki.com/wiki/{Uri.EscapeDataString(gameName.Replace(" ", "_"))}";
                try
                {
                    var response = await httpClient.GetStringAsync(wikiUrl);
                    
                    // Procura por requisitos mínimos e recomendados no HTML
                    var requirements = ExtractRequirementsFromHtml(response);
                    if (!string.IsNullOrEmpty(requirements))
                    {
                        return requirements;
                    }
                }
                catch
                {
                    // Se falhar, continua para outras fontes
                }

                // Tenta buscar no Steam Store
                var steamUrl = $"https://store.steampowered.com/search/?term={Uri.EscapeDataString(gameName)}";
                var steamResponse = await httpClient.GetStringAsync(steamUrl);
                
                // Procura por link do jogo no Steam
                var appMatch = Regex.Match(steamResponse, @"data-ds-appid=""(\d+)""", RegexOptions.IgnoreCase);
                if (appMatch.Success)
                {
                    var appId = appMatch.Groups[1].Value;
                    var appUrl = $"https://store.steampowered.com/app/{appId}/";
                    var appResponse = await httpClient.GetStringAsync(appUrl);
                    var steamRequirements = ExtractRequirementsFromSteam(appResponse);
                    if (!string.IsNullOrEmpty(steamRequirements))
                    {
                        return steamRequirements;
                    }
                }

                // Se não encontrar, retorna requisitos genéricos baseados no nome
                return GenerateGenericRequirements(gameName);
            }
            catch
            {
                // Se falhar completamente, retorna requisitos genéricos
                return GenerateGenericRequirements(gameName);
            }
        }

        private string ExtractRequirementsFromHtml(string html)
        {
            // Extrai requisitos do HTML do PCGamingWiki
            // Implementação simplificada - pode ser melhorada
            var minMatch = Regex.Match(html, @"Minimum[^>]*>([^<]+)", RegexOptions.IgnoreCase);
            var recMatch = Regex.Match(html, @"Recommended[^>]*>([^<]+)", RegexOptions.IgnoreCase);
            
            if (minMatch.Success || recMatch.Success)
            {
                return "Requisitos encontrados no PCGamingWiki";
            }
            
            return string.Empty;
        }

        private string ExtractRequirementsFromSteam(string html)
        {
            try
            {
                // Procura pela seção de requisitos do sistema no Steam
                var sysReqMatch = Regex.Match(html, @"<div[^>]*class=""[^""]*game_area_sys_req[^""]*""[^>]*>(.*?)</div>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                
                if (!sysReqMatch.Success)
                {
                    return string.Empty;
                }

                var sysReqHtml = sysReqMatch.Groups[1].Value;
                var result = new System.Text.StringBuilder();

                // Extrai seção MINIMUM
                var minimumMatch = Regex.Match(sysReqHtml, @"<div[^>]*class=""[^""]*game_area_sys_req_leftCol[^""]*""[^>]*>(.*?)</div>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (minimumMatch.Success)
                {
                    result.AppendLine("MINIMUM:");
                    result.AppendLine(FormatSteamRequirementsSection(minimumMatch.Groups[1].Value));
                }

                // Extrai seção RECOMMENDED
                var recommendedMatch = Regex.Match(sysReqHtml, @"<div[^>]*class=""[^""]*game_area_sys_req_rightCol[^""]*""[^>]*>(.*?)</div>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (recommendedMatch.Success)
                {
                    result.AppendLine();
                    result.AppendLine("RECOMMENDED:");
                    result.AppendLine(FormatSteamRequirementsSection(recommendedMatch.Groups[1].Value));
                }

                // Se não encontrou as colunas específicas, tenta método alternativo
                if (result.Length == 0)
                {
                    // Procura por "Minimum" e "Recommended" no texto
                    var allText = ExtractTextFromHtml(sysReqHtml);
                    result.Append(FormatSteamRequirementsText(allText));
                }

                return result.ToString().Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        private string FormatSteamRequirementsSection(string html)
        {
            var result = new System.Text.StringBuilder();
            
            // Remove scripts e estilos
            html = Regex.Replace(html, @"<script[^>]*>.*?</script>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<style[^>]*>.*?</style>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            
            // Extrai cada campo
            var fields = new Dictionary<string, string>();
            
            // Procura por campos comuns do Steam
            var fieldPatterns = new Dictionary<string, string>
            {
                { "OS", @"(?:OS|Operating System|Sistema Operacional)[\s:]*([^<\n]+)" },
                { "Processor", @"(?:Processor|Processador|CPU)[\s:]*([^<\n]+)" },
                { "Memory", @"(?:Memory|RAM|Memória)[\s:]*([^<\n]+)" },
                { "Graphics", @"(?:Graphics|Video Card|GPU|Placa de vídeo)[\s:]*([^<\n]+)" },
                { "DirectX", @"DirectX[\s:]*([^<\n]+)" },
                { "Storage", @"(?:Storage|Hard Drive|Armazenamento)[\s:]*([^<\n]+)" },
                { "Sound Card", @"(?:Sound Card|Placa de som)[\s:]*([^<\n]+)" },
                { "Additional Notes", @"(?:Additional Notes|Notas adicionais|Observações)[\s:]*([^<\n]+)" },
                { "Network", @"(?:Network|Internet|Rede)[\s:]*([^<\n]+)" }
            };

            foreach (var pattern in fieldPatterns)
            {
                var match = Regex.Match(html, pattern.Value, RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var value = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value.Trim());
                    value = Regex.Replace(value, @"<[^>]+>", "").Trim();
                    if (!string.IsNullOrEmpty(value))
                    {
                        fields[pattern.Key] = value;
                    }
                }
            }

            // Se não encontrou campos específicos, extrai texto geral
            if (fields.Count == 0)
            {
                var text = ExtractTextFromHtml(html);
                var lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    var cleanLine = line.Trim();
                    if (!string.IsNullOrEmpty(cleanLine) && cleanLine.Length > 3)
                    {
                        // Tenta identificar o campo
                        if (Regex.IsMatch(cleanLine, @"^(OS|Processor|Memory|Graphics|Storage|DirectX|Network|Sound|Additional Notes)", RegexOptions.IgnoreCase))
                        {
                            result.AppendLine(cleanLine);
                        }
                        else if (!Regex.IsMatch(cleanLine, @"^(Minimum|Recommended|Mínimo|Recomendado)", RegexOptions.IgnoreCase))
                        {
                            result.AppendLine(cleanLine);
                        }
                    }
                }
            }
            else
            {
                // Formata os campos encontrados
                foreach (var field in fields)
                {
                    result.AppendLine($"{field.Key}: {field.Value}");
                }
            }

            return result.ToString().Trim();
        }

        private string ExtractTextFromHtml(string html)
        {
            // Remove scripts e estilos
            html = Regex.Replace(html, @"<script[^>]*>.*?</script>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<style[^>]*>.*?</style>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            
            // Converte tags de quebra de linha
            html = Regex.Replace(html, @"<br\s*/?>", Environment.NewLine, RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"</p>", Environment.NewLine, RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"</div>", Environment.NewLine, RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"</li>", Environment.NewLine, RegexOptions.IgnoreCase);
            html = Regex.Replace(html, @"<li[^>]*>", "• ", RegexOptions.IgnoreCase);
            
            // Remove todas as outras tags HTML
            html = Regex.Replace(html, @"<[^>]+>", "");
            
            // Decodifica entidades HTML
            html = System.Net.WebUtility.HtmlDecode(html);
            
            // Limpa espaços múltiplos
            html = Regex.Replace(html, @"[ \t]+", " ");
            
            // Normaliza quebras de linha
            html = Regex.Replace(html, @"\r\n|\r|\n", Environment.NewLine);
            html = Regex.Replace(html, $@"({Environment.NewLine}){{3,}}", $"{Environment.NewLine}{Environment.NewLine}");
            
            return html.Trim();
        }

        private string FormatSteamRequirementsText(string text)
        {
            var result = new System.Text.StringBuilder();
            
            // Divide em linhas
            var lines = text.Split(new[] { Environment.NewLine, "\n", "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            
            bool inMinimum = false;
            bool inRecommended = false;
            
            foreach (var line in lines)
            {
                var cleanLine = line.Trim();
                if (string.IsNullOrEmpty(cleanLine)) continue;
                
                // Detecta seções
                if (Regex.IsMatch(cleanLine, @"^Minimum", RegexOptions.IgnoreCase))
                {
                    result.AppendLine("MINIMUM:");
                    inMinimum = true;
                    inRecommended = false;
                    continue;
                }
                
                if (Regex.IsMatch(cleanLine, @"^Recommended", RegexOptions.IgnoreCase))
                {
                    result.AppendLine();
                    result.AppendLine("RECOMMENDED:");
                    inMinimum = false;
                    inRecommended = true;
                    continue;
                }
                
                // Adiciona linha formatada
                if (inMinimum || inRecommended)
                {
                    // Garante que campos importantes tenham formatação correta
                    cleanLine = Regex.Replace(cleanLine, @"^(OS|Processor|Memory|Graphics|Storage|DirectX|Network|Sound Card|Additional Notes):", "$1:", RegexOptions.IgnoreCase);
                    result.AppendLine(cleanLine);
                }
            }
            
            return result.ToString().Trim();
        }

        private string GenerateGenericRequirements(string gameName)
        {
            // Limpa o nome do jogo para exibição
            var cleanName = gameName.Replace("+", " ").Replace("%5B", "[").Replace("%5D", "]");
            cleanName = Uri.UnescapeDataString(cleanName);
            
            // Gera requisitos genéricos quando não encontra informações específicas
            // Usa Environment.NewLine para garantir compatibilidade com Windows
            return $"{cleanName.ToUpper()} - Requisitos do Sistema{Environment.NewLine}{Environment.NewLine}" +
                   $"MÍNIMOS:{Environment.NewLine}" +
                   $"• SO: Windows 10 (64-bit){Environment.NewLine}" +
                   $"• Processador: Intel Core i5 ou equivalente{Environment.NewLine}" +
                   $"• Memória: 8 GB RAM{Environment.NewLine}" +
                   $"• Placa de vídeo: DirectX 11 compatível{Environment.NewLine}" +
                   $"• DirectX: Versão 11{Environment.NewLine}" +
                   $"• Armazenamento: Espaço disponível necessário{Environment.NewLine}" +
                   $"• Conexão com internet: Pode ser necessária{Environment.NewLine}{Environment.NewLine}" +
                   $"RECOMENDADOS:{Environment.NewLine}" +
                   $"• SO: Windows 11 (64-bit){Environment.NewLine}" +
                   $"• Processador: Intel Core i7 ou equivalente{Environment.NewLine}" +
                   $"• Memória: 16 GB RAM{Environment.NewLine}" +
                   $"• Placa de vídeo: DirectX 12 compatível{Environment.NewLine}" +
                   $"• DirectX: Versão 12{Environment.NewLine}" +
                   $"• Armazenamento: SSD recomendado{Environment.NewLine}{Environment.NewLine}" +
                   $"NOTA: Estes são requisitos genéricos. Para requisitos específicos, consulte o site oficial do jogo ou a página do desenvolvedor.";
        }
    }
}
