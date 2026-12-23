# Workflow Diagram

```mermaid
flowchart TD
  GroupChatHost["GroupChatHost (Start)"];
  EnvironmentAgent_95c8437014ed43849d41adbcbe04857e["EnvironmentAgent_95c8437014ed43849d41adbcbe04857e"];
  MaintenanceAgent_065c3c52c7884de38099f60f3c2407c5["MaintenanceAgent_065c3c52c7884de38099f60f3c2407c5"];
  SafetyAgent_21493c8c459c44e394ff387d7de5e473["SafetyAgent_21493c8c459c44e394ff387d7de5e473"];
  GroupChatHost --> EnvironmentAgent_95c8437014ed43849d41adbcbe04857e;
  GroupChatHost --> MaintenanceAgent_065c3c52c7884de38099f60f3c2407c5;
  GroupChatHost --> SafetyAgent_21493c8c459c44e394ff387d7de5e473;
  EnvironmentAgent_95c8437014ed43849d41adbcbe04857e --> GroupChatHost;
  MaintenanceAgent_065c3c52c7884de38099f60f3c2407c5 --> GroupChatHost;
  SafetyAgent_21493c8c459c44e394ff387d7de5e473 --> GroupChatHost;
```
