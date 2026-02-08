# GameMax - FitGirl Repacks Launcher

![Version](https://img.shields.io/badge/version-1.0-blue.svg)
![.NET](https://img.shields.io/badge/.NET-8.0-purple.svg)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey.svg)

## 📖 Sobre o Projeto

O **GameMax** é um launcher moderno e intuitivo para acessar e baixar jogos do acervo do **FitGirl Repacks**. Desenvolvido com WPF (.NET 8.0), oferece uma interface elegante e simples para navegar por uma biblioteca completa de jogos, visualizar informações detalhadas e iniciar downloads via torrent.

### 🎯 Filosofia

> "Seja você rico ou pobre, o GameMax é para todos! Vivemos em um mundo sujo, sustentado pela indústria de impostos abusivos. Isso, claro, nos afeta ainda mais aqui no Brasil."

O GameMax foi criado com foco na simplicidade e acessibilidade, oferecendo uma alternativa leve e intuitiva para quem busca uma forma fácil de acessar jogos do FitGirl Repacks.

## ✨ Funcionalidades Principais

### 🎮 Biblioteca de Jogos
- **Catálogo Completo**: Acesso a todo o acervo do FitGirl Repacks
- **Banco de Dados Local**: Armazenamento SQLite local para acesso rápido e offline
- **Busca e Filtros**: Navegação fácil pela biblioteca de jogos
- **Atualização Automática**: Sistema de sincronização com o site oficial

### 📊 Informações Detalhadas
- **Banners em Alta Resolução**: Imagens de capa dos jogos
- **Tamanho do Arquivo**: Exibição clara do tamanho do repack
- **Requisitos do Sistema**: Informações completas de hardware necessário
- **Metadados**: Versão, descrição e outras informações relevantes

### 🎨 Interface Moderna
- **Design Elegante**: Interface dark com tema vermelho e preto
- **Animações Suaves**: Transições e efeitos visuais modernos
- **Responsivo**: Layout adaptável e intuitivo
- **Glassmorphism**: Efeitos visuais modernos nos cards

### ⬇️ Download Inteligente
- **Detecção Automática**: Identifica clientes de torrent instalados
- **Suporte Multi-Cliente**: qBittorrent, uTorrent, BitTorrent, Deluge, Transmission, Vuze, Tixati
- **Links Magnéticos**: Integração direta com clientes de torrent
- **Instalação Assistida**: Oferece instalação do qBittorrent se necessário

## 🚀 Início Rápido

### Requisitos do Sistema

- **Sistema Operacional**: Windows 10/11 (64-bit)
- **.NET Runtime**: .NET 8.0 ou superior
- **Espaço em Disco**: ~500 MB (mais espaço para banco de dados)
- **Memória RAM**: Mínimo 4 GB recomendado
- **Conexão Internet**: Para sincronização inicial e downloads

### Instalação

1. **Download**: Baixe a versão mais recente do GameMax
2. **Extração**: Extraia os arquivos para uma pasta de sua escolha
3. **Execução**: Execute `GameDownloader.exe`
4. **Primeira Execução**: Aguarde a sincronização inicial do banco de dados

### Primeiro Uso

1. **Splash Screen**: Na primeira execução, o sistema baixará o catálogo completo
2. **Tela de Login**: Uma tela de login será exibida (pode ser simplificada no futuro)
3. **Biblioteca**: Após o login, você terá acesso à biblioteca completa de jogos
4. **Navegação**: Use o botão "Biblioteca" na sidebar para navegar pelos jogos
5. **Download**: Clique em um jogo para ver detalhes e iniciar o download

## 📚 Documentação Completa

Para informações detalhadas, consulte:

- **[Guia de Instalação](docs/INSTALACAO.md)** - Instruções detalhadas de instalação
- **[Guia de Uso](docs/GUIA_USO.md)** - Como usar todas as funcionalidades
- **[Arquitetura do Sistema](docs/ARQUITETURA.md)** - Estrutura técnica do projeto
- **[Documentação Técnica](docs/DOCUMENTACAO.md)** - Referência completa da API

## 🛠️ Desenvolvimento

### Compilação

```bash
# Restaurar dependências
dotnet restore

# Compilar o projeto
dotnet build

# Executar em modo debug
dotnet run

# Publicar versão release
dotnet publish -c Release
```

### Estrutura do Projeto

```
GameDownloader/
├── App.xaml                 # Recursos e estilos globais
├── App.xaml.cs              # Lógica de inicialização
├── MainWindow.xaml          # Janela principal
├── MainWindow.xaml.cs       # Lógica da janela principal
├── LoginWindow.xaml         # Tela de login
├── SplashScreen.xaml        # Tela de splash
├── GameLibraryView.xaml     # Visualização da biblioteca
├── FitGirlRepacksService.cs # Serviço de scraping
├── RawgApiService.cs        # Integração com RAWG API
├── GameDataService.cs       # Serviço de dados de jogos
├── TorrentClientChecker.cs  # Detecção de clientes torrent
├── MagnetLinkParser.cs      # Parser de links magnéticos
└── Program.cs               # Ponto de entrada
```

### Tecnologias Utilizadas

- **.NET 8.0**: Framework principal
- **WPF (Windows Presentation Foundation)**: Interface gráfica
- **SQLite**: Banco de dados local
- **HttpClient**: Comunicação HTTP
- **SixLabors.ImageSharp**: Processamento de imagens
- **Microsoft.Data.Sqlite**: Acesso ao banco de dados

## 📦 Dependências

- `SixLabors.ImageSharp` (v3.1.12) - Processamento de imagens
- `Microsoft.Data.Sqlite` (v8.0.0) - Banco de dados SQLite

## 🔧 Configuração

### Banco de Dados

O banco de dados SQLite é criado automaticamente em:
```
%TEMP%\database\games.db
```

### Logs

Os logs são salvos em:
```
%TEMP%\GameDownloader.log
```

## 🎨 Personalização

### Tema e Cores

As cores e estilos podem ser personalizados em `App.xaml`:

```xml
<SolidColorBrush x:Key="AccentBrush" Color="#DC143C"/>
<SolidColorBrush x:Key="BackgroundBrush" Color="#0A0A0A"/>
```

### Imagens

As imagens padrão podem ser substituídas:
- `logo.png` - Logo do aplicativo
- `banner.png` - Banner padrão
- `banner_home.png` - Banner da tela inicial
- `download.png` - Botão de download

## 🐛 Solução de Problemas

### Problemas Comuns

**O aplicativo não inicia**
- Verifique se o .NET 8.0 Runtime está instalado
- Verifique os logs em `%TEMP%\GameDownloader.log`

**Downloads não funcionam**
- Certifique-se de ter um cliente de torrent instalado
- Verifique se o cliente está configurado como padrão

**Biblioteca não carrega**
- Verifique sua conexão com a internet
- Aguarde a sincronização inicial completar
- Verifique os logs para erros específicos

### Logs

Para depuração, os logs estão disponíveis em:
```
%TEMP%\GameDownloader.log
```

## 📝 Licença

Este projeto é fornecido "como está", sem garantias de qualquer tipo.

## 🤝 Contribuindo

Contribuições são bem-vindas! Por favor:

1. Faça um fork do projeto
2. Crie uma branch para sua feature (`git checkout -b feature/AmazingFeature`)
3. Commit suas mudanças (`git commit -m 'Add some AmazingFeature'`)
4. Push para a branch (`git push origin feature/AmazingFeature`)
5. Abra um Pull Request

## 📧 Contato

Para questões, sugestões ou problemas, abra uma issue no repositório.

## 🙏 Agradecimentos

- **FitGirl Repacks** - Pelo excelente trabalho de repacking
- **RAWG API** - Pela API de informações de jogos
- Comunidade open source

---

**Desenvolvido com ❤️ para a comunidade gamer brasileira**
