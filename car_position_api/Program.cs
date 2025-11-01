using Azure.Messaging.EventHubs.Producer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shared;
using Shared.Models;
using Swashbuckle.AspNetCore.SwaggerGen;


var builder = WebApplication.CreateBuilder(args);


#region Event Hubs
var config = new ConfigurationBuilder()
			.AddJsonFile("appsettings.json")
			.Build();

var eventHubsConf = new List<EventHubConfig>();
config.GetSection("EventHubs").Bind(eventHubsConf);
string eventHubsConnectionString = config["EventHubsConnectionString"]??throw new InvalidDataException("EventHubsConnectionString ne obstaja");
// var producerClient = new EventHubProducerClient(connectionStrings, eventHubName);
var eventHubs = new Dictionary<string, Hub>();
foreach (var cfg in eventHubsConf)
{
	var client = new EventHubProducerClient(eventHubsConnectionString, cfg.EventHubName);
	eventHubs.Add(cfg.EventHubName, new (cfg.EventHubName , client, cfg.LatMin, cfg.LatMax));
}
#endregion

#region Timescale
string connectionString = "Host=host.docker.internal;Port=5432;Database=mydb;Username=postgres;Password=postgres;Trust Server Certificate=true;";
builder.Services.AddDbContextFactory<PostgresContext>(options => options.UseNpgsql(connectionString));


var optionsBuilder = new DbContextOptionsBuilder<PostgresContext>();
optionsBuilder.UseNpgsql(connectionString);


Dictionary<int, string> regionLookup;
using (var context = new PostgresContext(optionsBuilder.Options))
{
	regionLookup = context.LookupRegistration
		.ToDictionary(r => r.Id, r => r.Region);
}
builder.Services.AddSingleton(regionLookup);
#endregion



builder.Services.AddSingleton(eventHubs);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();


// Definitions
public record Hub (string Name, EventHubProducerClient Producer, double LatMin, double LatMax);