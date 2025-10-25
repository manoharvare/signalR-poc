using Microsoft.AspNetCore.SignalR;
using SampleWebApi.Hubs;
using System;
using System.Threading.Tasks;

namespace SampleWebApi.Services
{
    public class ImportProgressService
    {
        private readonly IHubContext<ImportProgressHub> _hubContext;

        public ImportProgressService(IHubContext<ImportProgressHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task ReportProgressAsync(string stage, int percentComplete = 0, string message = null)
        {
            // Send individual parameters instead of an object to match client expectations
            await _hubContext.Clients.All.SendAsync("ReceiveProgressUpdate", stage, percentComplete, message ?? string.Empty);
        }

        // Predefined stages for consistency
        public static class ImportStages
        {
            public const string Started = "Started";
            public const string Validating = "Validating";
            public const string Validated = "Validated";
            public const string Importing = "Importing";
            public const string Completed = "Completed";
            public const string Failed = "Failed";
        }
    }
}