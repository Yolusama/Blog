using System.Text.Json;
using Blog.Shared.Functional;

namespace Blog.Shared;

public static class Constants
{
    public const string Redis = nameof(Redis);
    public const string SySDb = nameof(SySDb);
    public const string MigrationDb = nameof(MigrationDb);
    public const string FileResponseHeader = "application/octet-stream";
    public const string TokenHeader = "Authorization";
    public const string DefaultUserAvatar = "default-user.png";
    public const string DefaultArticleCover = "default-article-cover.png";
    public const string RabbitMQConfigKey = "RabbitMQConfig";
    public const string MarkDownFileExtension = ".md";
    public const string HTMLFileExtension = ".html";
    public const string UserCreations = "Creations";
    public const int ChannelCapacity = 1024;
    public const int EOF = -1;
    public const string StaticFiles = nameof(StaticFiles);
    public const string StaticFilesRequestPath = StaticFiles + ":RequestPath";
    public const string StaticFilesStorePath = StaticFiles + ":BasePath";
    public const string CorsAllowedOrigins = "Cors:AllowedOrigins";
    public const string HubPathKey = "HubPath";
    public const string Untitled = "未命名";
    public const int UserMaxDraftCount = 5;
    public const int ArticleRankingMaxCount = 10;
    public const int Week = 7;
    public const int HalfMonth = 15;
    public const string WSTokenHeader = "access_token";

    public static string[] ImageExtensions { get; } =
    [
        ".bmp", ".iff", ".ilbm", ".tiff", ".tif", ".png", ".gif", ".jpeg", ".jpg", ".mng", ".xpm", ".psd", ".sai",
        ".psp", ".ufo", ".xcf", ".pcx", ".ppm", ".webp", ".ps", ".eps", ".ai", ".fh", ".swf", ".fla", ".svg", ".wmf",
        ".dxf", ".cgm", ".tga", ".exif", ".fpx", ".cdr", ".pcd", ".raw", ".avif", ".apng", ".hdr"
    ];

    public static TimeSpan LoginExpire { get; } = TimeSpan.FromDays(7);
    public static TimeSpan RegisterExpire { get; } = TimeSpan.FromMinutes(3);
    public static JsonSerializerOptions SmallCamelcase { get; } = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };
}