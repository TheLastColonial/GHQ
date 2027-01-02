using GHQ.Core.Game;
using GHQ.Server.Hubs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
// Every new game starts from the demo scenario until scenario setup exists.
builder.Services.AddSingleton(new GameRegistry(DemoScenario.Create));

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapHub<GameHub>("/hubs/game");

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
