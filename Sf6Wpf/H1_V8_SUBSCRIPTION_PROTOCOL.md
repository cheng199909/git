# 718 H1_V8 订阅协议（P0+P1）

## 概述

H1_V8 在 H1_V7 之上增加 **HELLO / SUB / STREAM**，用订阅制替代默认全量轮询。

- **默认**：250ms 推送 4 路测量（显示浓度、原始浓度、50ppm 红外温度、TEC 温度）
- **1000ppm（ir1k）**：可选订阅，默认 `off:ir1k`
- **全量快照 v13~v16**：未订阅 `ir1k.snap` 时为 0

## 连接流程

```text
PC → H1|HELLO\r\n
DEV → H1|OK|HELLO|8|caps=SUB,STREAM,EVENT,BOOT,ir50,ir1k|ir1k_hw=0|1|<CRC>\r\n

PC → H1|SUB|stream@250:conc.disp,conc.raw,ir.temp,temp.tec|off:ir1k\r\n
DEV → H1|ACK|SUB|<meas>|<sel_ppm>|<CRC>\r\n

DEV → H1|STREAM|<disp>|<raw>|<irT>|<tecT>|[ir1kC|ir1kT]|CRC\r\n   （周期推送）
```

## HELLO

| 字段 | 说明 |
|------|------|
| caps | 固件能力，逗号分隔 |
| ir1k_hw | 1000ppm 探头是否在线 |

## SUB

| 请求 | 说明 |
|------|------|
| `H1\|SUB\|DEFAULT` | 默认订阅（250ms 四通道，off ir1k） |
| `H1\|SUB\|stream@\<ms\>:\<ch,...\>\|off:ir1k\|...` | 自定义 |
| `H1\|SUB\|OFF` | 停止 STREAM |

### 通道名

| 通道 | STREAM 字段 | 缩放 |
|------|-------------|------|
| conc.disp | 显示浓度 | ×100 ppm |
| conc.raw | 原始浓度 | ×100 ppm |
| ir.temp | 50ppm 红外模块温度 | ×10 ℃ |
| temp.tec | TEC 温度 | ×10 ℃ |
| ir1k.conc | 1000ppm 浓度（可选） | ×100 |
| ir1k.temp | 1000ppm 红外温度（可选） | ×10 |
| ir1k.snap | 全量 v13~v16 启用 | — |

### 可选 1000ppm 示例

```text
H1|SUB|stream@250:conc.disp,conc.raw,ir.temp,temp.tec|on:ir1k.conc,ir1k.temp|on:ir1k.snap\r\n
```

## STREAM 推送帧

```text
H1|STREAM|<disp>|<raw>|<irT>|<tecT>|<CRC>
H1|STREAM|<disp>|<raw>|<irT>|<tecT>|<ir1kC>|<ir1kT>|<CRC>   # 订阅 ir1k 时
```

上位机映射：`conc` / `raw` / `ir1t` / `temp` / [`ir2c` / `ir2t`]

## 兼容

| 旧命令 | V8 行为 |
|--------|---------|
| H1\|RD\|F | 仍可用；v13~v16 未订 ir1k.snap 时为 0 |
| H1\|UP\|ON | 与 SUB 互斥；有 SUB 时设备停 UP |
| H1\|RD\|C | 上位机兼容模式慢速辅助（peak/bat/warn） |

## CRC

与 H1_V7 相同：CRC 字段之前所有 ASCII 字节 Sum16，4 位大写 HEX。

## 后续（P2+）

- EVENT / BOOT / cfg_rev
- 二进制 STREAM 载荷
