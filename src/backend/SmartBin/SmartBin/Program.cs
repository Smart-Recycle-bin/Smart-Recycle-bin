using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using SmartBin.Common;
using SmartBin.Context;
using SmartBin.Context.Seeding;
using SmartBin.DependencyInjection;
using SmartBin.Firebase;
using SmartBin.Hubs;

namespace SmartBin
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            DotEnvLoader.LoadIfPresent(args);

            var builder = WebApplication.CreateBuilder(args);
            builder.Configuration.AddEnvironmentMappings();
            DotEnvLoader.ValidateStartupConfiguration(builder.Configuration, builder.Environment);

            if (!builder.Environment.IsEnvironment("Testing") ||
                !string.IsNullOrWhiteSpace(builder.Configuration["Firebase:ServiceAccountPath"]))
            {
                FirebaseInitializer.Initialize(builder.Configuration);
            }

            // Allow multipart uploads up to 5 MB (4 MB photo + overhead)
            builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
            {
                o.MultipartBodyLengthLimit = 5 * 1024 * 1024; // 5 MB
            });
            builder.WebHost.ConfigureKestrel(k =>
            {
                k.Limits.MaxRequestBodySize = 5 * 1024 * 1024; // 5 MB
            });

            // Configure Services via Modular Extensions
            builder.Services.AddApiControllers();
            builder.Services.AddCorsPolicy(builder.Configuration);
            builder.Services.AddPersistence(builder.Configuration);
            builder.Services.AddApplicationServices();
            builder.Services.AddJwtAuthentication(builder.Configuration);

            var app = builder.Build();

            // Apply database migrations before running seed queries.
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                if (context.Database.IsSqlServer())
                {
                    await context.Database.MigrateAsync();
                }
            }

            // Core role initialization across environments
            await DataSeeder.SeedRolesAsync(app.Services);

            // Demo users and sample records only in Development
            if (app.Environment.IsDevelopment())
            {
                await AdminDemoDataSeeder.SeedAsync(app.Services);
            }

            // HTTP Request Pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();

            }

            app.UseCors();

            if (app.Environment.IsDevelopment())
            {
                var uploadsRootPath = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "uploads");
                Directory.CreateDirectory(uploadsRootPath);

                app.UseStaticFiles(new StaticFileOptions
                {
                    FileProvider = new PhysicalFileProvider(uploadsRootPath),
                    RequestPath = "/uploads"
                });
            }

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.MapHub<SessionHub>("/hubs/sessions");

            await app.RunAsync();
        }
    }
}
