using AppWithDapper.Services;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();
ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
builder.Services.AddHttpClient();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin",
        policy => policy.WithOrigins("https://localhost:7075") 
                        .AllowAnyHeader()
                        .AllowAnyMethod());
});
var app = builder.Build();
Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", @"D:/Sahil/sahil/AppWithDapper/newagent-naac-9ce3ad71e16b.json");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors("AllowSpecificOrigin");
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
