using Microsoft.AspNetCore.SignalR;

namespace SilverMoon.WebAPI.Live;

/// <summary>Every open window connects here and only listens; changes are made through the API.</summary>
public class LiveHub : Hub
{
    public const string Path = "/live";
    public const string ChangedEvent = "changed";
    public const string RatesEvent = "rates";
}
