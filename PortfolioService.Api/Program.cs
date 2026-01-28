using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Options;
using StockService;
using CodeTest.Core.Interfaces;
using CodeTest.Infrastructure.Persistence;
using CodeTest.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ExternalApiSettings>(builder.Configuration.GetSection("ExternalApiSettings"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ExternalApiSettings>>().Value);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddScoped<IPortfolioService, CodeTest.Infrastructure.Services.PortfolioService>();
builder.Services.AddSingleton<IPortfolioRepository, PortfolioRepository>();
builder.Services.AddScoped<IStockService, StockService.StockService>(); //its off limits so we dont know what it behaves
builder.Services.AddScoped<ICurrencyService, CurrencyService>();

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "CodeTest", Version = "v1" });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "CodeTest v1"));
}

app.UseHttpsRedirection();

app.UseMiddleware<PortfolioService.Api.Validations.ExceptionHandlingMiddleware>();

app.UseRouting();

app.UseAuthorization();

app.MapPortfolioEndpoints();

app.Run();