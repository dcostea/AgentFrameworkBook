# Workflow Diagram

```mermaid
flowchart TD
  EnvironmentAgent_6cf5b8c0152e4dbf82525da222498fda["EnvironmentAgent_6cf5b8c0152e4dbf82525da222498fda (Start)"];
  NavigatorAgent_17846c83166b47a381c8a714546753db["NavigatorAgent_17846c83166b47a381c8a714546753db"];
  MotorsAgent_96318c7eb5d3479190543c3baf84de41["MotorsAgent_96318c7eb5d3479190543c3baf84de41"];
  OutputMessages["OutputMessages"];
  EnvironmentAgent_6cf5b8c0152e4dbf82525da222498fda --> NavigatorAgent_17846c83166b47a381c8a714546753db;
  NavigatorAgent_17846c83166b47a381c8a714546753db --> MotorsAgent_96318c7eb5d3479190543c3baf84de41;
  MotorsAgent_96318c7eb5d3479190543c3baf84de41 --> OutputMessages;
```
