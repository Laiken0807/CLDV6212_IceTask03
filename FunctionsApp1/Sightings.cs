using Azure;
using Microsoft.Azure.WebJobs;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FunctionsApp1
{
    class Sightings
    {
        private readonly TableServiceClient _tableServiceClient;
        private const string TableName = "queuetable";

        public SightingsQueueHandler(TableServiceClient tableServiceClient)
        {
            _tableServiceClient = tableServiceClient;
        }

        [Function("SightingsQueueHandler")]
        public async Task Run(
            [QueueTrigger("sightings", Connection = "StorageConnection")] string queueMessage,
            FunctionContext context)
        {
            var log = context.GetLogger<SightingsQueueHandler>();
            log.LogInformation("Received queue message : {msg}", queueMessage);

            var parts = queueMessage.Split(':', StringSplitOptions.TrimEntries);
            if (parts.Length != 3)
            {
                throw new FormatException("Invalid message format. Expected 'Name:Bird:Location'");
            }

            var (name, bird, location) = (parts[0], parts[1], parts[2]);

            var tableClient = _tableServiceClient.GetTableClient(TableName);
            await tableClient.CreateIfNotExistsAsync();

            var entity = new SightingEntity(
                partitionKey: bird,
                rowKey: Guid.NewGuid().ToString("N"))
            {
                Name = name,
                Bird = bird,
                Location = location,
                SeenAtUtc = DateTime.UtcNow
            };

            await tableClient.AddEntityAsync(entity);
            log.LogInformation("Inserted entity: PK={pk}, RK={rk}, Name={name}, Bird={bird}, Location={location}",
                entity.PartitionKey, entity.RowKey, name, bird, location);
        }
    }
    public class SightingEntity : ITableEntity
    {
        public SightingEntity() { }

        public SightingEntity(string partitionKey, string rowKey)
        {
            PartitionKey = partitionKey;
            RowKey = rowKey;


        }
        public string Name { get; set; } = default;

        public string Bird { get; set; } = default;

        public string Location { get; set; } = default;

        public DateTimeOffset SeenAtUtc { get; set; }

        // ITableEntity members

        public string PartitionKey { get; set; } = default;

        public string RowKey { get; set; } = default;

        public DateTimeOffset? Timestamp { get; set; }

        public ETag ETag { get; set; }
    }
}