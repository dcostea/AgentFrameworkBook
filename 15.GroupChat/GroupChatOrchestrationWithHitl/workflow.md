# Workflow Diagram

```mermaid
flowchart TD
  GroupChatHost["GroupChatHost (Start)"];
  MotorsAgent_d4ca7aa893fb4ada831dde115311d324["MotorsAgent_d4ca7aa893fb4ada831dde115311d324"];
  NavigatorAgent_52a360eb02a7454989b50401cb749d29["NavigatorAgent_52a360eb02a7454989b50401cb749d29"];
  HumanAgent_f2a089feeb56443280496b1be3f6f4f0["HumanAgent_f2a089feeb56443280496b1be3f6f4f0"];
  GroupChatHost --> MotorsAgent_d4ca7aa893fb4ada831dde115311d324;
  GroupChatHost --> NavigatorAgent_52a360eb02a7454989b50401cb749d29;
  GroupChatHost --> HumanAgent_f2a089feeb56443280496b1be3f6f4f0;
  MotorsAgent_d4ca7aa893fb4ada831dde115311d324 --> GroupChatHost;
  NavigatorAgent_52a360eb02a7454989b50401cb749d29 --> GroupChatHost;
  HumanAgent_f2a089feeb56443280496b1be3f6f4f0 --> GroupChatHost;
```
