using System.Text.Json;
using GameHost.Games.Lib.Common.Extensions;
using LunaticPanel.Core.Abstraction.Extensions;

namespace GameHost.Games.Lib.Common.Extensions;

public static class PayloadBuilderExt
{

    public static Task PrintAsync(this object payload, CancellationToken ct = default)
    {
        string json = "";
        if (payload.GetType() == typeof(string))
            json = payload.ToString()!;
        else
            json = JsonSerializer.Serialize(payload, JsonCommonExt.Options);
        string payloadString = $"<<<PAYLOAD_BEGIN>>>\n{json}\n<<<PAYLOAD_END>>>";
        Console.Out.WriteLine(payloadString);
        return Task.CompletedTask;
    }


}
