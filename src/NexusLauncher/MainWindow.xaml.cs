using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace NexusLauncher;
public partial class MainWindow : Window
{
    private readonly ObservableCollection<Game> _all = new();
    private string _filter = "Tous", _search = "";
    private UserSettings _settings = new();
    private bool _ready;
    private string? _releaseUrl;
    private const string CurrentVersion = "0.2.1";
    private static readonly HttpClient Http = new() { DefaultRequestHeaders = { { "User-Agent", "NexusLauncher" } } };
    private string DataPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusLauncher", "games.json");
    private string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusLauncher", "settings.json");
    public MainWindow() { InitializeComponent(); GamesList.ItemsSource = _all; }
    private async void Window_Loaded(object sender, RoutedEventArgs e) { _settings = LoadSettings(); ApplySettings(); LoadGames(); Render(); HeroCover.Source = _all.FirstOrDefault()?.Cover; _ready = true; if (_settings.Animations) BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(500)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); await CheckForUpdate(); }
    private void LoadGames()
    {
        if (_all.Count > 0) return;
        try { if (File.Exists(DataPath)) { var saved = JsonSerializer.Deserialize<List<Game>>(File.ReadAllText(DataPath)); if (saved is { Count: > 0 }) { foreach (var g in saved) _all.Add(Prepare(g)); return; } } } catch { }
        _all.Add(Prepare(new() { Name="VALORANT", Platform="Riot Games", Detail="Tactique · FPS", StatusLabel="CLIENT RIOT", Mark="V", Artwork="valorant", LaunchUri="riotclient://launch-product=valorant&launch-patchline=live" }));
        _all.Add(Prepare(new() { Name="Counter-Strike 2", Platform="Steam", Detail="FPS · Compétitif", StatusLabel="STEAM", Mark="CS", Artwork="cs2", LaunchUri="steam://rungameid/730" }));
        _all.Add(Prepare(new() { Name="Fortnite", Platform="Epic Games", Detail="Battle Royale · Action", StatusLabel="EPIC GAMES", Mark="F", Artwork="fortnite", LaunchUri="com.epicgames.launcher://apps/Fortnite?action=launch&silent=true" }));
        _all.Add(Prepare(new() { Name="Apex Legends", Platform="Steam", Detail="Battle Royale · FPS", StatusLabel="STEAM", Mark="A", Artwork="apex", LaunchUri="steam://rungameid/1172470" }));
        _all.Add(Prepare(new() { Name="League of Legends", Platform="Riot Games", Detail="MOBA · Stratégie", StatusLabel="CLIENT RIOT", Mark="L", Artwork="league", LaunchUri="riotclient://launch-product=league_of_legends&launch-patchline=live" }));
        _all.Add(Prepare(new() { Name="Rocket League", Platform="Epic Games", Detail="Sport · Arcade", StatusLabel="EPIC GAMES", Mark="RL", Artwork="rocket", LaunchUri="com.epicgames.launcher://apps/Sugar?action=launch&silent=true" })); SaveGames();
    }
    private static Game Prepare(Game g) { if (!string.IsNullOrWhiteSpace(g.Artwork)) g.Cover = LoadCover(g.Artwork); return g; }
    private static BitmapImage? LoadCover(string name)
    {
        var colors = name switch { "valorant" => ("#5C1930", "#E24D62", "V", "VALORANT"), "cs2" => ("#1D3852", "#D79A4B", "CS", "COUNTER-STRIKE"), "fortnite" => ("#233F89", "#8B63DE", "F", "FORTNITE"), "apex" => ("#66272B", "#EA754B", "A", "APEX LEGENDS"), "league" => ("#164C5A", "#52B9AC", "L", "LEAGUE"), _ => ("#184A7B", "#38A9DF", "RL", "ROCKET LEAGUE") };
        var visual = new DrawingVisual(); using (var dc = visual.RenderOpen())
        {
            var rect = new Rect(0, 0, 1000, 430); dc.DrawRectangle(new LinearGradientBrush((Color)ColorConverter.ConvertFromString(colors.Item1)!, (Color)ColorConverter.ConvertFromString(colors.Item2)!, 35), null, rect);
            dc.DrawEllipse(new RadialGradientBrush(Color.FromArgb(95,255,255,255),Color.FromArgb(0,255,255,255)),null,new Point(770,72),310,310);
            var geo = Geometry.Parse("M 500,450 L 780,-20 L 875,-20 L 590,450 Z M 670,450 L 950,-20 L 984,-20 L 704,450 Z"); dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(24,255,255,255)),null,geo);
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(45,255,255,255)),2); dc.DrawEllipse(null,pen,new Point(827,208),142,142); dc.DrawEllipse(null,pen,new Point(827,208),105,105);
            var face = new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Black,FontStretches.Normal); var symbol = new FormattedText(colors.Item3,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,125,Brushes.White,1); dc.DrawText(symbol,new Point(827-symbol.Width/2,135));
            var caption = new FormattedText(colors.Item4,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),30,Brushes.White,1); dc.DrawText(caption,new Point(48,330)); dc.DrawRectangle(Brushes.White,null,new Rect(50,374,170,3));
        }
        var bitmap = new RenderTargetBitmap(1000,430,96,96,PixelFormats.Pbgra32); bitmap.Render(visual); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap)); using var stream = new MemoryStream(); encoder.Save(stream); stream.Position=0; var image=new BitmapImage(); image.BeginInit(); image.StreamSource=stream; image.CacheOption=BitmapCacheOption.OnLoad; image.EndInit(); image.Freeze(); return image;
    }
    private static LinearGradientBrush Brush(string a,string b) => new((Color)ColorConverter.ConvertFromString(a)!, (Color)ColorConverter.ConvertFromString(b)!, 30);
    private void SaveGames() { try { Directory.CreateDirectory(Path.GetDirectoryName(DataPath)!); File.WriteAllText(DataPath, JsonSerializer.Serialize(_all,new JsonSerializerOptions{WriteIndented=true})); } catch { } }
    private UserSettings LoadSettings() { try { if(File.Exists(SettingsPath)) return JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(SettingsPath))??new(); } catch { } return new(); }
    private void SaveSettings() { try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!); File.WriteAllText(SettingsPath,JsonSerializer.Serialize(_settings,new JsonSerializerOptions{WriteIndented=true})); } catch { } }
    private void ApplySettings() { Background=_settings.LiquidGlass?Brush("#171C29","#090B11"):Brush("#090B10","#090B10"); Resources["Panel"] = new SolidColorBrush(_settings.LiquidGlass?Color.FromRgb(32,39,54):Color.FromRgb(17,21,30)); Resources["Accent"] = new SolidColorBrush(AccentColor()); if(_ready)Render(); }
    private Color AccentColor() => _settings.Accent switch { "Violet"=>Color.FromRgb(180,137,255), "Bleu glacier"=>Color.FromRgb(103,201,255), "Corail"=>Color.FromRgb(255,125,117), _=>Color.FromRgb(213,255,63) };
    private void Render() { IEnumerable<Game> q=_all; if(_filter=="Installés")q=q.Where(g=>g.Installed); else if(_filter=="Favoris")q=q.Where(g=>g.Favorite); else if(_filter is "Steam" or "Epic Games" or "Riot Games")q=q.Where(g=>g.Platform==_filter); if(_search.Length>0)q=q.Where(g=>g.Name.Contains(_search,StringComparison.OrdinalIgnoreCase)||g.Platform.Contains(_search,StringComparison.OrdinalIgnoreCase)); q=SortBox?.SelectedIndex==1?q.OrderByDescending(g=>g.Name):SortBox?.SelectedIndex==2?q.OrderBy(g=>g.Platform).ThenBy(g=>g.Name):q.OrderBy(g=>g.Name); var list=_settings.RecentFirst?q.OrderByDescending(g=>g.LastPlayed??DateTime.MinValue).ToList():q.ToList(); GamesList.ItemsSource=list; CountText.Text=$"{list.Count} jeu{(list.Count>1?"x":"")}"; EmptyText.Visibility=list.Count==0?Visibility.Visible:Visibility.Collapsed; Subtitle.Text=_filter=="Tous"?"Tes jeux, tes plateformes, ton espace.":$"Affichage : {_filter}."; }
    private void Search_TextChanged(object s,TextChangedEventArgs e){_search=SearchBox.Text;Render();} private void Filter_Click(object s,RoutedEventArgs e){_filter=(string)((Button)s).Tag;Render();} private void Sort_Changed(object s,SelectionChangedEventArgs e){if(IsLoaded)Render();} private void ShowLibrary(){VodkaPanel.Visibility=Visibility.Collapsed;LibraryPanel.Visibility=Visibility.Visible;} private void Platform_Click(object s,RoutedEventArgs e){ShowLibrary();_filter=(string)((Button)s).Tag;Render();} private void Nav_Click(object s,RoutedEventArgs e){ShowLibrary();_filter="Tous";SearchBox.Clear();Render();} private void Recent_Click(object s,RoutedEventArgs e){ShowLibrary();_settings.RecentFirst=true;_filter="Tous";Render();} private void Favorites_Click(object s,RoutedEventArgs e){ShowLibrary();_filter="Favoris";Render();}
    private void Favorite_Click(object s,RoutedEventArgs e){if(((Button)s).Tag is Game g){g.Favorite=!g.Favorite;SaveGames();Render();}}
    private void Launch_Click(object s,RoutedEventArgs e){if(((Button)s).Tag is not Game g)return;try{Process.Start(new ProcessStartInfo(g.LaunchUri){UseShellExecute=true});g.Installed=true;g.LastPlayed=DateTime.Now;SaveGames();}catch{MessageBox.Show($"Impossible d’ouvrir {g.Name}. Vérifie que {g.Platform} est installé et connecté.","Lancement impossible",MessageBoxButton.OK,MessageBoxImage.Warning);}}
    private void OpenPlatform_Click(object s,RoutedEventArgs e){string p=(string)((Button)s).Tag;string u=p switch{"Steam"=>"steam://open/main","Epic Games"=>"com.epicgames.launcher://",_=>"riotclient://"};try{Process.Start(new ProcessStartInfo(u){UseShellExecute=true});}catch{MessageBox.Show($"{p} ne semble pas installé.","Client introuvable",MessageBoxButton.OK,MessageBoxImage.Information);}}
    private void Add_Click(object s,RoutedEventArgs e){var d=new OpenFileDialog{Title="Choisir le lanceur du jeu",Filter="Applications (*.exe)|*.exe"};if(d.ShowDialog(this)!=true)return;string n=Path.GetFileNameWithoutExtension(d.FileName),p=AskPlatform();if(p=="")return;_all.Add(Prepare(new(){Name=n,Platform=p,Detail="Jeu personnalisé",StatusLabel="PERSONNALISÉ",Mark=n[..Math.Min(n.Length,2)].ToUpperInvariant(),LaunchUri=d.FileName,Installed=true}));SaveGames();Render();}
    private string AskPlatform(){var w=new Window{Title="Plateforme",Width=330,Height=190,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,ResizeMode=ResizeMode.NoResize,Background=Brush("#11151E","#11151E"),Foreground=Brushes.White};var p=new StackPanel{Margin=new Thickness(22)};p.Children.Add(new TextBlock{Text="Choisis une plateforme",FontSize=16,Margin=new Thickness(0,0,0,14)});var c=new ComboBox{ItemsSource=new[]{"Autre","Steam","Epic Games","Riot Games"},SelectedIndex=0,Height=32};p.Children.Add(c);var b=new Button{Content="Ajouter à ma bibliothèque",Margin=new Thickness(0,16,0,0),Padding=new Thickness(12,8,12,8),Background=Brush("#D5FF3F","#D5FF3F"),HorizontalAlignment=HorizontalAlignment.Right};b.Click+=(_,_)=>w.DialogResult=true;p.Children.Add(b);w.Content=p;return w.ShowDialog()==true?c.SelectedItem?.ToString()??"Autre":"";}
    private void Refresh_Click(object s,RoutedEventArgs e){Render();}
    private async Task CheckForUpdate(){try{using var doc=JsonDocument.Parse(await Http.GetStringAsync("https://api.github.com/repos/leitorailliet07-collab/NexusLauncher/releases/latest"));var root=doc.RootElement;var tag=root.GetProperty("tag_name").GetString()?.TrimStart('v')??"0";if(Version.TryParse(tag,out var latest)&&Version.TryParse(CurrentVersion,out var current)&&latest>current){_releaseUrl=null;foreach(var asset in root.GetProperty("assets").EnumerateArray())if(asset.GetProperty("name").GetString()=="NexusLauncher-Windows-x64.zip")_releaseUrl=asset.GetProperty("browser_download_url").GetString();if(_releaseUrl!=null)UpdateBanner.Visibility=Visibility.Visible;}}catch{/* Offline or no published release: keep launcher available. */}}
    private void LaterUpdate_Click(object s,RoutedEventArgs e){UpdateBanner.Visibility=Visibility.Collapsed;}
    private async void InstallUpdate_Click(object s,RoutedEventArgs e){if(_releaseUrl==null)return;try{UpdateBanner.IsEnabled=false;var zip=Path.Combine(Path.GetTempPath(),"NexusLauncher-update.zip");await using(var source=await Http.GetStreamAsync(_releaseUrl))await using(var file=File.Create(zip))await source.CopyToAsync(file);var stage=Path.Combine(Path.GetTempPath(),"NexusLauncher-update");if(Directory.Exists(stage))Directory.Delete(stage,true);System.IO.Compression.ZipFile.ExtractToDirectory(zip,stage);var script=Path.Combine(Path.GetTempPath(),"NexusLauncher-update.ps1");var install=AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);File.WriteAllText(script,$"Start-Sleep -Seconds 2; Copy-Item -Path '{stage}\\*' -Destination '{install}' -Recurse -Force; Start-Process '{Path.Combine(install,"NexusLauncher.exe")}'");Process.Start(new ProcessStartInfo("powershell.exe",$"-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{script}\""){UseShellExecute=false,CreateNoWindow=true});Application.Current.Shutdown();}catch(Exception ex){UpdateBanner.IsEnabled=true;MessageBox.Show("La mise à jour n’a pas pu être installée : "+ex.Message,"Nexus",MessageBoxButton.OK,MessageBoxImage.Warning);}}
    private void Vodka_Click(object s,RoutedEventArgs e){SearchBox.Clear();LibraryPanel.Visibility=Visibility.Collapsed;VodkaPanel.Visibility=Visibility.Visible;}
    private void BackLibrary_Click(object s,RoutedEventArgs e){VodkaPanel.Visibility=Visibility.Collapsed;LibraryPanel.Visibility=Visibility.Visible;}
    private void LaunchVodka_Click(object s,RoutedEventArgs e)
    {
        string folder=Path.Combine(AppContext.BaseDirectory,"Vodka"); string exe=Path.Combine(folder,"vodka-continued-launcher.exe");
        if(!File.Exists(exe)){MessageBox.Show($"Le lanceur intégré est introuvable :\n{exe}","Vodka Continued",MessageBoxButton.OK,MessageBoxImage.Error);return;}
        try{Process.Start(new ProcessStartInfo{FileName=exe,WorkingDirectory=folder,UseShellExecute=true});}
        catch(Exception ex){MessageBox.Show($"Vodka Continued n’a pas pu démarrer.\n\n{ex.Message}","Vodka Continued",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
    private void Settings_Click(object s,RoutedEventArgs e)
    {
        var w=new Window{Title="Paramètres — Nexus",Width=485,Height=510,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=this,ResizeMode=ResizeMode.NoResize,Background=Brush("#0D1017","#0D1017"),Foreground=Brushes.White};var root=new StackPanel{Margin=new Thickness(26)};root.Children.Add(new TextBlock{Text="Paramètres",FontSize=24,FontWeight=FontWeights.Bold});root.Children.Add(new TextBlock{Text="Personnalise ton lanceur",Foreground=Brush("#8790A0","#8790A0"),Margin=new Thickness(0,4,0,20)});var accent=new ComboBox{ItemsSource=new[]{"Lime","Violet","Bleu glacier","Corail"},SelectedItem=_settings.Accent,Height=34,Margin=new Thickness(0,5,0,12)};root.Children.Add(SettingLabel("Couleur d’accent",accent));var anim=Toggle("Animations fluides",_settings.Animations);root.Children.Add(anim);var glass=Toggle("Liquid Glass · panneaux translucides",_settings.LiquidGlass);root.Children.Add(glass);var recent=Toggle("Trier par dernière session",_settings.RecentFirst);root.Children.Add(recent);var start=Toggle("Démarrer avec Windows",StartupEnabled());root.Children.Add(start);root.Children.Add(new TextBlock{Text="Les réglages et ta bibliothèque restent enregistrés sur cet appareil.",Foreground=Brush("#8790A0","#8790A0"),FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,12)});var save=new Button{Content="Enregistrer",Padding=new Thickness(18,9,18,9),Background=Brush("#D5FF3F","#D5FF3F"),HorizontalAlignment=HorizontalAlignment.Right};save.Click+=(_,_)=>{_settings.Animations=anim.IsChecked==true;_settings.LiquidGlass=glass.IsChecked==true;_settings.RecentFirst=recent.IsChecked==true;_settings.Accent=accent.SelectedItem?.ToString()??"Lime";if(start.IsChecked==true)EnableStartup();else DisableStartup();SaveSettings();ApplySettings();w.Close();};root.Children.Add(save);w.Content=root;w.ShowDialog();
    }
    private static StackPanel SettingLabel(string label,ComboBox c){var p=new StackPanel();p.Children.Add(new TextBlock{Text=label,FontSize=12});p.Children.Add(c);return p;} private static CheckBox Toggle(string t,bool v)=>new(){Content=t,IsChecked=v,Margin=new Thickness(0,9,0,9),Foreground=Brushes.White,FontSize=13};
    private static bool StartupEnabled(){try{using var k=Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");return k?.GetValue("NexusLauncher")!=null;}catch{return false;}} private static void EnableStartup(){try{using var k=Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run",true);k?.SetValue("NexusLauncher",Environment.ProcessPath??"");}catch{}} private static void DisableStartup(){try{using var k=Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run",true);k?.DeleteValue("NexusLauncher",false);}catch{}}
}
public class Game { public string Name{get;set;}="";public string Platform{get;set;}="Autre";public string Detail{get;set;}="";public string StatusLabel{get;set;}="";public string Mark{get;set;}="?";public string Artwork{get;set;}="";public string LaunchUri{get;set;}="";public bool Favorite{get;set;}public bool Installed{get;set;}public DateTime? LastPlayed{get;set;}[System.Text.Json.Serialization.JsonIgnore]public BitmapImage? Cover{get;set;} }
public class UserSettings { public bool Animations{get;set;}=true;public bool LiquidGlass{get;set;}=true;public bool RecentFirst{get;set;}public string Accent{get;set;}="Lime"; }


