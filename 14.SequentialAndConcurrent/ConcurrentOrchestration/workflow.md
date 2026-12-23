# Workflow Diagram

```mermaid
flowchart TD
  Start["Start (Start)"];
  MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5["MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5"];
  EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b["EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b"];
  Batcher_MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5["Batcher/MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5"];
  Batcher_EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b["Batcher/EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b"];
  ConcurrentEnd["ConcurrentEnd"];

  fan_in_ConcurrentEnd_1AA48D93((fan-in))
  Batcher_EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b --> fan_in_ConcurrentEnd_1AA48D93;
  Batcher_MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5 --> fan_in_ConcurrentEnd_1AA48D93;
  fan_in_ConcurrentEnd_1AA48D93 --> ConcurrentEnd;
  Start --> MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5;
  Start --> EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b;
  MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5 --> Batcher_MaintenanceAgent_06377fa8afb244f38c2a28b9de44cab5;
  EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b --> Batcher_EnvironmentAgent_8405a541d1cc48ab82ed349f7358294b;
```
