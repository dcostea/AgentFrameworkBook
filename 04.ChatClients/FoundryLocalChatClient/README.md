# Foundry Local chat client

This sample sends the same prompt through the OpenAI SDK and `IChatClient` to a model served by Foundry Local. It needs the .NET 11 SDK and the Foundry Local CLI, but no OpenAI key or Azure subscription.

## Start the server and load a model

These commands use the `server` command group in CLI version 0.13.0. Older releases use `service`; check `foundry --help`.

```powershell
foundry server start --port 5273
foundry server status
foundry cache list
```

If no suitable chat model is cached, use `foundry model list` to choose one compatible with your hardware, then download it with `foundry model download "<model-id>"`. Load the model:

```powershell
foundry model load "<model-id>"
```

## Run the sample

In [`Program.cs`](Program.cs), set `model` to the full ID of the loaded model. The sample's `endpoint` already uses `http://127.0.0.1:5273/v1/`. If the server is running on a different port, use the address reported by `foundry server status` and keep the `/v1/` suffix. Neither setting comes from user secrets.

From the repository root:

```powershell
dotnet run --project .\04.ChatClients\FoundryLocalChatClient
```

If the connection is refused, check `foundry server status`. If the model isn't found, check the full ID and make sure the model is loaded.
