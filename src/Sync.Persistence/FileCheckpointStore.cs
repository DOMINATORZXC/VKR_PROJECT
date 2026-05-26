using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Shared.Contracts;

namespace Sync.Persistence
{
    public sealed class FileCheckpointStore : ISyncCheckpointStore
    {
        private readonly string _filePath;

        public FileCheckpointStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("Checkpoint file path is required.", nameof(filePath));
            }

            _filePath = filePath;
        }

        public DateTime GetLastUpdatedAtUtc()
        {
            if (!File.Exists(_filePath))
            {
                return DateTime.UtcNow.AddYears(-1);
            }

            var json = File.ReadAllText(_filePath, Encoding.UTF8);
            var checkpoint = JsonSerializer.Deserialize<SyncCheckpoint>(json);
            return checkpoint?.LastUpdatedAtUtc ?? DateTime.UtcNow.AddYears(-1);
        }

        public void SaveLastUpdatedAtUtc(DateTime value)
        {
            var json = JsonSerializer.Serialize(new SyncCheckpoint { LastUpdatedAtUtc = value });
            File.WriteAllText(_filePath, json, Encoding.UTF8);
            Console.WriteLine("[INFO] Checkpoint saved: " + value.ToString("O"));
        }
    }
}
