# UPDATE：量程切换修正 + 上位机浓度轮询修复

**日期**：2026-09-02  
**协议**：H1_V7（无变更）  
**固件产物**：`718app/.../DebugInFlash/update.bin`（2985646 字节，CRC16 `17D4`）

---

## 背景

1. 设备在 50ppm / 1000ppm 间因 **OOR + 45/55 滞回** 反复切换，导致屏显与 H1 浓度跳变。
2. 上位机常规轮询仅用 `H1|RD|F` 全量读，`raw`（原始浓度）不在全量快照中，`CarryFwd` 用旧值填充，造成 **显示浓度与原始浓度长期不一致**。
3. 上位机 `R50`/`R1000` 与设备 `main_page()` 自动量程冲突。

---

## 固件变更

### 1. 量程切换阈值（`IR-SF6.c` → `main_page()`）

| 方向 | 旧逻辑 | 新逻辑 |
|------|--------|--------|
| 50 → 1000 | OOR **或** conc > 55 | **仅** conc > **60** |
| 1000 → 50 | conc < 45 且未 OOR | **仅** conc < **50** |
| 其他 | — | **不切换** |

切换时不再强制改写 `sta_50ppm`；OOR 标志仍由传感器读数自然更新。

### 2. 忽略上位机切量程（`lora_host_link.c`）

`H1|CMD|R50` / `H1|CMD|R1000` 改为空操作（仍应答 ACK）。量程仅由 `main_page()` 自动控制。

---

## 上位机变更

### 1. 合并轮询 `PollChannelsMerged()`

每轮轮询：

1. `H1|RD|F` — 全量 17 项（含 50ppm 红外温度等）
2. `H1|RD|C` — 快读 6 项，**覆盖** raw / conc / peak / temp / bat / warn

涉及文件：

- `Sf6Wpf/Sf6.Core/Services/DeviceHostClient.cs`
- `WindowsFormsApp6/Services/DeviceHostClient.cs`
- `Sf6Wpf/Sf6.Wpf/Views/Host718View.xaml.cs`（`PollAsync` 改用合并读）

### 2. `CarryFwd` 修正

仅对 **全量快照中存在** 的通道（`SnapIndex >= 0`）做前值填充；`raw` 等快读专属字段不再沿用旧值。

### 3. UI

隐藏「50ppm / 1000ppm」量程按钮（设备自治，上位机不参与）。

---

## 烧录与验证

### 固件

```powershell
cd "718app-20260630\PJ718\bsp\imxrt\PJ718"
powershell -ExecutionPolicy Bypass -File .\build_update.ps1
# 产物: DebugInFlash\update.bin
```

按现有 OTA/烧录流程写入 `update.bin`。

### 验证清单

- [ ] COM 调试口不再出现 OOR 导致的 50↔1000 频繁 `>>> SWITCH`（正常浓度 ~10ppm 应稳定在 50 量程）
- [ ] 浓度 > 60 ppm 时切到 1000；1000 量程下 < 50 ppm 时切回 50
- [ ] 上位机自动轮询：「显示浓度」与「原始浓度」同步刷新
- [ ] `H1|CMD|R50`/`R1000` 不改变实际量程
- [ ] 设备屏显与 H1 `conc` 一致（允许 raw 与 conc 因补偿逻辑存在合理差）

### 上位机

重新编译并重启 Sf6Host（运行中会锁定 DLL）。连接 A39 透传口（通常 115200）后开启自动轮询观察。

---

## 未改动

- H1 帧格式、寄存器映射、主动上报 `H1|UP` 格式
- 1000ppm 四通道（v13–v16）仍随全量轮询上传（后续可按需求单独裁剪）
