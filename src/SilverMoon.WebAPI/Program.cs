using System.Text;
using SilverMoon.Infrastructure.Excel;
using SilverMoon.Infrastructure.Persistence;
using SilverMoon.WebAPI.Extensions;
using SilverMoon.WebAPI.Live;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;

const string MigrateSwitch = "--migrate";

Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args.Where(arg => arg != MigrateSwitch).ToArray());

builder.Services.AddServices(builder.Configuration);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
                               | ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedPrefix;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

if (args.Contains(MigrateSwitch))
{
    await app.Services.MigrateDatabaseAsync();
    return;
}

if (app.Environment.IsDevelopment())
{
    await app.Services.MigrateDatabaseAsync();
    if (app.Configuration["Import:FirstWorkbook"] is { } folder)
    {
        await app.Services.ImportFirstWorkbookAsync(Path.Combine(app.Environment.ContentRootPath, folder));
    }
}

app.UseForwardedHeaders();

app.UseSerilogRequestLogging();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<LiveHub>(LiveHub.Path);

app.Run();
