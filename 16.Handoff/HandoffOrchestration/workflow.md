# Workflow Diagram

```mermaid
flowchart TD
  HandoffStart["HandoffStart (Start)"];
  EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c["EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c"];
  FireDetectorAgent_fd238fa29c724770a09a34c5e3ba4f97["FireDetectorAgent_fd238fa29c724770a09a34c5e3ba4f97"];
  RainDetectorAgent_83c090ac529448d8901fbc405ca9db6b["RainDetectorAgent_83c090ac529448d8901fbc405ca9db6b"];
  MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812["MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812"];
  HandoffEnd["HandoffEnd"];
  EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c --> FireDetectorAgent_fd238fa29c724770a09a34c5e3ba4f97;
  EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c --> RainDetectorAgent_83c090ac529448d8901fbc405ca9db6b;
  EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c --> MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812;
  EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c --> HandoffEnd;
  FireDetectorAgent_fd238fa29c724770a09a34c5e3ba4f97 --> MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812;
  FireDetectorAgent_fd238fa29c724770a09a34c5e3ba4f97 --> HandoffEnd;
  RainDetectorAgent_83c090ac529448d8901fbc405ca9db6b --> MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812;
  RainDetectorAgent_83c090ac529448d8901fbc405ca9db6b --> HandoffEnd;
  MotorsAgent_e8ceb1a18eff46339d676d6f13cb6812 --> HandoffEnd;
  HandoffStart --> EnvironmentAgent_6b1fa31ad8d242a2bad2bf758d03c01c;
```
