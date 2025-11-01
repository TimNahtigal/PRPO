using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Consumer;
using Azure.Messaging.EventHubs.Processor;
using Azure.Storage.Blobs;
using CarConsumer;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shared.Models;


var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddLogging();
#region Timescale
string connectionString = "";
builder.Services.AddDbContextFactory<PostgresContext>(options => options.UseNpgsql(connectionString));
#endregion

#region Event hubs
//TODO region bo kubernetes doloèal
string REGION = "EU";
var storageClient = new BlobContainerClient(
			"",
			"eventhubsblob");
storageClient.CreateIfNotExists();

string EVENT_HUBS_CONNECTION_STRING = "";

var processor = new EventProcessorClient(
	storageClient,
	EventHubConsumerClient.DefaultConsumerGroupName,
	EVENT_HUBS_CONNECTION_STRING,
	REGION);

#endregion

builder.Services.AddSingleton(processor);
builder.Services.AddHostedService<Worker>();


var host = builder.Build();
host.Run();
