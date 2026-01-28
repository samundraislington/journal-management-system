using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace SAMJOURNAL;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => { fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"); });

        builder.Services.AddMauiBlazorWebView();

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "app.db");
        Console.WriteLine($"[DB PATH] {dbPath}");

        builder.Services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlite($"Data Source={dbPath}");
            options.EnableSensitiveDataLogging();
        });


#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif



        builder.Services.AddScoped<UserService>();
        builder.Services.AddScoped<EntryService>();
        builder.Services.AddScoped<EntryTagService>();
        builder.Services.AddScoped<EntryMoodService>();
        builder.Services.AddScoped<MoodsService>();
        builder.Services.AddScoped<TagsService>();
        // Add this to your services
        builder.Services.AddScoped<UserSession>();

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
            Console.WriteLine("[DB] Tables ensured");
        }

        return app;

    }


}