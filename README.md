# LINE Bot LLM — .NET 9 Web API

一個使用 .NET 9 Web API 搭配 LLM 的 LINE Bot，解決 LINE Webhook 30 秒超時與 LLM 延遲的衝突。

## 架構流程

```
[用戶訊息]
    │
    ▼
[LINE Webhook] ──POST──► [ASP.NET Core 9 API]
                              │
                        1. 驗證 Signature (HMAC-SHA256)
                        2. 寫入 SQLite (MessageLog)
                        3. 立即回傳 200 OK
                              │
                              ▼
                      [Background Service]
                              │
                        1. LINE displayLoading API
                        2. 撈歷史對話 + 呼叫 LLM
                        3. LINE replyMessage API
```

## 專案結構

```
LineBotLLM/
├── Controllers/
│   └── WebhookController.cs      # LINE Webhook 接收端點
├── Data/
│   └── AppDbContext.cs           # EF Core DbContext
├── Models/
│   ├── ConversationHistory.cs    # 對話歷史紀錄
│   ├── LineWebhookPayload.cs     # LINE Webhook JSON 模型
│   └── MessageLog.cs            # 訊息佇列紀錄
├── Services/
│   ├── LineMessagingService.cs   # LINE Messaging API 呼叫
│   ├── LlmService.cs            # LLM (OpenAI-compatible) 呼叫
│   └── MessageProcessingService.cs  # 背景佇列處理服務
├── appsettings.json
└── Program.cs
```

## 設定

編輯 `appsettings.json`（或使用環境變數/User Secrets）：

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=linebinding.db"
  },
  "Line": {
    "ChannelAccessToken": "<YOUR_LINE_CHANNEL_ACCESS_TOKEN>",
    "ChannelSecret": "<YOUR_LINE_CHANNEL_SECRET>"
  },
  "Llm": {
    "ApiKey": "<YOUR_OPENAI_API_KEY>",
    "BaseUrl": "https://api.openai.com/v1",
    "Model": "gpt-4o-mini",
    "MaxHistoryMessages": 20,
    "SystemPrompt": "You are a helpful assistant."
  }
}
```

> **注意**：請勿將包含機密資訊的 `appsettings.json` 提交至版本控制。使用 `appsettings.Development.json` 或 `.NET User Secrets` 管理本地開發設定。

## 部署步驟

### 前置需求

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- LINE Developers 帳號與 Messaging API Channel

### 1. 取得 LINE Channel 設定

1. 登入 [LINE Developers Console](https://developers.line.biz/)
2. 建立或選擇一個 Messaging API Channel
3. 取得 **Channel Access Token** 及 **Channel Secret**

### 2. 設定應用程式

```bash
# 使用 .NET User Secrets（建議用於開發）
dotnet user-secrets init
dotnet user-secrets set "Line:ChannelAccessToken" "YOUR_TOKEN"
dotnet user-secrets set "Line:ChannelSecret" "YOUR_SECRET"
dotnet user-secrets set "Llm:ApiKey" "YOUR_OPENAI_KEY"
```

### 3. 執行應用程式

```bash
dotnet run
```

預設監聽 `http://localhost:5000`。

### 4. 設定 LINE Webhook URL

1. 將應用程式部署至公開可存取的伺服器（或使用 [ngrok](https://ngrok.com/) 進行本地測試）
2. 在 LINE Developers Console 的 Webhook URL 填入：`https://<your-domain>/webhook`
3. 開啟 **Use webhook** 選項並點擊 **Verify** 測試連線

### 5. ngrok 本地測試

```bash
ngrok http 5000
# 複製 https URL，填入 LINE Webhook URL
```

## 資料庫說明

應用程式啟動時自動建立以下資料表（EnsureCreated）：

| 資料表 | 說明 |
|--------|------|
| `MessageLogs` | 儲存待處理訊息佇列，含處理狀態與重試次數 |
| `ConversationHistories` | 儲存每位用戶的對話歷史，用於提供 LLM 上下文 |

若您原本已有 `linebinding.db`，這兩個資料表將會自動新增，不影響現有資料。

## 相依套件

| 套件 | 版本 | 用途 |
|------|------|------|
| `Microsoft.EntityFrameworkCore.Sqlite` | 9.0.x | SQLite 資料庫存取 |
| `Microsoft.EntityFrameworkCore.Design` | 9.0.x | EF Core 工具支援 |

## 錯誤處理與重試

- 訊息處理失敗時自動重試，最多 **3 次**
- 錯誤訊息記錄於 `MessageLogs.ErrorMessage`
- Background Service 每 **2 秒** 輪詢一次待處理訊息
- 使用 `ILogger` 記錄完整錯誤日誌

## 支援的 LLM

任何相容 OpenAI Chat Completions API 的服務均可使用，例如：
- OpenAI GPT-4o, GPT-4o-mini
- Azure OpenAI
- Ollama（本地模型）
- Groq、Together AI 等第三方服務

修改 `Llm:BaseUrl` 指向目標服務端點即可。
