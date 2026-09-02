# UPDATE：量程切换修正 + 上位机浓度轮询修复

**日期**：2026-09-02  
**update.bin**：`DebugInFlash/update.bin`（2985646 字节，CRC16 `17D4`）

## 固件改动摘要

- `applications/IR/IR-SF6.c`：`main_page()` 量程切换改为 **>60 升 1000**、**1000 下 <50 降 50**，OOR 不触发切换。
- `applications/lora/lora_host_link.c`：`H1|CMD|R50` / `R1000` 忽略，量程仅设备自动管理。

## 编译

```powershell
powershell -ExecutionPolicy Bypass -File .\build_update.ps1
```

## 上位机说明

详见上位机仓库 `Sf6Wpf/UPDATE_RANGE_HOST_POLL.md`（合并轮询、CarryFwd 修正、隐藏量程按钮）。
