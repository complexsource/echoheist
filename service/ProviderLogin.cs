using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

// The initiating player must enter the one-time code displayed after provider authentication.
// No credentials or session tokens in query strings, deep links or browser storage.
sealed class ProviderLogin {
    record Ticket(string Provider,string Sub,long Until);
    readonly ConcurrentDictionary<string,Ticket> tickets=new();
    public readonly HashSet<string> Enabled=new();
    public ProviderLogin(WebApplicationBuilder builder,string origin){
        var auth=builder.Services.AddAuthentication().AddCookie("temporary",o=>o.Cookie.SecurePolicy=CookieSecurePolicy.Always);
        if(!origin.StartsWith("https://"))return;
        foreach(var provider in new[]{"Google","Apple"}){
            var client=builder.Configuration[provider+":ClientId"];
            var secret=builder.Configuration[provider+":ClientSecret"];
            if(string.IsNullOrWhiteSpace(client)||string.IsNullOrWhiteSpace(secret))continue;
            Enabled.Add(provider);
            auth.AddOpenIdConnect(provider,o=>{
                o.SignInScheme="temporary";
                o.Authority=provider=="Google"?"https://accounts.google.com":"https://appleid.apple.com";
                o.ClientId=client;o.ClientSecret=secret;o.CallbackPath="/callback/"+provider;
                o.ResponseType=OpenIdConnectResponseType.Code;o.ResponseMode=OpenIdConnectResponseMode.FormPost;
                o.MapInboundClaims=false;o.SaveTokens=false;o.UsePkce=provider=="Google";
                o.Scope.Clear();o.Scope.Add("openid");
                if(provider=="Apple")o.Scope.Clear();
                o.Events.OnRemoteFailure=async e=>{e.HandleResponse();e.Response.StatusCode=400;await e.Response.WriteAsync("Sign-in cancelled. Return to Echo Heist.");};
                o.Events.OnTicketReceived=async e=>{
                    e.HandleResponse();
                    var sub=e.Principal?.FindFirstValue("sub");
                    if(string.IsNullOrEmpty(sub)){e.Response.StatusCode=401;return;}
                    foreach(var pair in tickets)if(pair.Value.Until<Database.Now)tickets.TryRemove(pair.Key,out _);
                    string code=Database.Key(8);
                    tickets[Database.Hash(code)]=new Ticket(provider,Database.Hash(sub),Database.Now+180);
                    e.Response.Headers.CacheControl="no-store";
                    e.Response.ContentType="text/html; charset=utf-8";
                    await e.Response.WriteAsync("<meta name=viewport content='width=device-width, initial-scale=1'><body style='background:#071224;color:white;font:20px system-ui;padding:8%'><h2>Echo Heist</h2><p>Enter this code in your game within three minutes.</p><strong style='color:#67ffe0'>"+code+"</strong><p>Keep this code private. If you did not request it, close this page.</p>");
                };
            });
        }
    }
    public void Map(WebApplication app,Database db){
        app.UseAuthentication();
        app.MapGet("/signin/{provider}",(string provider)=>Enabled.Contains(provider)?
            Results.Challenge(new AuthenticationProperties{RedirectUri="/"},new[]{provider}):Results.NotFound());
        app.MapPost("/api/provider",(HttpContext c,Entry input)=>{
            if(!tickets.TryRemove(Database.Hash(input.Code??""),out var t)||t.Until<Database.Now)return Results.BadRequest();
            string guest=(string)c.Items["id"];
            return db.Write<IResult>(()=>{
                string existing=db.Val("SELECT id FROM providers WHERE provider=$0 AND sub=$1",t.Provider,t.Sub);
                if(existing!=null && existing!=guest && !input.Restore)return Results.Conflict();
                if(existing==null){
                    if(input.Restore || db.Exec("INSERT OR IGNORE INTO providers VALUES($0,$1,$2)",t.Provider,t.Sub,guest)!=1)return Results.Conflict();
                    existing=guest;
                }
                return Results.Ok(new{token=db.Login(existing),id=existing});
            });
        });
    }
}
record Entry(string Code,bool Restore=false);
