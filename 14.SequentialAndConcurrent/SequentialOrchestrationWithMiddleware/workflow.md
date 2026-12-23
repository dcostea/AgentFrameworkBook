# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_d82ef9e2afcb464192837f791c257cac["EnvironmentAgent_d82ef9e2afcb464192837f791c257cac (Start)"];
  SafetyAgent_489f61ad1975454da8f06dd1236cc243["SafetyAgent_489f61ad1975454da8f06dd1236cc243"];
  MotorsAgent_72636ca2d2474a8ebff77164b25c696a["MotorsAgent_72636ca2d2474a8ebff77164b25c696a"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_d82ef9e2afcb464192837f791c257cac --> SafetyAgent_489f61ad1975454da8f06dd1236cc243;
  SafetyAgent_489f61ad1975454da8f06dd1236cc243 --> MotorsAgent_72636ca2d2474a8ebff77164b25c696a;
  MotorsAgent_72636ca2d2474a8ebff77164b25c696a --> OutputMessages;
```
