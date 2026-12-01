# Workflow Diagram

```mermaid
flowchart TD
  HandoffStart["HandoffStart (Start)"];
  EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14["EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14"];
  FireDetectorAgent_26c07a9e20064717a251365217aa2380["FireDetectorAgent_26c07a9e20064717a251365217aa2380"];
  RainDetectorAgent_1bc1a1e83eec40c08a0b6098b563f993["RainDetectorAgent_1bc1a1e83eec40c08a0b6098b563f993"];
  MotorsAgent_1369a9d907264ef198fa03782b227b2a["MotorsAgent_1369a9d907264ef198fa03782b227b2a"];
  HandoffEnd["HandoffEnd"];
  EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14 --> FireDetectorAgent_26c07a9e20064717a251365217aa2380;
  EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14 --> RainDetectorAgent_1bc1a1e83eec40c08a0b6098b563f993;
  EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14 --> MotorsAgent_1369a9d907264ef198fa03782b227b2a;
  EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14 --> HandoffEnd;
  FireDetectorAgent_26c07a9e20064717a251365217aa2380 --> MotorsAgent_1369a9d907264ef198fa03782b227b2a;
  FireDetectorAgent_26c07a9e20064717a251365217aa2380 --> HandoffEnd;
  RainDetectorAgent_1bc1a1e83eec40c08a0b6098b563f993 --> MotorsAgent_1369a9d907264ef198fa03782b227b2a;
  RainDetectorAgent_1bc1a1e83eec40c08a0b6098b563f993 --> HandoffEnd;
  MotorsAgent_1369a9d907264ef198fa03782b227b2a --> HandoffEnd;
  HandoffStart --> EnvironmentAgent_c0ebebcbbe8241889c14b3854fe88d14;
```
