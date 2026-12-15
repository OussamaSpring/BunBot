namespace BunBot.Data.Database;

internal static class Schema
{
    public const string CreateTables = @"
        CREATE TABLE IF NOT EXISTS Models (
            Id          TEXT PRIMARY KEY,
            Name        TEXT NOT NULL,
            FileName    TEXT NOT NULL,
            FolderPath  TEXT NOT NULL,
            ContextSize INTEGER NOT NULL DEFAULT 4096,
            Temperature REAL    NOT NULL DEFAULT 0.7,
            MaxTokens   INTEGER NOT NULL DEFAULT 2048,
            Threads     INTEGER NOT NULL DEFAULT 4,
            GpuLayers   INTEGER NOT NULL DEFAULT 0,
            SizeBytes     INTEGER NOT NULL DEFAULT 0,
            ParameterSize TEXT    NOT NULL DEFAULT '',
            Description   TEXT    NOT NULL DEFAULT '',
            Rating        TEXT    NOT NULL DEFAULT '',
            DownloadUrl   TEXT    NOT NULL DEFAULT '',
            Tags          TEXT             DEFAULT '[]',
            IsDownloaded INTEGER NOT NULL DEFAULT 0,
            CreatedAt   TEXT NOT NULL DEFAULT (datetime('now'))
        );

        CREATE TABLE IF NOT EXISTS Chats (
            Id        TEXT PRIMARY KEY,
            Title     TEXT NOT NULL DEFAULT 'New Chat',
            ModelId   TEXT NOT NULL,
            CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
            UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),
            FOREIGN KEY (ModelId) REFERENCES Models(Id)
        );

        CREATE TABLE IF NOT EXISTS Messages (
            Id        TEXT PRIMARY KEY,
            ChatId    TEXT NOT NULL,
            Role      TEXT NOT NULL,
            Content   TEXT NOT NULL,
            CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
            FOREIGN KEY (ChatId) REFERENCES Chats(Id) ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS Settings (
            Key       TEXT PRIMARY KEY,
            Value     TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
        );

        INSERT OR IGNORE INTO Settings (Key, Value) VALUES ('Theme',           'System');
        INSERT OR IGNORE INTO Settings (Key, Value) VALUES ('ActiveModelId',   '');
        INSERT OR IGNORE INTO Settings (Key, Value) VALUES ('ModelsDirectory', '');
        INSERT OR IGNORE INTO Settings (Key, Value) VALUES ('AppVersion',      '1.2.0');

        CREATE INDEX IF NOT EXISTS idx_messages_chat_id   ON Messages(ChatId);
        CREATE INDEX IF NOT EXISTS idx_chats_updated_at   ON Chats(UpdatedAt DESC);
        CREATE INDEX IF NOT EXISTS idx_chats_model_id     ON Chats(ModelId);
    ";
}