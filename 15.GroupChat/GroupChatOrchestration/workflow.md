# Workflow Diagram

```mermaid
flowchart TD
  GroupChatHost["GroupChatHost (Start)"];
  MotorsAgent_a7bb8b6702594bcbb87dadcf5bd2b531["MotorsAgent_a7bb8b6702594bcbb87dadcf5bd2b531"];
  NavigatorAgent_ceb835ebb07e417aaef9b28f07a64494["NavigatorAgent_ceb835ebb07e417aaef9b28f07a64494"];
  GroupChatHost --> MotorsAgent_a7bb8b6702594bcbb87dadcf5bd2b531;
  GroupChatHost --> NavigatorAgent_ceb835ebb07e417aaef9b28f07a64494;
  MotorsAgent_a7bb8b6702594bcbb87dadcf5bd2b531 --> GroupChatHost;
  NavigatorAgent_ceb835ebb07e417aaef9b28f07a64494 --> GroupChatHost;
```
