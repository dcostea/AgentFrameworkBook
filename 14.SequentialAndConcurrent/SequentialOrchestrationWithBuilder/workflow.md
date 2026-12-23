# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_025b3304e59d475385e4c00ba5049365["EnvironmentAgent_025b3304e59d475385e4c00ba5049365 (Start)"];
  SafetyAgent_49a7d3dcdd194de7b2185a6d48ac8f87["SafetyAgent_49a7d3dcdd194de7b2185a6d48ac8f87"];
  MotorsAgent_0c3f9076f92a49b7be9d21dde71a8f5c["MotorsAgent_0c3f9076f92a49b7be9d21dde71a8f5c"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_025b3304e59d475385e4c00ba5049365 --> SafetyAgent_49a7d3dcdd194de7b2185a6d48ac8f87;
  SafetyAgent_49a7d3dcdd194de7b2185a6d48ac8f87 --> MotorsAgent_0c3f9076f92a49b7be9d21dde71a8f5c;
  MotorsAgent_0c3f9076f92a49b7be9d21dde71a8f5c --> OutputMessages;
```
