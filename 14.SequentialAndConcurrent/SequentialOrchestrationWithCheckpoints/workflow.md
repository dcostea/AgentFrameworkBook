# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_22c8abeb697340608dffb85c52dea5c0["EnvironmentAgent_22c8abeb697340608dffb85c52dea5c0 (Start)"];
  SafetyAgent_758b45d958f84cd9a15f5ac2f6f4de3c["SafetyAgent_758b45d958f84cd9a15f5ac2f6f4de3c"];
  MotorsAgent_5966415e0cf34b5eab518401d674c716["MotorsAgent_5966415e0cf34b5eab518401d674c716"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_22c8abeb697340608dffb85c52dea5c0 --> SafetyAgent_758b45d958f84cd9a15f5ac2f6f4de3c;
  SafetyAgent_758b45d958f84cd9a15f5ac2f6f4de3c --> MotorsAgent_5966415e0cf34b5eab518401d674c716;
  MotorsAgent_5966415e0cf34b5eab518401d674c716 --> OutputMessages;
```
