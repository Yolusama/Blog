---
name: blog-mq-architecture
description: 在本仓库新增、修改或排查 MQ 消息接口时使用。提供 Controller/Action 入口抽象、消息信封契约、路由命名、消费管线与可靠性边界，并附文章审核链路的实例解析。
---

# Skill：Blog.MQ 消息接口开发

> 本技能是 `Docs/architecture.md` 的操作化摘要。回答"怎么改"用本文件，回答"为什么这样设计"看架构文档。

## 何时使用

- 需要新增一个可被消息触发的业务动作；
- 需要调整路由、队列、交换机或消息载荷；
- 需要排查消息未消费、重复消费、重试或审计缺失；
- 需要修改消费管线、参数绑定或结果出口。

## 心智模型

把消息队列当成**没有 HTTP 的 API 运行时**：

| API 概念 | 本仓库对应 |
| --- | --- |
| 地址 | RoutingKey `分组.动作` |
| 控制器 / 方法 | `[MQController]` / `[MQAction]` |
| 请求体 | 信封：元数据 + 标量载荷 + 对象载荷 |
| 中间件 | 消费管线（绑定、重试、审计） |
| 访问日志 | 审计记录 |

三条不变量：

1. **入口是薄的**：Controller 只转接，不做业务判断；
2. **用例是厚的**：业务状态变更全部落在 Service；
3. **运行时是横的**：发现、路由、重试、回执与业务无关。

## 抽象规则

### 命名

```
交换机 = 应用名（配置 ClientProvideName）
队列   = 分组（默认类名去掉 Controller 后缀，或 QueueName 特性）
地址   = 分组.动作（默认方法名，或 MQAction.Route）
```

- 同一分组的多个动作共享一个队列，用不同地址绑定到同一交换机；
- 地址是生产者与消费者的契约，**不要随意改名**，否则生产端静默失联。

### 参数

方法签名即参数契约：

- 标量（基元、枚举、`string`、`decimal`、日期时间）← 标量载荷，按参数名取；
- 对象 ← 对象载荷，按整个对象反序列化。

因此：**参数名就是字段名**；新增参数属于契约变更，需同步生产端。

### 结果

动作可返回 `void`、`Task` 或 `Task<T>`，运行时统一等待完成；**返回值不回传生产者**，一次调用的产物应落在业务库或审计中。

### 可靠性

| 情形 | 行为 |
| --- | --- |
| 成功 | 确认消息 |
| 失败且未达上限 | 计数 +1 重投，原消息确认 |
| 达到上限 | 拒绝且不重入队，异常入审计 |
| 重投失败 | 放回队列 |

计数随消息头传递；只有最终执行写审计，中间重试不留痕。

## 实例解析：文章审核链路

一条 `Article.Audit` 消息的完整路径：

```mermaid
sequenceDiagram
    participant P as 生产者
    participant X as 交换机 Blog
    participant Q as 队列 Article
    participant R as 运行时
    participant C as ArticleController
    participant S as ArticleService
    participant DB as Article 表

    P->>X: routingKey=Article.Audit, query.articleId
    X->>Q: Direct 路由
    Q->>R: 送达
    R->>C: 构造并调用 Audit(articleId)
    C->>S: 转接
    S->>DB: 事务更新发布状态
    R->>R: 写审计 MQActionAuditLog
```

生产者载荷（信封形态）：

```json
{
  "produceTime": "2026-12-10T20:00:00+08:00",
  "remoteIPAddr": "127.0.0.1",
  "query": { "articleId": "a-1001" },
  "body": {}
}
```

解析要点：

- 地址 `Article.Audit` 由分组 `Article` 与动作 `Audit` 拼成，生产者无需知道队列名；
- `articleId` 是标量，运行时从 `query` 取值并绑定到同名参数；
- 控制器只做一层转接，真正的状态机（审核中 → 已发布）在用例层完成；
- 无论成功失败，最终都会经过结果出口写一条审计，携带地址、耗时与异常。

## 新增一个消息接口

1. 在入口层新增 Controller，继承控制器基类并标注 `[MQController]`；
2. 新增 `[MQAction]` 方法，用签名描述参数，方法体只调用用例；
3. 在用例层实现业务并注入依赖，接口与实现注册到组合根；
4. 如需跳过审计，在类或方法上标注 `[MQNoAuditLog]`；
5. 与生产端确认地址与载荷，然后构建验证。

骨架（占位符按业务替换）：

```csharp
[MQController]
public class XxxController(IXxxService xxxService) : MQControllerBase
{
    [MQAction]
    public async Task DoSomething(string id)
        => await xxxService.DoSomething(id);
}
```

## 边界与注意事项

- **入口发现范围**：运行时只扫描宿主程序集；把 Controller 拆到独立程序集会消费不到，需调整发现策略。
- **作用域**：运行时是单例，用例通常是 Scoped；按消息创建独立作用域，避免作用域校验失败。
- **表结构**：ORM 未开启自动同步，新增或修改实体必须配套迁移脚本。
- **载荷结构**：对象参数按整个对象载荷反序列化，多对象参数需约定载荷布局，避免"看起来传了、实际是默认值"。
- **重试观测**：审计中的重试次数当前未回填，排查重复消费时以消息头计数为准。
- **宿主形态**：项目引用 Web SDK 但以 Worker 运行，不要假设存在 HTTP 管道或 Swagger 端点。

## 验证

```powershell
dotnet build Blog.MQ.sln
dotnet test Blog.MQ.UnitTest\Blog.MQ.UnitTest.csproj
```

单元测试覆盖纯函数层：路由推导、参数绑定、重试策略、信封契约与通用扩展。改动这些规则时必须同步补一条用例（`Blog.MQ.UnitTest/Core`、`Model`、`Functional`）。

调度器行为（拓扑声明、ACK/NACK、重试、审计落库）需要可用的 RabbitMQ 与 MySQL；本地可用 `MQTest` 作为生产者模拟器投递一条消息。
