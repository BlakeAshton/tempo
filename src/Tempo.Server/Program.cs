var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Sync endpoints (REST history + WebSocket) and PostgreSQL arrive in a later milestone.
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "tempo-server" }));

app.Run();
