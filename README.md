# Microsoft Agent Framework in .NET

Code samples for the book:

**Microsoft Agent Framework in .NET: Build production-grade AI agents and multi-agent systems in C#**

[📘 Get the book on Leanpub for $15 until 31 December 2026](https://leanpub.com/agentframework/c/maf-launch-sale)
📘 Coming soon to Packt!
[⭐ Star this repository](https://github.com/dcostea/AgentFrameworkBook)

## Book status

> **Want to support the project?** Buy the book to receive the complete and
> continuously updated edition. If these samples are useful, please give this
> repository a ⭐.

All code changes, new examples, and notes for upcoming chapters are published
here. To receive repository notifications, use GitHub’s **Watch** control in
the upper-right corner.

Follow me on [LinkedIn](https://www.linkedin.com/in/danielcostea/) for
announcements and behind-the-scenes updates.

## Current chapters

- Chapter 1 — From conventional code to agents
- Chapter 2 — Building your first agent step by step
- Chapter 3 — Building chat clients for model providers
- Chapter 4 — Building responses and self-hosted clients
- Chapter 5 — Crafting agents from scratch
- Chapter 6 — Equipping agents with tools
- Chapter 7 — Adding agent memory with context and chat message history
- Chapter 8 — Standardizing tools using MCP (Model Context Protocol)
- Chapter 9 — Building enterprise-ready agents with ChatClient middleware
- Chapter 10 — Building enterprise-ready agents with Agent middleware
- Chapter 11 — Preparing reliable agents with observability and evaluation
- Chapter 12 — Building retrieval-augmented generation (RAG) agents
- Chapter 13 — Orchestrating agents dynamically using AI skills
- Chapter 14 — Orchestrating agents using sequential and concurrent patterns
- Chapter 15 — Iterative reasoning using the group chat pattern
- Chapter 16 — Conditional routing using the handoff pattern

## Run the samples

Install the .NET 11 SDK and open [AgentFrameworkBook.slnx](AgentFrameworkBook.slnx), or run a project from the repository root. Most OpenAI samples share the same user secrets. Set them once through the first sample:

### Configure user secrets

Option 1: **In Visual Studio:** In Solution Explorer, right-click the **FirstAgent** project and select **Manage User Secrets**. Add or update these entries in the `secrets.json` file that opens, replace the placeholders with your values, and save the file:

```json
{
  "OpenAI:ApiKey": "<api-key>",
  "OpenAI:ModelId": "<chat-model-id>"
}
```

Option 2: **From the command line:** Run these commands from the repository root to set the same secrets and run the sample:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "<api-key>" --project .\02.FirstSamples\FirstAgent
dotnet user-secrets set "OpenAI:ModelId" "<chat-model-id>" --project .\02.FirstSamples\FirstAgent
dotnet run --project .\02.FirstSamples\FirstAgent
```

- **Vector memory (Chapter 7):** Set `OpenAI:EmbeddingModelId` to `text-embedding-3-small` using the same user-secrets setup. `AgentWithInMemoryVectorStoreProvider` searches messages across sessions for the same user. `AgentWithVectorStoreChatHistoryProvider` searches complete turns within one session. Both use 1,536-dimensional embeddings and in-memory storage.
- **MCP (Chapter 8):** The stdio client starts its own server. For the HTTP client, start `dotnet run --project .\08.MCP\MCPServerWithHttp --launch-profile http` in a separate terminal first.
- **RAG (Chapter 12):** The in-memory samples need no database. For the vector, chunking, and hybrid samples, set `OpenAI:EmbeddingModelId` the same way as `OpenAI:ModelId`, using an embedding model ID. The [optional PostgreSQL exercises](12.RagAgents/POSTGRESS.md) have separate setup steps.

## Bonus chapters (with a future edition)

- CodeAct agents with local Python and Hyperlight
- Building custom orchestration using workflows
- Orchestrating agents with Magentic

## About Robby

The book follows **Robby**, a robot car, as it evolves from a simple chatbot
into an advanced multi-agent system.

Robby’s journey continues—chapter by chapter and commit by commit.
