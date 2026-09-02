# 718 H1_V7 探头参数协议（50ppm）

## 目的

718 上位机通过主机固件读写 50ppm 红外探头的新寄存器，不改变 H1_V4 的快速帧和 17 项全量快照。

| 量程 | 718 虚拟地址 | 探头寄存器 | 含义 | 有效值 |
| --- | --- | --- | --- | --- |
| 50ppm | `0x1065` | `0x0065` | 浓度输出模式 | `0` 原始，`1` 滤波 |
| 50ppm | `0x1066` | `0x0066` | 锁相周期 | `1`～`65535`（建议 `2`～`6`） |

## 读取

上位机请求：

```text
H1|PRB\r\n
```

固件成功应答：

```text
H1|OK|PRB|<filt>|<lock>|<crc>\r\n
```

示例：输出原始浓度，锁相周期为 3。

```text
H1|OK|PRB|0|3|04C6\r\n
```

固件必须从 50ppm 探头实际读取 `0x0065`、`0x0066` 后应答，不能只返回 718 RAM 缓存。读取失败时返回错误帧，不得用默认值伪装成功。

## 写入

上位机请求：

```text
H1|SET|PRB|<filt>|<lock>\r\n
```

- `filt`：`0` 或 `1`。
- `lock`：`1`～`65535`（uint16，建议 `2`～`6`；`1` 允许使用，需探头支持）。

固件成功应答：

```text
H1|ACK|PRB|<filt>|<lock>|<crc>\r\n
```

示例：50ppm 探头输出原始浓度，锁相周期设为 5。

```text
H1|SET|PRB|0|5\r\n
H1|ACK|PRB|0|5|04FD\r\n
```

## 错误应答

```text
H1|OK|PRB|ERR|TIMEOUT|<crc>\r\n
H1|OK|PRB|ERR|READ|<crc>\r\n
H1|OK|PRB|ERR|VERIFY|<crc>\r\n
H1|ACK|PRB|ERR|ARG|<crc>\r\n
H1|ACK|PRB|ERR|TIMEOUT|<crc>\r\n
H1|ACK|PRB|ERR|WRITE|<crc>\r\n
H1|ACK|PRB|ERR|READ|<crc>\r\n
H1|ACK|PRB|ERR|VERIFY|<crc>\r\n
```

- `ARG`：输出模式或锁相周期越界。
- `TIMEOUT`：探头无应答。
- `WRITE`：任一 Modbus 写寄存器操作失败。
- `READ`：任一 Modbus 读寄存器操作失败或返回非法值。
- `VERIFY`：写后回读与请求值不一致。

## 固件处理要求

1. 收到 `H1|SET|PRB` 后先校验全部参数，参数非法时不能访问探头。
2. 对 50ppm 探头的 Modbus 从站依次写 `0x0065` 和 `0x0066`，随后回读两个寄存器。
3. 仅当回读值与请求完全一致时返回成功 ACK；否则返回 `VERIFY`。
4. 探头参数由探头自身保存，718 不应把它们混入主机滤波 EEPROM 配置。
5. PRB 处理与周期测量轮询必须共用同一 Modbus 总线互斥锁，避免帧交叉。

## CRC

应答沿用现有 H1 校验：对 CRC 字段之前、包含最后一个 `|` 的全部 ASCII 字节做 16 位无符号累加，结果以 4 位大写十六进制输出。请求帧保持现有行为，不带 CRC。

## 兼容性

- 版本标识：`H1_V7`。
- 旧固件不识别 `H1|PRB` 时，上位机仅将探头参数区标为“固件不支持”；原有测量、全量快照、状态和主机参数功能不受影响。
- `H1|RD|C`、`H1|RD|F`、`H1|RD|P`、`H1|ST`、`H1|PR` 的字段和长度保持不变。
