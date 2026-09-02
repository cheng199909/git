# UPDATE：TEC 两位小数 + 后台页显示浓度

**日期**：2026-09-02  
**协议**：H1_V7（temp 缩放变更）

## 变更

### 1. TEC 温度两位小数

| 位置 | 旧 | 新 |
|------|----|----|
| 固件 `TempRawGet` | `×10` | `×100` |
| 上位机 `temp.Scale` | `10` | `100` |

**须固件与上位机同时升级**，否则温度会差 10 倍。

### 2. 后台页仍上报显示浓度

`ConcDispGet` 改为直接调用 `get_auto_gas_reading(RT_FALSE, get_unit())`（与主界面一致），并回写 `set_cur_mval_share`；失败时再回退到共享字符串。

进入设置/后台页后，上位机「显示浓度」可持续更新（测量开启且 IR 正常时）。

## 产物

`DebugInFlash/update.bin`：2985646 字节，CRC16 `6EA6`（`build_update.ps1`）。

**须固件与上位机同时升级**，否则 TEC 会差 10 倍。
