# Workflow Diagram

```mermaid
flowchart TD
  SafetyStage["SafetyStage (Start)"];
  MotorsAgent_df6ef3ab9d64492c8ccabbc6859637e6["MotorsAgent_df6ef3ab9d64492c8ccabbc6859637e6"];
  OutputMessages["OutputMessages"];
  SafetyStage --> MotorsAgent_df6ef3ab9d64492c8ccabbc6859637e6;
  MotorsAgent_df6ef3ab9d64492c8ccabbc6859637e6 --> OutputMessages;
```
