# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_acca11b363bd4224963119f5efa7abd7["EnvironmentAgent_acca11b363bd4224963119f5efa7abd7 (Start)"];
  SafetyAgent_62741e0350c944488a570227684ab074["SafetyAgent_62741e0350c944488a570227684ab074"];
  MotorsAgent_0fecad7700564ab7a4a8da7c295afc2a["MotorsAgent_0fecad7700564ab7a4a8da7c295afc2a"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_acca11b363bd4224963119f5efa7abd7 --> SafetyAgent_62741e0350c944488a570227684ab074;
  SafetyAgent_62741e0350c944488a570227684ab074 --> MotorsAgent_0fecad7700564ab7a4a8da7c295afc2a;
  MotorsAgent_0fecad7700564ab7a4a8da7c295afc2a --> OutputMessages;
```
