# Foundry Local chat client

This sample follows `03.ChatClients\OpenAIChatClient`: the same Robby prompt
is sent first through the OpenAI SDK and then through
Microsoft.Extensions.AI (MEAI)'s `IChatClient`.
Both requests run against a local model served by Foundry Local, not OpenAI's
cloud service. The two responses can differ because they are separate model calls.

The Foundry Local CLI manages the server, model downloads, and model loading.
The application only sends chat requests. It does not need the
`Microsoft.AI.Foundry.Local` SDK, an Azure subscription, or an OpenAI API key.
The `not-needed` credential is a placeholder required by the OpenAI SDK.

## Requirements

- .NET 11 SDK, matching the neighboring projects.
- Foundry Local CLI. The commands below use the `server` command group from
  version 0.13.0; older releases use `service`. Check `foundry --help`.
- A downloaded chat model compatible with the local runtime and hardware.
  Initial model and execution-provider downloads require internet access.

## Start the local server and load a model

Run these commands from the repository root:

```powershell
foundry server start --port 5273
foundry server status
foundry cache list
```

If no suitable model is cached, use `foundry model list` to choose one, then
download it with `foundry model download "<model-id>"`. Model downloads can
be several gigabytes.

Load the chosen model:

```powershell
foundry model load "<model-id>"
```

Use the full model ID reported by Foundry Local for HTTP requests, rather than
assuming a short CLI alias is also an HTTP model ID.

Port 5273 is explicitly requested above; it is not a universal Foundry Local
default. If a server is already running on another port, use the URL reported
by `foundry server status` instead of restarting that server.

## Configure and run

Store the endpoint and model ID using the same configuration approach as the
other provider samples. These two settings are not secrets, but user-secrets
keeps machine-specific values out of the repository.

```powershell
dotnet user-secrets set "FoundryLocal:Endpoint" "http://127.0.0.1:5273/v1/" --project .\04.ChatClients\FoundryLocalChatClient
dotnet user-secrets set "FoundryLocal:ModelId" "<model-id>" --project .\04.ChatClients\FoundryLocalChatClient
dotnet run --project .\04.ChatClients\FoundryLocalChatClient
```

Replace `<model-id>` with the ID of the model loaded above. The endpoint must
include `/v1/`. Both client calls explicitly use that endpoint.

The console prints the Robby prompt and two labeled responses. The prompt asks
for a JSON array, but the sample does not enforce a JSON schema or validate a
movement plan. It only prints the generated text; it does not move hardware.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Missing `FoundryLocal:ModelId` or `FoundryLocal:Endpoint` | Set both values for this project using the commands above. |
| Connection refused | Check `foundry server status` and confirm that the configured URL matches the running server. |
| Model not found | Check the exact model ID and load the model with the CLI. |
| Daemon exits during execution-provider registration | Read `foundry server logs --lines 50`. This is a local runtime issue that must be resolved before the sample can connect. |
| Output contains prose or an incorrect route | Local model instruction-following varies. Inspect the response rather than treating it as an approved movement plan. |

## References

- [Foundry Local SDK integration](https://learn.microsoft.com/azure/foundry-local/how-to/how-to-integrate-with-inference-sdks)
- [Foundry Local REST API](https://learn.microsoft.com/azure/foundry-local/reference/reference-rest)
