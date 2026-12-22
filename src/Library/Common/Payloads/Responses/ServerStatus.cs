namespace GameHost.Games.Lib.Common.Payloads.Responses;

public enum ServerStatus
{
    Failed = -1,
    Unknown = 0,
    Stopped = 1,
    Started = 2,
    Activating = 3,
    Deactivating = 4,
}
