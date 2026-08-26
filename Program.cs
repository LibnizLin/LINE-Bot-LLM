using LineBotLLM.Data;
using LineBotLLM.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// LINE Messaging
builder.Services.Configure<LineMessagingOptions>(builder.Configuration.GetSection("Line"));
builder.Services.AddHttpClient<LineMessagingService>();

// LLM
builder.Services.Configure<LlmOptions>(builder.Configuration.GetSection("Llm"));
builder.Services.AddHttpClient<LlmService>();

// Background processing
builder.Services.AddHostedService<MessageProcessingService>();

// RAG / Data retrieval
builder.Services.Configure<ExternalApiOptions>(builder.Configuration.GetSection("ExternalApis"));
builder.Services.AddSingleton<IKeywordDetectionService, KeywordDetectionService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IDataRetrievalService, DataRetrievalService>();

builder.Services.AddControllers();

var app = builder.Build();

// Ensure database is created/migrated on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseRouting();
app.MapControllers();

app.Run();
