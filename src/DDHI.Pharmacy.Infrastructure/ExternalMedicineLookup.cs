using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;

namespace DDHI.Pharmacy.Infrastructure;

// RxNorm supplies identity, never interaction coverage, formulary approval or stock.
public sealed class ExternalMedicineLookup(HttpClient client)
{
    readonly ConcurrentDictionary<string,(DateTimeOffset At,InteractionIdentity Item)> cache=new();
    readonly SemaphoreSlim network=new(1);DateTimeOffset lastCall;
    readonly ConcurrentDictionary<string,(DateTimeOffset At,InteractionCandidate[] Items)> searches=new();
    static readonly string[] AllowedTypes=["IN","PIN","MIN","SCD","SBD"];
    public static bool ValidId(string value)=>System.Text.RegularExpressions.Regex.IsMatch(value,"^[0-9]{1,12}$");
    async Task<JsonElement> Get(string suffix,CancellationToken token=default)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var entered=false;try{await network.WaitAsync(timeout.Token);entered=true;var delay=TimeSpan.FromMilliseconds(100)-(DateTimeOffset.UtcNow-lastCall);if(delay>TimeSpan.Zero)await Task.Delay(delay,timeout.Token);lastCall=DateTimeOffset.UtcNow;
        using var response=await client.GetAsync("https://rxnav.nlm.nih.gov/REST/"+suffix,HttpCompletionOption.ResponseHeadersRead,timeout.Token);response.EnsureSuccessStatusCode();
        await using var stream=await response.Content.ReadAsStreamAsync(timeout.Token);using var memory=new MemoryStream();var buffer=new byte[8192];int n;
        while((n=await stream.ReadAsync(buffer,timeout.Token))>0){Safety.Require(memory.Length+n<=2000000,"External identity response exceeds limits.");memory.Write(buffer,0,n);}
        return JsonSerializer.Deserialize<JsonElement>(memory.ToArray());
        }catch(Exception ex)when(ex is HttpRequestException or OperationCanceledException or JsonException or IOException){throw new InvalidOperationException("External terminology is unavailable or timed out. Refine/retry the name, or use an unlisted name for explicitly unverified research.",ex);}finally{if(entered)network.Release();}
    }
    public async Task<InteractionCandidate[]> Search(string query)
    {
        Safety.Require(query.Trim().Length is >=2 and <=120&&!query.Any(char.IsControl),"Enter 2–120 characters of a medicine name only.");
        var cacheKey=query.Trim().ToLowerInvariant();if(searches.TryGetValue(cacheKey,out var cached)&&cached.At>DateTimeOffset.UtcNow.AddHours(-12))return cached.Items;
        using var overall=new CancellationTokenSource(TimeSpan.FromSeconds(18));var rows=new Dictionary<string,InteractionCandidate>();
        var products=await Get("drugs.json?name="+Uri.EscapeDataString(query.Trim()),overall.Token);
        if(products.TryGetProperty("drugGroup",out var group)&&group.TryGetProperty("conceptGroup",out var groups))foreach(var g in groups.EnumerateArray())
            if(AllowedTypes.Contains(g.GetProperty("tty").GetString())&&g.TryGetProperty("conceptProperties",out var items))foreach(var item in items.EnumerateArray()){
                var id=item.GetProperty("rxcui").GetString()!;if(ValidId(id))rows.TryAdd(id,new("rx:"+id,item.GetProperty("name").GetString()!,"NLM RxNorm; confirm exact product"));}
        var exact=await Get("rxcui.json?name="+Uri.EscapeDataString(query.Trim())+"&search=2",overall.Token);
        if(exact.TryGetProperty("idGroup",out var ids)&&ids.TryGetProperty("rxnormId",out var list))foreach(var id in list.EnumerateArray().Take(5)){
            var key=id.GetString()!;if(!ValidId(key)||rows.ContainsKey(key))continue;var property=await Get("rxcui/"+key+"/properties.json",overall.Token);
            if(property.TryGetProperty("properties",out var p)&&AllowedTypes.Contains(p.GetProperty("tty").GetString()))rows.TryAdd(key,new("rx:"+key,p.GetProperty("name").GetString()!,"NLM RxNorm; confirm identity"));}
        var result=rows.Values.OrderByDescending(x=>x.Name.Equals(query.Trim(),StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x.Name).Take(30).ToArray();
        foreach(var old in searches.Where(x=>x.Value.At<DateTimeOffset.UtcNow.AddHours(-12)).Take(512))searches.TryRemove(old.Key,out _);if(searches.Count<512)searches[cacheKey]=(DateTimeOffset.UtcNow,result);return result;
    }
    public async Task<InteractionIdentity> Resolve(string id)
    {
        Safety.Require(ValidId(id),"Invalid external medicine identifier.");
        if(cache.TryGetValue(id,out var existing)&&existing.At>DateTimeOffset.UtcNow.AddHours(-24))return existing.Item;
        using var overall=new CancellationTokenSource(TimeSpan.FromSeconds(18));var property=await Get("rxcui/"+id+"/properties.json",overall.Token);Safety.Require(property.TryGetProperty("properties",out var p)&&AllowedTypes.Contains(p.GetProperty("tty").GetString()),"Select a specific generic or complete branded product; a brand family alone is ambiguous.");
        var related=await Get("rxcui/"+id+"/related.json?tty=IN",overall.Token);var ingredients=new Dictionary<string,InteractionIngredient>();
        if(related.TryGetProperty("relatedGroup",out var group)&&group.TryGetProperty("conceptGroup",out var groups))foreach(var g in groups.EnumerateArray())if(g.TryGetProperty("conceptProperties",out var items))foreach(var item in items.EnumerateArray()){
            var key=item.GetProperty("rxcui").GetString()!;if(ValidId(key))ingredients.TryAdd(key,new("rx:"+key,item.GetProperty("name").GetString()!));}
        Safety.Require(ingredients.Count is >0 and <=20,"Active ingredients could not be established from the external terminology; this medicine is unresolved.");
        var identity=new InteractionIdentity("rx:"+id,p.GetProperty("name").GetString()!,p.GetProperty("tty").GetString()=="SBD"?p.GetProperty("name").GetString()!:"","Included in selected product name when specified","Included in selected product name when specified","Confirm from packaging/prescription",ingredients.Values.OrderBy(x=>x.Key).ToArray(),"https://rxnav.nlm.nih.gov/REST/rxcui/"+id+"/related.json?tty=IN","NLM RxNorm retrieved "+DateTimeOffset.UtcNow.ToString("yyyy-MM-dd"),true,"External terminology identity only. Confirm the exact ingredients and formulation; Philippine registration and interaction coverage are not inferred.");
        foreach(var old in cache.Where(x=>x.Value.At<DateTimeOffset.UtcNow.AddHours(-24)).Take(500))cache.TryRemove(old.Key,out _);
        Safety.Require(cache.Count<5000,"External identity cache is full; try later.");cache[id]=(DateTimeOffset.UtcNow,identity);return identity;
    }
}
