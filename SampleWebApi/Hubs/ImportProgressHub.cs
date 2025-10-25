using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace SampleWebApi.Hubs
{
    public class ImportProgressHub : Hub
    {
        // This hub will be used to send progress updates to clients
        // No methods needed here as we'll be sending messages from the server to clients
    }
}