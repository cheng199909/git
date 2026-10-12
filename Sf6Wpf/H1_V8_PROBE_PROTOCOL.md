# 718 H1_V8 探头参数协议（在 H1_V7 上扩展 Conc_model / BIAS / FLOOR）

## 相对 V7 的变更

在 `H1|PRB` 读写中增加第三字段：**浓度模型 `006A`**。

另增：

| 命令 | 含义 |
| --- | --- |
| `H1\|BIAS` / `SET\|BIAS` | 探头零偏 d（`0075`，ppm×100 有符号） |
| `H1\|T0` / `SET\|T0` | 基准校准温度（`0074`，℃×100，默认 **2500=25℃**） |
| `H1\|FLOOR` / `SET\|FLOOR` | 显示门限（ppm×100）；低于此值屏幕/峰值/报警/Host 上报均按 0，默认 **20=0.2ppm** |

| 字段 | 探头/设备 | 含义 | 值 |
| --- | --- | --- | --- |
| filt | `0x0065` | 浓度输出 | `0` 原始，`1` 滤波 |
| lock | `0x0066` | 锁相周期 | `1`～`65535`（建议 `2`～`6`） |
| model | `0x006A` + EEPROM | 浓度公式 | `0` Invert（满量程 `0054`），`1` Poly（满量程 `0073`） |

## 读取

```text
H1|PRB\r\n
H1|OK|PRB|<filt>|<lock>|<model>|<crc>\r\n
```

```text
H1|BIAS\r\n
H1|OK|BIAS|<d_x100>|<crc>\r\n
```

```text
H1|T0\r\n
H1|OK|T0|<t0_x100>|<crc>\r\n
```

```text
H1|FLOOR\r\n
H1|OK|FLOOR|<floor_x100>|<crc>\r\n
```

示例：原始、锁相 3、反演模型；T0=25℃；d=-0.15ppm；门限 0.2ppm。

```text
H1|OK|PRB|0|3|0|xxxx\r\n
H1|OK|T0|2500|xxxx\r\n
H1|OK|BIAS|-15|xxxx\r\n
H1|OK|FLOOR|20|xxxx\r\n
```

旧上位机若只解析 PRB 前两字段，仍可工作（忽略 model）。

## 写入

三参数（推荐）：

```text
H1|SET|PRB|<filt>|<lock>|<model>\r\n
H1|ACK|PRB|<filt>|<lock>|<model>|<crc>\r\n
```

两参数（兼容 V7）：只改 `0065/0066`，不改模型。

```text
H1|SET|PRB|<filt>|<lock>\r\n
```

零偏 d / 显示门限：

```text
H1|SET|BIAS|<d_x100>\r\n
H1|ACK|BIAS|<d_x100>|<crc>\r\n

H1|SET|T0|<t0_x100>\r\n
H1|ACK|T0|<t0_x100>|<crc>\r\n

H1|SET|FLOOR|<floor_x100>\r\n
H1|ACK|FLOOR|<floor_x100>|<crc>\r\n
```

固件写 `model` 时：更新 EEPROM Conc_model、同步探头 `006A`，并按模型刷新 span 缓存（`0054` 或 `0073`）。  
`FLOOR` 写入 EEPROM `0xB8`（大端 uint16，ppm×100）。

## Host 零点命令

`H1` 命令 `ZERO` 对应设备 **零偏校准（读 0076）**，不写传统 `0047`。传统零点仅设备密码 7118 后台。

## 显示门限行为

浓度（ppm）经背景气处理后：若 `< floor`，则 `con_res=0`。因此：

- 主界面显示为 0  
- 峰值不抬升  
- 报警（读 `cur_mval_share`）不触发  
- Host `ConcDisp` / `Peak` / `UP` 上报为 0  

## 兼容性

- 标识：在 V7 基础上称 **H1_V8**（帧头仍为 `H1|…|PRB|` / `BIAS` / `FLOOR`）。
- 旧固件无第三字段时，上位机先尝试三参数，失败再回退两参数。
