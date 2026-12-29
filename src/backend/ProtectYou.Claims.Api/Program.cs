using System.Text.Json;
using System.Text.Json.Serialization;
using ProtectYou.Claims.Api.Errors;
using ProtectYou.Claims.Api.Middleware;
using ProtectYou.Claims.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options => options.AddPolicy(CorsPolicies.AngularDevelopment, policy =>
    policy.WithOrigins(CorsPolicies.AngularDevelopmentOrigin)
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ClaimsExceptionHandler>();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ProtectYou Claims Workbench API",
        Version = "v1",
        Description = "Claims adjuster workflow endpoints."
    });
});
builder.Services.AddClaimsInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<ClaimsDatabaseInitializer>();
    await initializer.InitializeAsync();
}

app.UseMiddleware<HttpRequestLoggingMiddleware>();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "ProtectYou Claims API v1"));
}

app.UseRouting();
app.UseCors(CorsPolicies.AngularDevelopment);
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
