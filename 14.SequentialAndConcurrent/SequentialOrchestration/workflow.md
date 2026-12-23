# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_5df8947bcb994ac185a528abfa85c5af["EnvironmentAgent_5df8947bcb994ac185a528abfa85c5af (Start)"];
  SafetyAgent_115210a518344336a517742a3743b505["SafetyAgent_115210a518344336a517742a3743b505"];
  MotorsAgent_3a4d4defe33049d4959cdc9253521371["MotorsAgent_3a4d4defe33049d4959cdc9253521371"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_5df8947bcb994ac185a528abfa85c5af --> SafetyAgent_115210a518344336a517742a3743b505;
  SafetyAgent_115210a518344336a517742a3743b505 --> MotorsAgent_3a4d4defe33049d4959cdc9253521371;
  MotorsAgent_3a4d4defe33049d4959cdc9253521371 --> OutputMessages;
```
