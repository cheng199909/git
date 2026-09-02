# H1_V8 更新说明（P0+P1）

**日期：** 2026-09-02  
**范围：** 718 固件 `lora_host_link` + 上位机 `DeviceHostClient` / `Host718View`

## 变更摘要

1. **订阅制**：连接后 `HELLO` → `SUB`，设备按周期推送 `H1|STREAM`（默认 250ms）
2. **默认不传 1000ppm**：`off:ir1k`；全量 `RD|F` 的 v13~v16 未订阅时为 0
3. **1000ppm 可选**：`on:ir1k.conc,ir1k.temp|on:ir1k.snap` 或上位机量程 1000ppm 时自动订阅
4. **停止全量轮询**：718 页改为 STREAM 刷新 + 每 5s 快读补充 peak/bat/warn
5. **兼容旧固件**：HELLO 失败时回退 `H1|RD|C` 快读

## 固件

- `lora_host_link.c` / `.h`：HELLO、SUB、STREAM、HostUpTick 分支
- 需重新编译烧录 PJ718 固件后 STREAM 才生效

## 上位机

- 连接后自动 `TryStartV8Session`
- 主循环 200ms `DrainUplink` 收 STREAM
- 「主动上报」勾选改为控制 SUB 开/关（V8）或 legacy UP（旧固件）

## 验证步骤

1. 烧录新固件，PC 接 A39 口连接 718 页
2. 日志应出现：`H1_V8 订阅 stream@500ms`
3. 原始帧应见周期性 `H1|STREAM|...`
4. 默认仪表盘：浓度、原始、50ppm 温度、TEC 温度实时更新
5. ir2 通道无数据（除非点 1000ppm 量程且订阅 ir1k）

## 文档

详见 [H1_V8_SUBSCRIPTION_PROTOCOL.md](./H1_V8_SUBSCRIPTION_PROTOCOL.md)
