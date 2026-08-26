using LineBotLLM.Data;
using LineBotLLM.Models;
using Microsoft.EntityFrameworkCore;

namespace LineBotLLM.Services;

public class MessageProcessingService(
    IServiceScopeFactory scopeFactory,
    LineMessagingService lineService,
    LlmService llmService,
    IDataRetrievalService dataRetrievalService,
    ILogger<MessageProcessingService> logger) : BackgroundService
{
    private const int PollingIntervalMs = 2000;
    private const int MaxRetries = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("MessageProcessingService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in message processing loop.");
            }

            await Task.Delay(PollingIntervalMs, stoppingToken);
        }
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.MessageLogs
            .Where(m => !m.IsProcessed && m.RetryCount < MaxRetries)
            .OrderBy(m => m.Timestamp)
            .Take(10)
            .ToListAsync(ct);

        foreach (var msg in pending)
        {
            if (ct.IsCancellationRequested) break;
            await ProcessMessageAsync(db, msg, ct);
        }
    }

    private async Task ProcessMessageAsync(AppDbContext db, MessageLog msg, CancellationToken ct)
    {
        try
        {
            // Show loading animation
            await lineService.DisplayLoadingAsync(msg.UserId);

            // Fetch conversation history
            var history = await db.ConversationHistories
                .Where(c => c.UserId == msg.UserId)
                .OrderBy(c => c.Timestamp)
                .ToListAsync(ct);

            var chatMessages = history
                .Select(h => new ChatMessage(h.Role, h.Content))
                .ToList();
            chatMessages.Add(new ChatMessage("user", msg.MessageText));

            // Retrieve RAG context based on message keywords
            var context = await dataRetrievalService.FormatContextForPromptAsync(msg.UserId, msg.MessageText, ct);

            // Call LLM with or without retrieved context
            var reply = string.IsNullOrWhiteSpace(context)
                ? await llmService.GetCompletionAsync(chatMessages, ct)
                : await llmService.GetCompletionWithContextAsync(chatMessages, context, ct);

            // Send reply
            await lineService.ReplyMessageAsync(msg.ReplyToken, reply);

            // Save conversation history
            db.ConversationHistories.Add(new ConversationHistory
            {
                UserId = msg.UserId,
                Role = "user",
                Content = msg.MessageText,
                Timestamp = msg.Timestamp
            });
            db.ConversationHistories.Add(new ConversationHistory
            {
                UserId = msg.UserId,
                Role = "assistant",
                Content = reply,
                Timestamp = DateTime.UtcNow
            });

            msg.IsProcessed = true;
            msg.ErrorMessage = null;
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Processed message {Id} for user {UserId}", msg.Id, msg.UserId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to process message {Id} (attempt {Retry})", msg.Id, msg.RetryCount + 1);
            msg.RetryCount++;
            msg.ErrorMessage = ex.Message;
            await db.SaveChangesAsync(ct);
        }
    }
}
