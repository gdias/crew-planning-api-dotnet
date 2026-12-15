using Api.Data;
using Api.Endpoints;
using Microsoft.EntityFrameworkCore;

// Builder
var builder = WebApplication.CreateBuilder(args);


// Services
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddOpenApi();

// App
var app = builder.Build();

// Docs open API
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Middleware
// app.UseHttpsRedirection();

// Endpoints
app.MapApiEndpoints();

app.Run();

