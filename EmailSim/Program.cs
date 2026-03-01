using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<EmailSimulator>();
builder.Services.AddSingleton<GameStateService>();
builder.Services.AddHostedService<EmailPickerService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// #region agent log
// Only redirect HTTP→HTTPS when NOT in development, so Unity (localhost HTTP) gets direct 200
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
// #endregion

app.MapGet("/api/stats", (GameStateService gameState) =>
{
    return Results.Ok(new
    {
        emailCount = gameState.EmailCount,
        agentCount = gameState.AgentCount,
        totalCount = gameState.TotalCount,
        maxLimit = gameState.MaxLimit
    });
});

app.MapGet("/api/emails/pending", (GameStateService gameState, IWebHostEnvironment env) =>
{
    // #region agent log
    Console.WriteLine("[DEBUG 656bb1] GET /api/emails/pending handler hit");
    try
    {
        var logPath = System.IO.Path.Combine(env.ContentRootPath ?? ".", "debug-656bb1.log");
        System.IO.File.AppendAllText(logPath, "{\"sessionId\":\"656bb1\",\"hypothesisId\":\"H1\",\"location\":\"Program.cs:emails/pending\",\"message\":\"Handler hit\",\"data\":{},\"timestamp\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
    }
    catch (Exception ex) { Console.WriteLine("[DEBUG 656bb1] Handler log write failed: " + ex.Message); }
    // #endregion
    var emails = gameState.DequeuePendingEmails();
    return Results.Ok(emails);
});

app.MapPost("/api/email/click", (EmailModel email) =>
{
    if (email.IsPhishing)
    {
        string warning = email.Type switch
        {
            PhishingType.FakeLink => "⚠️ 警告：這個連結指向一個虛假網站，可能會竊取你的密碼！",
            PhishingType.UrgentThreat => "⚠️ 警告：這封郵件使用威脅語氣強迫你操作，這是常見的詐騙手段。",
            PhishingType.GiftScam => "⚠️ 警告：天底下沒有免費的午餐！這是典型的不實中獎誘惑。",
            _ => email.WarningMessage
        };
        return Results.Ok(new { isPhishing = true, warningMessage = warning, phishingType = email.Type.ToString() });
    }
    return Results.Ok(new { isPhishing = false });
});

app.MapPost("/api/reset", (GameStateService gameState) =>
{
    gameState.ResetCounts();
    return Results.Ok(new { message = "已歸零，Game Loop 將恢復運作。" });
});

// 聊天機器人 API（與 Unity 同一 baseUrl）
app.MapPost("/api/chat", (ChatRequestBody body) =>
{
    string userMessage = body?.Message ?? "";
    // 簡易回覆：可之後改接真正 AI。Unity 端需 reply 欄位。
    string reply = string.IsNullOrWhiteSpace(userMessage)
        ? "你好！有什麼想問的嗎？"
        : $"收到：「{userMessage.Trim()}」。這是 EmailSim 聊天機器人的回覆，可於後端接上真實 AI。";
    return Results.Ok(new { reply });
});

// #region agent log
var isDev = app.Environment.IsDevelopment();
Console.WriteLine($"[DEBUG 656bb1] Backend started, IsDevelopment={isDev}, HttpsRedirect={(isDev ? "OFF" : "ON")}");
try
{
    var startupLogPath = System.IO.Path.Combine(app.Environment.ContentRootPath ?? ".", "debug-656bb1.log");
    System.IO.File.WriteAllText(startupLogPath, "{\"sessionId\":\"656bb1\",\"hypothesisId\":\"H1\",\"location\":\"Program.cs:startup\",\"message\":\"Backend started\",\"data\":{\"isDevelopment\":" + isDev.ToString().ToLowerInvariant() + "},\"timestamp\":" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + "}\n");
}
catch (Exception ex) { Console.WriteLine("[DEBUG 656bb1] Log file write failed: " + ex.Message); }
// #endregion

app.Run();

public class EmailPickerService : BackgroundService
{
    private readonly EmailSimulator _emailSimulator;
    private readonly GameStateService _gameState;
    private readonly IConfiguration _configuration;
    private readonly Random _random = new();

    public EmailPickerService(EmailSimulator emailSimulator, GameStateService gameState, IConfiguration configuration)
    {
        _emailSimulator = emailSimulator;
        _gameState = gameState;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalSeconds = _configuration.GetValue("GameLoop:IntervalSeconds", 60);
        int maxLimit = _configuration.GetValue("GameLoop:MaxLimit", 10);
        int forceAgentThreshold = _configuration.GetValue("GameLoop:ForceAgentThreshold", 5);

        _gameState.MaxLimit = maxLimit;

        while (!stoppingToken.IsCancellationRequested)
        {
            if (_gameState.TotalCount >= _gameState.MaxLimit)
            {
                Console.WriteLine($"\n⏸️ [暫停] 已達到 {_gameState.MaxLimit} 次操作。等待 TotalCount 歸零後才恢復... (可呼叫 POST /api/reset 歸零)");
                while (_gameState.TotalCount >= _gameState.MaxLimit && !stoppingToken.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
                Console.WriteLine($"\n🚀 === 新一輪模擬開始 (目標: {_gameState.MaxLimit} 次) ===");
                continue;
            }

            int choice;
            if (_gameState.EmailCount >= forceAgentThreshold)
            {
                Console.WriteLine("⚠️ [安全提示] 郵件發送已達 5 次，強制啟動 AI Agent 檢查...");
                choice = 1;
            }
            else
            {
                choice = _random.Next(0, 2);
            }

            if (choice == 0)
            {
                var email = _emailSimulator.GetRandomEmail();
                _gameState.AddEmail(email);
                _gameState.IncrementEmailCount();
                Console.WriteLine($"📧 [郵件] {DateTime.Now:HH:mm:ss} - {email.Sender} | {email.Subject}{(email.IsPhishing ? " [PHISHING]" : "")}");
            }
            else
            {
                _gameState.IncrementAgentCount();
                Console.WriteLine($"🤖 [AI] AI Agent 正在執行掃描任務。");
            }

            Console.WriteLine($"📊 進度：Email({_gameState.EmailCount}) + Agent({_gameState.AgentCount}) = {_gameState.TotalCount}/{_gameState.MaxLimit}");

            await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
        }
    }
}

public record ChatRequestBody(string? Message);
