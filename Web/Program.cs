using Bl;
using Dal;
using Microsoft.AspNetCore.HttpOverrides;
using Web.Errors;
using Web.Swagger;

namespace Web
{
    public class Program
    {
        private const string FrontendCorsPolicy = "Frontend";
        private const string AllowedOriginsSection = "Cors:AllowedOrigins";
        private const string DatabaseCheckName = "database";
        private const string MigrateOnStartupKey = "Database:MigrateOnStartup";
        private const string HttpsRedirectKey = "Https:Redirect";

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Composition root: the only place in Web that knows about Dal.
            builder.Services.AddDataAccess(builder.Configuration);
            builder.Services.AddBusinessLogic();

            builder.Services.AddControllers();
            builder.Services.AddHealthChecks().AddCheck<Dal.Health.DatabaseHealthCheck>(DatabaseCheckName);
            // Behind a reverse proxy the proxy terminates TLS; these headers give the API the real scheme and client address.
            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                // The proxy runs in the container network, whose addresses are not known in advance.
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            });
            builder.Services.AddProblemDetails();
            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            // The frontend generates its types from swagger.json, so nullability and required members must match the C# types.
            builder.Services.AddSwaggerGen(options =>
            {
                options.SupportNonNullableReferenceTypes();
                options.SchemaFilter<NonNullableAsRequiredSchemaFilter>();
                options.ParameterFilter<SortDirectionParameterFilter>();
            });

            AddFrontendCors(builder);

            var app = builder.Build();

            if (builder.Configuration.GetValue<bool>(MigrateOnStartupKey))
            {
                app.Services.ApplyMigrationsAsync().GetAwaiter().GetResult();
            }

            app.UseForwardedHeaders();
            app.UseExceptionHandler();
            app.UseCors(FrontendCorsPolicy);
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            // The reverse proxy in front of the container redirects HTTP to HTTPS, so the container turns this off.
            if (builder.Configuration.GetValue(HttpsRedirectKey, true))
            {
                app.UseHttpsRedirection();
            }
            app.UseAuthorization();
            app.MapControllers();
            app.MapHealthChecks("/health");
            app.Run();
        }

        private static void AddFrontendCors(WebApplicationBuilder builder)
        {
            if (builder.Environment.IsDevelopment())
            {
                // Any localhost port: ng serve falls back to another port when 4200 is taken.
                builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
                    policy.SetIsOriginAllowed(IsLocalhostOrigin)
                          .AllowAnyMethod()
                          .AllowAnyHeader()));
                return;
            }

            string[] allowedOrigins = builder.Configuration.GetSection(AllowedOriginsSection).Get<string[]>() ?? [];
            if (allowedOrigins.Length == 0)
            {
                throw new InvalidOperationException(
                    $"No CORS origins configured. Set '{AllowedOriginsSection}' for the '{builder.Environment.EnvironmentName}' environment.");
            }

            builder.Services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy =>
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyMethod()
                      .AllowAnyHeader()));
        }

        private static bool IsLocalhostOrigin(string origin)
        {
            return Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && uri.Host == "localhost";
        }
    }
}
