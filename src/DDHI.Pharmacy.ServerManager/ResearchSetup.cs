using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using DDHI.Pharmacy.Contracts;

namespace DDHI.Pharmacy.ServerManager;

public sealed partial class ServerController
{
    public void SaveResearchSetup(ClinicalResearchSettings settings,string apiKey)
    {
        RequireAdministrator();if(!profile.Prepared)throw new InvalidOperationException("Open the existing prepared server instance first.");
        if(!System.Text.RegularExpressions.Regex.IsMatch(settings.Model,"^gpt-[a-zA-Z0-9._-]{1,70}$"))throw new InvalidOperationException("Enter an OpenAI GPT model identifier.");
        // Verify the original setup account; never read another application's vault.
        ServerSecrets.Load(profile.DataRoot);
        var keyPath=Path.Combine(profile.DataRoot,"research-key.dpapi");
        if(apiKey.Length>0){if(apiKey.Length is <20 or >1024||!apiKey.StartsWith("sk-")||apiKey.Any(char.IsWhiteSpace))throw new InvalidOperationException("Enter the existing OpenAI API key without whitespace.");var bytes=Encoding.UTF8.GetBytes(apiKey);try{File.WriteAllBytes(keyPath,ProtectedData.Protect(bytes,Encoding.UTF8.GetBytes("DDHI.ClinicalResearch.v1"),DataProtectionScope.LocalMachine));}finally{CryptographicOperations.ZeroMemory(bytes);}}
        if(settings.Enabled&&!File.Exists(keyPath))throw new InvalidOperationException("Enter the existing API key before enabling automatic research.");
        var settingsPath=Path.Combine(profile.DataRoot,"research.json");File.WriteAllText(settingsPath,JsonSerializer.Serialize(settings));var cache=Path.Combine(profile.DataRoot,"research-cache");Directory.CreateDirectory(cache);
        if(profile.ServicesConfigured){GrantFile(settingsPath,ApiService);if(File.Exists(keyPath))GrantFile(keyPath,ApiService);GrantDirectory(cache,ApiService,System.Security.AccessControl.FileSystemRights.Modify,true);}
        log(settings.Enabled?"Automatic source-linked draft research enabled; API credentials are protected and never sent to clients.":"Automatic reference research disabled.");
    }
}

public partial class MainWindow
{
    string researchSetupRoot="";
    void FillResearchSetup(bool force=false)
    {
        ResearchSave.IsEnabled=profile.Prepared&&!PreviewOnly&&ServerController.IsAdministrator&&!busy;
        if(!force&&researchSetupRoot==profile.DataRoot)return;researchSetupRoot=profile.DataRoot;
        var path=Path.Combine(profile.DataRoot,"research.json");var settings=File.Exists(path)?JsonSerializer.Deserialize<ClinicalResearchSettings>(File.ReadAllText(path))??new():new();
        ResearchEnabled.IsChecked=settings.Enabled;ResearchModel.Text=settings.Model;ResearchKey.Clear();
        ResearchSave.IsEnabled=profile.Prepared&&!PreviewOnly&&ServerController.IsAdministrator&&!busy;
        ResearchStatus.Text=PreviewOnly?"Installer preview: enter the existing key on the dedicated server after installation.":!ServerController.IsAdministrator?"Reopen Server Control as Administrator using the original setup Windows account.":File.Exists(Path.Combine(profile.DataRoot,"research-key.dpapi"))?"An encrypted key is saved. Leave the password field empty to retain it.":"No key configured. Enter the same OpenAI API key you use in AI Clinical Intelligence directly here; never send it in chat.";
    }
    async void SaveResearchSetup(object sender,RoutedEventArgs e)=>await Guard(()=>{
        try{controller.SaveResearchSetup(new(ResearchEnabled.IsChecked==true,ResearchModel.Text.Trim()),ResearchKey.Password);FillResearchSetup(true);Banner.Text="Research setup saved. It takes effect on the next research request; no database migration is needed.";}finally{ResearchKey.Clear();}return Task.CompletedTask;
    });
}
