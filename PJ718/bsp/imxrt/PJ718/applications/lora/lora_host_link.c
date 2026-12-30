/*
 * Change Logs:
 * Date           Author       Notes
 * 2026-08-06     agent      LoRa host — H1 over STX (same path as CIEP)
 * 2026-08-07     agent      H1_V4 fast/seq/UP
 * 2026-08-31     agent      H1_V7 50ppm probe 0065/0066 read/write/verify
 */

#include "lora_host_link.h"
#include "A39-T433A21S1a.h"
#include "parameter.h"
#include "IR-SF6.h"
#include "public.h"
#include "i2c_devices.h"
#include "eeprom.h"
#include "cJSON_process.h"
#include <stdio.h>
#include <string.h>
#include <stdlib.h>
#include <stddef.h>

/* ==================== 区域：外部依赖 ==================== */

extern char *get_peak_reading(void);
extern void send_data(rt_device_t Dev, struct _loramanager *LoraObj);
extern void send_host_payload(rt_device_t Dev, struct _loramanager *LoraObj,
                              const char *Payload, int PayloadSize);
extern int8_t Config_Target_Group_num(rt_device_t Dev, LoraManager *LoraObj);
extern int8_t Config_Target_address(rt_device_t Dev, LoraManager *LoraObj);
extern int8_t Config_Local_Group_num(rt_device_t Dev, LoraManager *LoraObj);
extern int8_t Config_Local_address(rt_device_t Dev, LoraManager *LoraObj);
extern float correction_50_ppm_data[8][2];

/* ==================== 区域：常量 ==================== */

#define HOST_RX_BUF_SZ     (384U)
#define HOST_TX_BUF_SZ     (640U)
/* 控制台停发超过此时长，信号回到无连接 */
#define HOST_LINK_HOLD_MS  (3000U)
/* |rssi|/17 = 1，对应 signal_4，比满格低一档 */
#define HOST_LINK_RSSI     ((int16_t)-20)

/* ==================== 区域：全局变量（单一结构体） ==================== */

typedef struct
{
    /* 链路 */
    struct
    {
        t_LoraLinkMode Mode;
        t_LoraHostProto LastProto;
        uint8_t SavedTargetGroup;
        uint8_t SavedTargetAddr;
        uint8_t AddrPatched;
        /* 1=HostPatchAddr 占用 uart6，任务侧禁止读串口 */
        uint8_t CfgBusy;
    } Link;

    /* 收发缓冲 */
    struct
    {
        char RxBuf[HOST_RX_BUF_SZ];
        char TxBuf[HOST_TX_BUF_SZ];
        uint16_t RxLen;
        uint16_t IdleMs;
    } Io;

    /* 主动上报 */
    struct
    {
        uint16_t PeriodMs;
        uint16_t ElapsedMs;
        uint8_t Enable;
    } Up;

    /* 标定采样：0关 1=T 2=A 3=C */
    struct
    {
        uint16_t PeriodMs;
        uint16_t ElapsedMs;
        uint16_t Seq;
        int16_t SetX10;
        uint8_t Kind;
    } Cal;

    /* UI 远程 */
    struct
    {
        uint8_t GotoPend;
        uint8_t GotoScr;
        uint8_t LastScr;
        uint8_t CalPend;
        uint8_t FltPend;
        uint8_t OthPend;
    } Ui;
} t_LoraHostG;

static t_LoraHostG G_LoraHost =
{
    .Link =
    {
        .Mode = LORA_LINK_LEGACY,
        .LastProto = LORA_HOST_PROTO_NONE,
        .SavedTargetGroup = 0x10U,
        .SavedTargetAddr = 0x10U,
        .AddrPatched = 0U,
        .CfgBusy = 0U
    },
    .Io =
    {
        .RxBuf = {0},
        .TxBuf = {0},
        .RxLen = 0U,
        .IdleMs = 0U
    },
    .Up =
    {
        .PeriodMs = 0U,
        .ElapsedMs = 0U,
        .Enable = 0U
    },
    .Cal =
    {
        .PeriodMs = 0U,
        .ElapsedMs = 0U,
        .Seq = 0U,
        .SetX10 = 250,
        .Kind = 0U
    },
    .Ui =
    {
        .GotoPend = 0U,
        .GotoScr = 2U,
        .LastScr = 2U,
        .CalPend = 0U,
        .FltPend = 0U,
        .OthPend = 0U
    }
};

/* ==================== 区域：内部函数声明 ==================== */

static void FlushRx(rt_device_t Dev);
static void HostPatchAddr(uint8_t ToPeer);
static void HostSend(rt_device_t Dev, const void *Data, int Len);
static void TryFinishFrame(rt_device_t Dev, uint8_t Force);
static int16_t ConcDispGet(void);
static int16_t ConcSensorRawGet(void);
static IR_Handler_t *HostIrGet(void);
static int16_t TempRawGet(void);
static int16_t PeakRawGet(void);
static uint16_t IrConcGet(IR_Handler_t *Ir);
static uint16_t IrTempGet(IR_Handler_t *Ir);
static uint16_t IrZeroGet(IR_Handler_t *Ir);
static uint16_t IrSpanGet(IR_Handler_t *Ir);
static uint16_t SnapAt(uint16_t Off);
static void CmdWrite(uint16_t Val);
static uint16_t CalcSum16(const char *Data, uint16_t Len);
static void CrcSend(rt_device_t Dev, int BodyLen);
static uint8_t ClasH1(const char *Frame, uint16_t *Seq, uint16_t *UpMs);
static void SendFullOk(rt_device_t Dev, uint16_t Seq);
static void SendFastOk(rt_device_t Dev, uint16_t Seq);
static void SendPipeOk(rt_device_t Dev, uint16_t Seq);
static void SendUpFrame(rt_device_t Dev);
static void SendAck(rt_device_t Dev, const char *Name);
static void SendStOk(rt_device_t Dev);
static void SendPrOk(rt_device_t Dev);
static void SendPrbOk(rt_device_t Dev);
static void SendBiasOk(rt_device_t Dev);
static void SendFloorOk(rt_device_t Dev);
static void SendT0Ok(rt_device_t Dev);
static void HandlePrbSet(rt_device_t Dev, const char *Frame);
static void HandleBiasSet(rt_device_t Dev, const char *Frame);
static void HandleT0Set(rt_device_t Dev, const char *Frame);
static void HandleCmd(rt_device_t Dev, const char *Frame);
static void HandleSet(rt_device_t Dev, const char *Frame);
static uint8_t WinOdd(uint16_t Arg);
static void WarnSave(uint16_t Val);
static void FloorSave(uint16_t X100);
static uint8_t ParseI32(const char *Frame, const char *Key, int32_t *Out);
static uint8_t TakeI32(const char *Frame, const char *Key, int32_t Lo, int32_t Hi, int32_t *Out);
static const char *NextNum(const char *P, int32_t *Out);
static uint8_t PackN(const char *Frame, const char *Head, int32_t *Out, uint8_t Need);
static uint8_t ApplyFltPack(const int32_t *B);
static uint8_t ApplyLinPack(const int32_t *B);
static uint8_t ApplyCalPack(const int32_t *B);
static uint8_t ApplyPtPack(const int32_t *B);
static uint8_t ApplyOthPack(const int32_t *B);
static int32_t FMilli(float V);
static void LinSync(void);
static void IrDirty(void);
static void LinBump(void);
static void FltBump(void);
static void OthBump(void);
static void LinSave(void);
static void OthSave(void);
static void HandleUpCfg(rt_device_t Dev, uint8_t On, uint16_t Ms);
static void HostUpTick(rt_device_t Dev, uint16_t StepMs);
static void HostLinkSeen(void);
static void HostLinkAge(uint16_t StepMs);
static void HandleCalCfg(rt_device_t Dev, const char *Frame);
static void SendCalFrame(rt_device_t Dev);
static void HandleRgRead(rt_device_t Dev, const char *Frame);
static void HandleRgWrite(rt_device_t Dev, const char *Frame);
static void HandleTecSet(rt_device_t Dev, const char *Frame);
extern void apply_tc1_setpoint(float setpoint);
static void HandleH1(rt_device_t Dev, const char *Frame);
static void ProcessFrame(rt_device_t Dev, const char *Frame);
static uint8_t ParseCmdArg(const char *Frame, const char *Key, uint16_t *Out);
static int CalReadReg(uint16_t Addr, uint16_t *Val);

/* ==================== 区域：外部接口 ==================== */

#define LORA_HOST_MODE_MAGIC  0xA5U

static void HostModeSave(uint8_t On)
{
    uint8_t b[2];

    b[0] = LORA_HOST_MODE_MAGIC;
    b[1] = (On != 0U) ? 1U : 0U;
    eeprom_i2c_write(LORA_HOST_MODE_ADDR, b, 2);
}

static uint16_t s_host_quiet_ms;

static void HostLinkSeen(void)
{
    s_host_quiet_ms = 0U;
    LoraMonitor.lora_config.connect_sta = LORA_CONNECTTED;
    LoraMonitor.data_rssi = HOST_LINK_RSSI;
}

static void HostLinkAge(uint16_t StepMs)
{
    if (s_host_quiet_ms < 60000U)
    {
        s_host_quiet_ms = (uint16_t)(s_host_quiet_ms + StepMs);
    }
    if ((s_host_quiet_ms >= HOST_LINK_HOLD_MS) &&
        (LoraMonitor.lora_config.connect_sta == LORA_CONNECTTED))
    {
        LoraMonitor.lora_config.connect_sta = LORA_LOST_CONTACT;
    }
}

void LoraHost_Enter(void)
{
    rt_device_t Dev;

    Dev = get_lora_fd();
    G_LoraHost.Link.LastProto = LORA_HOST_PROTO_NONE;
    G_LoraHost.Io.RxLen = 0U;
    G_LoraHost.Up.Enable = 0U;
    G_LoraHost.Up.PeriodMs = 0U;
    G_LoraHost.Up.ElapsedMs = 0U;
    G_LoraHost.Cal.Kind = 0U;
    G_LoraHost.Cal.PeriodMs = 0U;
    G_LoraHost.Cal.ElapsedMs = 0U;
    (void)memset(G_LoraHost.Io.RxBuf, 0, sizeof(G_LoraHost.Io.RxBuf));
    LoraMonitor.lora_config.mode = NORMAL_MODE;
    Set_Mode(NORMAL_MODE);
    /*
     * 地址用当前无线组（16/16 … 19/19），不再强制改成和本地相同。
     */
    G_LoraHost.Link.Mode = LORA_LINK_HOST;
    if (Dev != RT_NULL)
    {
        FlushRx(Dev);
    }
    HostModeSave(1U);
    rt_kprintf("[LoraHost] enter HOST H1; local=%u/%u target=%u/%u (peer mode)\n",
               (unsigned int)LoraMonitor.lora_config.local_group_No,
               (unsigned int)LoraMonitor.lora_config.local_addr,
               (unsigned int)LoraMonitor.lora_config.target_group_No,
               (unsigned int)LoraMonitor.lora_config.target_addr);
}

void LoraHost_Exit(void)
{
    rt_device_t Dev;

    Dev = get_lora_fd();
    G_LoraHost.Link.Mode = LORA_LINK_LEGACY;
    G_LoraHost.Link.LastProto = LORA_HOST_PROTO_NONE;
    G_LoraHost.Io.RxLen = 0U;
    G_LoraHost.Up.Enable = 0U;
    G_LoraHost.Up.PeriodMs = 0U;
    G_LoraHost.Up.ElapsedMs = 0U;
    set_lcd_touch_lock(RT_FALSE);
    (void)memset(G_LoraHost.Io.RxBuf, 0, sizeof(G_LoraHost.Io.RxBuf));
    if (Dev != RT_NULL)
    {
        FlushRx(Dev);
    }
    HostModeSave(0U);
    s_host_quiet_ms = HOST_LINK_HOLD_MS;
    if (LoraMonitor.lora_config.connect_sta == LORA_CONNECTTED)
    {
        LoraMonitor.lora_config.connect_sta = LORA_LOST_CONTACT;
    }
    rt_kprintf("[LoraHost] exit LEGACY; target restored %u/%u\n",
               (unsigned int)LoraMonitor.lora_config.target_group_No,
               (unsigned int)LoraMonitor.lora_config.target_addr);
}

void LoraHost_Restore(void)
{
    uint8_t b[2];

    b[0] = 0U;
    b[1] = 0U;
    if (eeprom_i2c_read(LORA_HOST_MODE_ADDR, 2, b) != RT_EOK)
    {
        return;
    }
    if ((b[0] == LORA_HOST_MODE_MAGIC) && (b[1] == 1U))
    {
        LoraHost_Enter();
    }
}

t_LoraLinkMode LoraHost_GetMode(void)
{
    return G_LoraHost.Link.Mode;
}

uint8_t LoraHost_CfgBusy(void)
{
    return G_LoraHost.Link.CfgBusy;
}

uint8_t LoraHost_PopGoto(uint8_t *Scr)
{
    uint8_t Got;

    Got = 0U;
    switch ((Scr == RT_NULL) ? 1U : 0U)
    {
        case 1U:
            break;
        default:
            switch (G_LoraHost.Ui.GotoPend)
            {
                case 1U:
                    *Scr = G_LoraHost.Ui.GotoScr;
                    G_LoraHost.Ui.GotoPend = 0U;
                    Got = 1U;
                    break;
                default:
                    break;
            }
            break;
    }
    return Got;
}

uint8_t LoraHost_PopCal(void)
{
    uint8_t Got;

    Got = 0U;
    switch (G_LoraHost.Ui.CalPend)
    {
        case 1U:
            G_LoraHost.Ui.CalPend = 0U;
            Got = 1U;
            break;
        default:
            break;
    }
    return Got;
}

uint8_t LoraHost_PopFlt(void)
{
    uint8_t Got;

    Got = 0U;
    switch (G_LoraHost.Ui.FltPend)
    {
        case 1U:
            G_LoraHost.Ui.FltPend = 0U;
            Got = 1U;
            break;
        default:
            break;
    }
    return Got;
}

uint8_t LoraHost_PopOth(void)
{
    uint8_t Got;

    Got = 0U;
    switch (G_LoraHost.Ui.OthPend)
    {
        case 1U:
            G_LoraHost.Ui.OthPend = 0U;
            Got = 1U;
            break;
        default:
            break;
    }
    return Got;
}

void LoraHost_SetScr(uint8_t Scr)
{
    switch ((Scr >= 1U) && (Scr <= 7U) ? 1U : 0U)
    {
        case 1U:
            G_LoraHost.Ui.LastScr = Scr;
            break;
        default:
            break;
    }
}

void LoraHost_Poll(void)
{
    rt_device_t Dev;
    int Rc;
    char Tmp[64];
    uint16_t Space;
    uint16_t I;
    uint8_t Got;

    Dev = get_lora_fd();
    switch ((Dev == RT_NULL) ? 1U : 0U)
    {
        case 1U:
            rt_thread_mdelay(20);
            break;
        default:
            Space = (uint16_t)((HOST_RX_BUF_SZ - 1U) - G_LoraHost.Io.RxLen);
            switch ((Space > sizeof(Tmp)) ? 1U : 0U)
            {
                case 1U:
                    Space = (uint16_t)sizeof(Tmp);
                    break;
                default:
                    break;
            }
            Got = 0U;
            switch ((Space > 0U) ? 1U : 0U)
            {
                case 1U:
                    Rc = (int)rt_device_read(Dev, 0, Tmp, Space);
                    switch ((Rc > 0) ? 1U : 0U)
                    {
                        case 1U:
                            I = 0U;
                            while ((I < (uint16_t)Rc) &&
                                   (G_LoraHost.Io.RxLen < (HOST_RX_BUF_SZ - 1U)))
                            {
                                G_LoraHost.Io.RxBuf[G_LoraHost.Io.RxLen] = Tmp[I];
                                G_LoraHost.Io.RxLen++;
                                I++;
                            }
                            G_LoraHost.Io.RxBuf[G_LoraHost.Io.RxLen] = '\0';
                            G_LoraHost.Io.IdleMs = 0U;
                            Got = 1U;
                            TryFinishFrame(Dev, 0U);
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            switch (Got)
            {
                case 0U:
                    switch ((G_LoraHost.Io.RxLen > 0U) ? 1U : 0U)
                    {
                        case 1U:
                            G_LoraHost.Io.IdleMs =
                                (uint16_t)(G_LoraHost.Io.IdleMs + 20U);
                            switch ((G_LoraHost.Io.IdleMs >= 80U) ? 1U : 0U)
                            {
                                case 1U:
                                    TryFinishFrame(Dev, 1U);
                                    break;
                                default:
                                    break;
                            }
                            break;
                        default:
                            break;
                    }
                    HostUpTick(Dev, 20U);
                    HostLinkAge(20U);
                    rt_thread_mdelay(20);
                    break;
                default:
                    HostUpTick(Dev, 5U);
                    HostLinkAge(5U);
                    break;
            }
            break;
    }
}

/* ==================== 区域：内部实现 ==================== */

static void FlushRx(rt_device_t Dev)
{
    char Dump[64];

    while (rt_device_read(Dev, 0, Dump, sizeof(Dump)) > 0)
    {
    }
}

/*
 * ToPeer=1: 保存原目标，改成与本地相同（PC配成相同本地/目标即可收）
 * ToPeer=0: 恢复原目标（给旧 CIEP 上位机 18）
 */
static void HostPatchAddr(uint8_t ToPeer)
{
    rt_device_t Dev;
    int8_t Rg;
    int8_t Ra;
    uint8_t Try;

    Dev = get_lora_fd();
    switch ((Dev == RT_NULL) ? 1U : 0U)
    {
        case 1U:
            break;
        default:
            switch (ToPeer)
            {
                case 1U:
                    G_LoraHost.Link.SavedTargetGroup = LoraMonitor.lora_config.target_group_No;
                    G_LoraHost.Link.SavedTargetAddr = LoraMonitor.lora_config.target_addr;
                    LoraMonitor.lora_config.target_group_No = LoraMonitor.lora_config.local_group_No;
                    LoraMonitor.lora_config.target_addr = LoraMonitor.lora_config.local_addr;
                    break;
                default:
                    LoraMonitor.lora_config.target_group_No = G_LoraHost.Link.SavedTargetGroup;
                    LoraMonitor.lora_config.target_addr = G_LoraHost.Link.SavedTargetAddr;
                    break;
            }
            /* 停掉 LoRa 任务对 uart6 的读，否则配置 ACK 被 Poll/cmd_response 吃掉 */
            G_LoraHost.Link.CfgBusy = 1U;
            rt_thread_mdelay(80);
            Set_Mode(CONFIG_MODE);
            (void)is_lora_ready(500U);
            rt_thread_mdelay(50);
            FlushRx(Dev);

            Rg = -1;
            Try = 0U;
            while (Try < 3U)
            {
                Rg = Config_Target_Group_num(Dev, &LoraMonitor);
                switch ((Rg == 0) ? 1U : 0U)
                {
                    case 1U:
                        Try = 3U;
                        break;
                    default:
                        rt_thread_mdelay(40);
                        Try++;
                        break;
                }
            }

            Ra = -1;
            Try = 0U;
            while (Try < 3U)
            {
                Ra = Config_Target_address(Dev, &LoraMonitor);
                switch ((Ra == 0) ? 1U : 0U)
                {
                    case 1U:
                        Try = 3U;
                        break;
                    default:
                        rt_thread_mdelay(40);
                        Try++;
                        break;
                }
            }

            switch (((Rg == 0) && (Ra == 0)) ? 1U : 0U)
            {
                case 1U:
                    Set_Mode(NORMAL_MODE);
                    (void)is_lora_ready(500U);
                    rt_thread_mdelay(50);
                    break;
                default:
                    /* 只改目标失败时整表重配，把 RAM 地址真正写进模块 */
                    rt_kprintf("[LoraHost] addr patch fail, full cfg\n");
                    (void)set_module_working_mode(Dev, &LoraMonitor);
                    break;
            }
            FlushRx(Dev);
            G_LoraHost.Link.CfgBusy = 0U;
            G_LoraHost.Link.AddrPatched = ToPeer;
            rt_kprintf("[LoraHost] addr patch peer=%u rg=%d ra=%d now tgt=%u/%u\n",
                       (unsigned int)ToPeer, (int)Rg, (int)Ra,
                       (unsigned int)LoraMonitor.lora_config.target_group_No,
                       (unsigned int)LoraMonitor.lora_config.target_addr);
            break;
    }
}

static const uint8_t s_air_pair[4] = { 16U, 17U, 18U, 19U };

static void AirStore(uint8_t idx)
{
    uint8_t g;

    g = s_air_pair[idx];
    LoraMonitor.lora_config.local_group_No = g;
    LoraMonitor.lora_config.local_addr = g;
    LoraMonitor.lora_config.target_group_No = g;
    LoraMonitor.lora_config.target_addr = g;
}

uint8_t LoraAir_Get(void)
{
    uint8_t g;
    uint8_t i;

    g = 0xFFU;
    if (eeprom_i2c_read(AIR_GROUP_ADDR, 1, &g) != RT_EOK)
    {
        return 0U;
    }
    if (g > 3U)
    {
        return 0U;
    }
    for (i = 0U; i < 4U; i++)
    {
        if (LoraMonitor.lora_config.local_addr == s_air_pair[i])
        {
            return i;
        }
    }
    return g;
}

void LoraAir_LoadRam(void)
{
    uint8_t g;

    g = 0xFFU;
    if ((eeprom_i2c_read(AIR_GROUP_ADDR, 1, &g) != RT_EOK) || (g > 3U))
    {
        g = 0U;
    }
    AirStore(g);
}

int LoraAir_Stage(uint8_t idx)
{
    uint8_t g;

    if (idx > 3U)
    {
        return -2;
    }
    if (G_LoraHost.Cal.Kind != 0U)
    {
        return -1;
    }
    AirStore(idx);
    g = idx;
    eeprom_i2c_write(AIR_GROUP_ADDR, &g, 1);
    eeprom_i2c_write(LORA_CONFIG_ADDR, (uint8_t *)&LoraMonitor.lora_config,
                     sizeof(LoraMonitor.lora_config));
    return 0;
}

void LoraAir_Arm(void)
{
    LoraMonitor.lora_config.working_mode = PASS_THROUGH;
    LoraMonitor.CfgSilent = 1U;
    LoraMonitor.CfgRetry = 0U;
    LoraMonitor.lora_config.mode = CONFIG_MODE;
    rt_kprintf("[LoraAir] arm %u/%u\n",
               (unsigned int)LoraMonitor.lora_config.local_group_No,
               (unsigned int)LoraMonitor.lora_config.local_addr);
}

int LoraAir_Apply(uint8_t idx)
{
    int rc;

    rc = LoraAir_Stage(idx);
    if (rc != 0)
    {
        return rc;
    }
    LoraAir_Arm();
    return 0;
}

static void HostSend(rt_device_t Dev, const void *Data, int Len)
{
    const char *Ptr;
    int N;

    Ptr = (const char *)Data;
    N = Len;
    /* 去掉尾部 CR/LF，载荷放进已验证可通的 STX|...|ETX */
    while ((N > 0) && ((Ptr[N - 1] == '\n') || (Ptr[N - 1] == '\r')))
    {
        N--;
    }
    switch ((N > 0) ? 1U : 0U)
    {
        case 1U:
            rt_thread_mdelay(50);
            send_host_payload(Dev, &LoraMonitor, Ptr, N);
            break;
        default:
            break;
    }
}

static void TryFinishFrame(rt_device_t Dev, uint8_t Force)
{
    uint8_t Ready;
    char Last;
    uint8_t First;

    Ready = 0U;
    switch ((G_LoraHost.Io.RxLen > 0U) ? 1U : 0U)
    {
        case 1U:
            First = (uint8_t)G_LoraHost.Io.RxBuf[0];
            switch ((First == 0x80U) ? 1U : 0U)
            {
                case 1U:
                    rt_kprintf("[LoraHost] drop A39-cfg binary (%u bytes)\n",
                               (unsigned int)G_LoraHost.Io.RxLen);
                    G_LoraHost.Io.RxLen = 0U;
                    G_LoraHost.Io.RxBuf[0] = '\0';
                    break;
                default:
                    Last = G_LoraHost.Io.RxBuf[G_LoraHost.Io.RxLen - 1U];
                    switch ((Last == '\n') || (Last == '\r') ? 1U : 0U)
                    {
                        case 1U:
                            Ready = 1U;
                            break;
                        default:
                            break;
                    }
                    switch (((Force != 0U) && (G_LoraHost.Io.RxLen >= 4U) &&
                             ((strncmp(G_LoraHost.Io.RxBuf, "H1|", 3) == 0) ||
                              (strncmp(G_LoraHost.Io.RxBuf, ":CIE", 4) == 0))) ? 1U : 0U)
                    {
                        case 1U:
                            Ready = 1U;
                            break;
                        default:
                            break;
                    }
                    break;
            }
            break;
        default:
            break;
    }

    switch (Ready)
    {
        case 1U:
            ProcessFrame(Dev, G_LoraHost.Io.RxBuf);
            G_LoraHost.Io.RxLen = 0U;
            G_LoraHost.Io.RxBuf[0] = '\0';
            break;
        default:
            break;
    }
}

/* Raw must follow the active measurement range.  The OOR flag can lag one
 * polling cycle, so it must not select a different sensor for the host frame. */
static IR_Handler_t *HostIrGet(void)
{
    IR_Handler_t *Ir;

    Ir = get_ir1_handler();
    switch (get_auto_range() == _1000_PPM ? 1U : 0U)
    {
        case 0U:
            Ir = get_ir1_handler();
            break;
        default:
#ifdef IR2_ENABLE
            if (is_1000ppm_sensor_exist())
            {
                Ir = get_ir2_handler();
            }
#else
            Ir = get_ir1_handler();
#endif
            break;
    }
    switch ((Ir == RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Ir = get_ir1_handler();
            break;
        default:
            break;
    }
    return Ir;
}

/* 界面显示浓度：直读算法结果，后台页不依赖测量页 set_cur_mval_share */
static int16_t ConcDispGet(void)
{
    float Val;
    char *Txt;
    mval_t *Mval;
    int16_t Raw;
    char Buff[32];

    Val = 0.0f;
    /* GAS_COMPENSATION==0，与主界面 ui_screen2 一致 */
    Mval = get_auto_gas_reading(RT_FALSE, get_unit());
    switch ((Mval != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = apply_disp_floor((float)Mval->con_res);
            (void)memset(Buff, 0, sizeof(Buff));
            (void)snprintf(Buff, sizeof(Buff),
                           (Mval->rang == 50) ? "%.2f" : "%.1f",
                           (double)Val);
            set_cur_mval_share(Buff);
            break;
        default:
            Txt = get_cur_mval_share();
            switch ((Txt != RT_NULL) ? 1U : 0U)
            {
                case 1U:
                    Val = (float)atof(Txt);
                    break;
                default:
                    break;
            }
            break;
    }
    Raw = (int16_t)(Val * 100.0f);
    return Raw;
}

/* 当前量程 IR 的物理值（未过线性），即 sensor_raw_data */
static int16_t ConcSensorRawGet(void)
{
    IR_Handler_t *Ir;
    float Val;
    int16_t Raw;

    Val = 0.0f;
    Ir = HostIrGet();
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = Ir->obtained_val.sensor_raw_data;
            break;
        default:
            break;
    }
    Raw = (int16_t)(Val * 100.0f);
    return Raw;
}

static int16_t TempRawGet(void)
{
    float Val;
    int16_t Raw;

    /* ×100：两位小数，上位机 Scale=100 */
    Val = get_current_temp();
    Raw = (int16_t)(Val * 100.0f);
    return Raw;
}

static int16_t PeakRawGet(void)
{
    float Val;
    char *Txt;
    int16_t Raw;

    Txt = get_peak_reading();
    Val = 0.0f;
    switch ((Txt != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = apply_disp_floor((float)atof(Txt));
            break;
        default:
            break;
    }
    Raw = (int16_t)(Val * 100.0f);
    return Raw;
}

static uint16_t IrConcGet(IR_Handler_t *Ir)
{
    float Val;
    int16_t Raw;

    Val = 0.0f;
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = Ir->obtained_val.compensated_gas_concentration;
            switch ((Val == 0.0f) ? 1U : 0U)
            {
                case 1U:
                    Val = Ir->obtained_val.gas_concentration_float;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    Raw = (int16_t)(Val * 100.0f);
    return (uint16_t)Raw;
}

static uint16_t IrTempGet(IR_Handler_t *Ir)
{
    float Val;
    int16_t Raw;

    Val = 0.0f;
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = Ir->obtained_val.module_Temp;
            break;
        default:
            break;
    }
    Raw = (int16_t)(Val * ((Ir == get_ir1_handler()) ? 100.0f : 10.0f) + ((Val >= 0.0f) ? 0.5f : -0.5f));
    return (uint16_t)Raw;
}

static uint16_t IrZeroGet(IR_Handler_t *Ir)
{
    uint16_t Val;
    char Hex[8];

    Val = 0U;
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            (void)memset(Hex, 0, sizeof(Hex));
            (void)memcpy(Hex, Ir->obtained_val.IR_4tague, 4U);
            Val = (uint16_t)strtol(Hex, RT_NULL, 16);
            break;
        default:
            break;
    }
    return Val;
}

static uint16_t IrSpanGet(IR_Handler_t *Ir)
{
    uint16_t Val;

    Val = 0U;
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            Val = (uint16_t)get_span_ref_dec(Ir);
            break;
        default:
            break;
    }
    return Val;
}

static uint16_t SnapAt(uint16_t Off)
{
    uint16_t Val;
    int16_t SVal;
    IR_Handler_t *Ir1;
    IR_Handler_t *Ir2;

    Val = 0U;
    Ir1 = get_ir1_handler();
    Ir2 = get_ir2_handler();

    switch (Off)
    {
        case 0U:
            SVal = ConcDispGet();
            Val = (uint16_t)SVal;
            break;
        case 1U:
            SVal = PeakRawGet();
            Val = (uint16_t)SVal;
            break;
        case 2U:
            SVal = TempRawGet();
            Val = (uint16_t)SVal;
            break;
        case 3U:
            Val = (uint16_t)get_bat_percentage();
            break;
        case 4U:
            Val = (uint16_t)get_warning_sta();
            break;
        case 5U:
            Val = (uint16_t)(get_measuring_sta() ? 1U : 0U);
            break;
        case 6U:
            Val = (uint16_t)get_peak_sta();
            break;
        case 7U:
            Val = (uint16_t)get_unit();
            break;
        case 8U:
            Val = (uint16_t)get_selected_ppm();
            break;
        case 9U:
            Val = IrConcGet(Ir1);
            break;
        case 10U:
            Val = IrTempGet(Ir1);
            break;
        case 11U:
            Val = IrZeroGet(Ir1);
            break;
        case 12U:
            Val = IrSpanGet(Ir1);
            break;
        case 13U:
            Val = IrConcGet(Ir2);
            break;
        case 14U:
            Val = IrTempGet(Ir2);
            break;
        case 15U:
            Val = IrZeroGet(Ir2);
            break;
        case 16U:
            Val = IrSpanGet(Ir2);
            break;
        default:
            break;
    }
    return Val;
}

static void CmdWrite(uint16_t Val)
{
    IR_Handler_t *Ir1;

    Ir1 = get_ir1_handler();
    switch (Val)
    {
        case LORA_HOST_CMD_ZERO:
            /* 现场零点：零偏 0076；传统 0047 仅设备后台 7118 */
            Set_zero_cal_sta(Ir1, RT_FALSE);
            Set_zero_cal_flag(Ir1, RT_TRUE);
            set_user_data("0001");
            set_range_type(_50_PPM);
            set_ir_ops(ZERO_BIAS_CAL);
            break;
        case LORA_HOST_CMD_MEAS_ON:
            set_measuring_sta(RT_TRUE);
            break;
        case LORA_HOST_CMD_MEAS_OFF:
            set_measuring_sta(RT_FALSE);
            break;
        case LORA_HOST_CMD_CLR_PEAK:
            reset_peak_reading(get_unit());
            break;
        case LORA_HOST_CMD_RANGE_50:
            /* Range is auto-switched in main_page(); ignore host command. */
            break;
        case LORA_HOST_CMD_RANGE_1000:
            /* Range is auto-switched in main_page(); ignore host command. */
            break;
        default:
            break;
    }
}

static uint16_t CalcSum16(const char *Data, uint16_t Len)
{
    uint16_t Sum;
    uint16_t I;

    Sum = 0U;
    I = 0U;
    while (I < Len)
    {
        Sum = (uint16_t)(Sum + (uint8_t)Data[I]);
        I++;
    }
    return Sum;
}

static void CrcSend(rt_device_t Dev, int BodyLen)
{
    uint16_t Crc;
    int TxLen;

    TxLen = BodyLen;
    switch ((TxLen > 0) ? 1U : 0U)
    {
        case 1U:
            Crc = CalcSum16(G_LoraHost.Io.TxBuf, (uint16_t)TxLen);
            TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                              sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                              "%04X\r\n", (unsigned int)Crc);
            HostSend(Dev, G_LoraHost.Io.TxBuf, TxLen);
            break;
        default:
            break;
    }
}

/* 1=full 2=fast 3=up_on 4=up_off 5=cmd 6=st 7=pipe 8=set 9=pr 10=prb */
static uint8_t ClasH1(const char *Frame, uint16_t *Seq, uint16_t *UpMs)
{
    uint8_t Kind;
    const char *P;
    int N;

    Kind = 0U;
    *Seq = 0U;
    *UpMs = 0U;
    switch ((strncmp(Frame, "H1|UP|CAL|", 10) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 15U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|RG", 5) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 14U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|UP|ON|", 9) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 3U;
            *UpMs = (uint16_t)atoi(&Frame[9]);
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|UP|OFF") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 4U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|CMD|", 7) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 5U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|SET|", 7) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 8U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|PR") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 9U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|PRB") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 10U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|BIAS") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 11U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|FLOOR") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 12U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|T0") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 13U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strcmp(Frame, "H1|ST") == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 6U;
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|RD|P", 7) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 7U;
            P = &Frame[7];
            switch ((*P == '|') ? 1U : 0U)
            {
                case 1U:
                    *Seq = (uint16_t)atoi(P + 1);
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|RD|C", 7) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 2U;
            P = &Frame[7];
            switch ((*P == '|') ? 1U : 0U)
            {
                case 1U:
                    *Seq = (uint16_t)atoi(P + 1);
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|RD|F", 7) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 1U;
            P = &Frame[7];
            switch ((*P == '|') ? 1U : 0U)
            {
                case 1U:
                    *Seq = (uint16_t)atoi(P + 1);
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((Kind == 0U) && (strncmp(Frame, "H1|RD", 5) == 0) ? 1U : 0U)
    {
        case 1U:
            Kind = 1U;
            P = &Frame[5];
            switch ((*P == '|') ? 1U : 0U)
            {
                case 1U:
                    N = atoi(P + 1);
                    switch ((N >= 0) ? 1U : 0U)
                    {
                        case 1U:
                            *Seq = (uint16_t)N;
                            break;
                        default:
                            break;
                    }
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Kind;
}

static void SendFullOk(rt_device_t Dev, uint16_t Seq)
{
    int TxLen;
    IR_Handler_t *Ir1;

    /* 全量快照前按当前模型刷一次 span（0054/0073），避免上位机读到旧尺子 */
    Ir1 = get_ir1_handler();
    if (Ir1 != RT_NULL)
    {
        (void)ir_probe_refresh_span(Ir1);
    }

    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|F|%u|%d|%d|%d|%u|%u|%u|%u|%u|%u|%d|%d|%u|%u|%d|%d|%u|%u|",
                     (unsigned int)Seq,
                     (int)(int16_t)SnapAt(0U), (int)(int16_t)SnapAt(1U),
                     (int)(int16_t)SnapAt(2U),
                     (unsigned int)SnapAt(3U), (unsigned int)SnapAt(4U),
                     (unsigned int)SnapAt(5U), (unsigned int)SnapAt(6U),
                     (unsigned int)SnapAt(7U), (unsigned int)SnapAt(8U),
                     (int)(int16_t)SnapAt(9U), (int)(int16_t)SnapAt(10U),
                     (unsigned int)SnapAt(11U), (unsigned int)SnapAt(12U),
                     (int)(int16_t)SnapAt(13U), (int)(int16_t)SnapAt(14U),
                     (unsigned int)SnapAt(15U), (unsigned int)SnapAt(16U));
    CrcSend(Dev, TxLen);
}

static void SendFastOk(rt_device_t Dev, uint16_t Seq)
{
    int TxLen;
    uint16_t Reg;
    int Ref;
    int Act;

    Ref = -1;
    Act = -1;
    if (CalReadReg(0x0067U, &Reg) == RT_EOK)
    {
        Ref = (int)Reg;
    }
    if (CalReadReg(0x0068U, &Reg) == RT_EOK)
    {
        Act = (int)Reg;
    }
    /* raw=未线性, disp=界面浓度, peak, temp, bat, warn, 参考, 测量 */
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|C|%u|%d|%d|%d|%d|%u|%u|%d|%d|",
                     (unsigned int)Seq,
                     (int)ConcSensorRawGet(),
                     (int)ConcDispGet(),
                     (int)PeakRawGet(),
                     (int)TempRawGet(),
                     (unsigned int)SnapAt(3U),
                     (unsigned int)SnapAt(4U),
                     Ref,
                     Act);
    CrcSend(Dev, TxLen);
}

static void SendUpFrame(rt_device_t Dev)
{
    int TxLen;
    uint16_t Reg;
    int Ref;
    int Act;

    Ref = -1;
    Act = -1;
    if (CalReadReg(0x0067U, &Reg) == RT_EOK)
    {
        Ref = (int)Reg;
    }
    if (CalReadReg(0x0068U, &Reg) == RT_EOK)
    {
        Act = (int)Reg;
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|UP|0|%d|%d|%d|%d|%u|%u|%d|%d|",
                     (int)ConcSensorRawGet(),
                     (int)ConcDispGet(),
                     (int)PeakRawGet(),
                     (int)TempRawGet(),
                     (unsigned int)SnapAt(3U),
                     (unsigned int)SnapAt(4U),
                     Ref,
                     Act);
    CrcSend(Dev, TxLen);
}


static int Scale100(float V)
{
    return (int)(V * 100.0f);
}

static int PipePut(int TxLen, int Val)
{
    int Remain;
    int Add;
    int Out;

    Out = TxLen;
    switch ((TxLen > 0) && ((size_t)TxLen < (sizeof(G_LoraHost.Io.TxBuf) - 12U)) ? 1U : 0U)
    {
        case 1U:
            Remain = (int)sizeof(G_LoraHost.Io.TxBuf) - TxLen;
            Add = snprintf(&G_LoraHost.Io.TxBuf[TxLen], (size_t)Remain, "%d|", Val);
            switch ((Add > 0) ? 1U : 0U)
            {
                case 1U:
                    Out = TxLen + Add;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Out;
}

static int PipePutRing(const float *Arr, int Idx, int N, int TxLen)
{
    int I;
    int Src;
    int Out;

    Out = TxLen;
    I = 0;
    while (I < N)
    {
        Src = (Idx - N + I + MAX_MEDIAN_FILTER_SIZE) % MAX_MEDIAN_FILTER_SIZE;
        Out = PipePut(Out, Scale100(Arr[Src]));
        I++;
    }
    return Out;
}

static int PipePutFlat(const float *Arr, int N, int TxLen)
{
    int I;
    int Out;

    Out = TxLen;
    I = 0;
    while (I < N)
    {
        Out = PipePut(Out, Scale100(Arr[I]));
        I++;
    }
    return Out;
}

static void SendPipeOk(rt_device_t Dev, uint16_t Seq)
{
    IR_Handler_t *Ir;
    const char *HexSrc;
    char Hex[8];
    int TxLen;
    int N;
    int Win;
    int Idx;
    int Mode;
    int Stab;
    int Dec;
    int Fu;
    uint8_t Valid;

    Ir = HostIrGet();
    Hex[0] = '0';
    Hex[1] = '0';
    Hex[2] = '0';
    Hex[3] = '0';
    Hex[4] = '\0';
    Dec = 0;
    Fu = 100;
    Mode = (int)get_measuring_mode();
    Stab = 1;
    N = 0;
    Win = (int)g_filter_median_size;
    switch ((Ir != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            HexSrc = Ir->obtained_val.gas_con_hex;
            switch ((HexSrc != RT_NULL) && (HexSrc[0] != '\0') ? 1U : 0U)
            {
                case 1U:
                    Hex[0] = HexSrc[0];
                    Hex[1] = (HexSrc[1] != '\0') ? HexSrc[1] : '0';
                    Hex[2] = (HexSrc[2] != '\0') ? HexSrc[2] : '0';
                    Hex[3] = (HexSrc[3] != '\0') ? HexSrc[3] : '0';
                    break;
                default:
                    break;
            }
            Dec = (int)Ir->obtained_val.gas_concentration_dec;
            if (Ir == get_ir1_handler())
            {
                Fu = (int)(Ir->obtained_val.fraction_unit * 10000.0f);
            }
            else
            {
                Fu = (int)((ir2_conc_scale_active() * 10000.0f) + 0.5f);
            }
            switch (Mode)
            {
                case 1:
                    Stab = (int)Ir->Filt.StableStd;
                    break;
                case 2:
                    Stab = (int)Ir->Filt.StablePrec;
                    break;
                default:
                    Stab = 0;
                    break;
            }
            Valid = (Ir->valid_sample_count > 0U) ? 1U : 0U;
            N = (int)Ir->valid_sample_count;
            switch ((N > Win) ? 1U : 0U)
            {
                case 1U:
                    N = Win;
                    break;
                default:
                    break;
            }
            switch ((N > MAX_MEDIAN_FILTER_SIZE) ? 1U : 0U)
            {
                case 1U:
                    N = MAX_MEDIAN_FILTER_SIZE;
                    break;
                default:
                    break;
            }
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|OK|P|%u|%s|%d|%d|%d|%d|%d|%d|%d|%d|%d|%d|%d|%d|%d|",
                             (unsigned int)Seq,
                             Hex,
                             Dec,
                             Fu,
                             Scale100(Ir->obtained_val.sensor_raw_data),
                             Scale100(Ir->obtained_val.correted_raw_data),
                             Scale100(Ir->Filt.MedOut),
                             Scale100(Ir->obtained_val.median_filtering_data),
                             Scale100(Ir->obtained_val.kalman_filtering_data),
                             (int)ConcDispGet(),
                             Mode,
                             (int)(g_filter_alpha * 100.0f),
                             Win,
                             Stab,
                             N);
            Idx = (int)Ir->obtained_val.sensor_raw_data_array_index;
            TxLen = PipePutRing(Ir->obtained_val.sensor_raw_data_array, Idx, N, TxLen);
            Idx = (int)Ir->obtained_val.median_filtered_data_array_index;
            TxLen = PipePutRing(Ir->obtained_val.median_filtered_data_array, Idx, N, TxLen);
            TxLen = PipePutFlat(Ir->temp_filter_buf, N, TxLen);
            (void)Valid;
            break;
        default:
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|OK|P|%u|0000|0|100|0|0|0|0|0|0|0|70|7|1|0|",
                             (unsigned int)Seq);
            break;
    }
    CrcSend(Dev, TxLen);
}

static void SendAck(rt_device_t Dev, const char *Name)
{
    int TxLen;
    const char *Nm;

    Nm = Name;
    switch ((Nm[0] != '\0') ? 1U : 0U)
    {
        case 1U:
            break;
        default:
            Nm = "ERR";
            break;
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|%s|%u|%u|",
                     Nm,
                     (unsigned int)SnapAt(5U),
                     (unsigned int)SnapAt(8U));
    CrcSend(Dev, TxLen);
}

static void SendStOk(rt_device_t Dev)
{
    int TxLen;
    uint8_t PeakEn;
    uint8_t Lock;

    /* peak_sta=1 表示隐藏峰值，ST.PeakEn 取反 */
    PeakEn = (get_peak_sta() == 0U) ? 1U : 0U;
    Lock = get_lcd_touch_lock() ? 1U : 0U;
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|ST|%u|0|%u|%u|%u|%u|%u|%u|%u|%u|%u|%u|%u|",
                     (unsigned int)G_LoraHost.Ui.LastScr,
                     (unsigned int)SnapAt(5U),
                     (unsigned int)SnapAt(8U),
                     (unsigned int)SnapAt(4U),
                     (unsigned int)SnapAt(3U),
                     (unsigned int)Lock,
                     (unsigned int)get_lcd_brightness(),
                     (unsigned int)PeakEn,
                     (unsigned int)get_pwm_working_mode(),
                     (unsigned int)get_warning_val(),
                     (unsigned int)(g_filter_alpha * 100.0f + 0.5f),
                     (unsigned int)g_filter_median_size);
    CrcSend(Dev, TxLen);
}

static uint8_t ParseCmdArg(const char *Frame, const char *Key, uint16_t *Out)
{
    const char *P;
    uint8_t Ok;

    Ok = 0U;
    P = strstr(Frame, Key);
    switch ((P != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            P = P + strlen(Key);
            switch ((*P == '|') ? 1U : 0U)
            {
                case 1U:
                    *Out = (uint16_t)atoi(P + 1);
                    Ok = 1U;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Ok;
}

static void HandleCmd(rt_device_t Dev, const char *Frame)
{
    const char *AckName;
    uint16_t Arg;

    AckName = "";
    Arg = 0U;
    switch ((strstr(Frame, "CMD|ZERO") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_ZERO);
            AckName = "ZERO";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') && (strstr(Frame, "CMD|M1") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_MEAS_ON);
            AckName = "M1";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') && (strstr(Frame, "CMD|M0") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_MEAS_OFF);
            AckName = "M0";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') && (strstr(Frame, "CMD|CLRP") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_CLR_PEAK);
            AckName = "CLRP";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') && (strstr(Frame, "CMD|R1000") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_RANGE_1000);
            AckName = "R1000";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') && (strstr(Frame, "CMD|R50") != RT_NULL) ? 1U : 0U)
    {
        case 1U:
            CmdWrite(LORA_HOST_CMD_RANGE_50);
            AckName = "R50";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "CMD|LOCK", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_lcd_touch_lock((Arg != 0U) ? RT_TRUE : RT_FALSE);
            AckName = "LOCK";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "CMD|GOTO", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 2U) && (Arg <= 6U) ? 1U : 0U)
            {
                case 1U:
                    G_LoraHost.Ui.GotoScr = (uint8_t)Arg;
                    G_LoraHost.Ui.GotoPend = 1U;
                    AckName = "GOTO";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "CMD|PEAK", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            /* PEAK|1=显示峰值 => peak_sta=0 */
            set_peak_sta((Arg != 0U) ? 0U : 1U);
            AckName = "PEAK";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "CMD|MODE", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg <= 2U) ? 1U : 0U)
            {
                case 1U:
                    set_pwm_working_mode((uint8_t)Arg);
                    AckName = "MODE";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "CMD|BRIGHT", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg <= 100U) ? 1U : 0U)
            {
                case 1U:
                    set_lcd_brightness((uint8_t)Arg);
                    AckName = "BRIGHT";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    SendAck(Dev, AckName);
}

static uint8_t WinOdd(uint16_t Arg)
{
    uint8_t W;

    W = (uint8_t)Arg;
    switch ((W < 3U) ? 1U : 0U)
    {
        case 1U:
            W = 3U;
            break;
        default:
            break;
    }
    switch ((W > 15U) ? 1U : 0U)
    {
        case 1U:
            W = 15U;
            break;
        default:
            break;
    }
    switch ((W % 2U) == 0U ? 1U : 0U)
    {
        case 1U:
            W = (uint8_t)(W - 1U);
            break;
        default:
            break;
    }
    return W;
}

static void WarnSave(uint16_t Val)
{
    uint8_t Buf[2];

    Buf[0] = (uint8_t)((Val >> 8) & 0xFFU);
    Buf[1] = (uint8_t)(Val & 0xFFU);
    (void)eeprom_i2c_write(WARNING_VAL, Buf, 2);
}

static void FloorSave(uint16_t X100)
{
    uint8_t Buf[2];

    Buf[0] = (uint8_t)((X100 >> 8) & 0xFFU);
    Buf[1] = (uint8_t)(X100 & 0xFFU);
    (void)eeprom_i2c_write(DISP_FLOOR_ADDR, Buf, 2);
}

static uint8_t ParseI32(const char *Frame, const char *Key, int32_t *Out)
{
    const char *P;
    uint8_t Ok;
    size_t N;

    Ok = 0U;
    P = strstr(Frame, Key);
    switch (P != RT_NULL ? 1U : 0U)
    {
        case 1U:
            N = strlen(Key);
            switch (P[N] == '|' ? 1U : 0U)
            {
                case 1U:
                    *Out = (int32_t)atol(P + N + 1U);
                    Ok = 1U;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t TakeI32(const char *Frame, const char *Key, int32_t Lo, int32_t Hi, int32_t *Out)
{
    int32_t V;
    uint8_t Ok;

    Ok = 0U;
    V = 0;
    switch (ParseI32(Frame, Key, &V) != 0U ? 1U : 0U)
    {
        case 1U:
            switch ((V >= Lo) && (V <= Hi) ? 1U : 0U)
            {
                case 1U:
                    *Out = V;
                    Ok = 1U;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Ok;
}

static const char *NextNum(const char *P, int32_t *Out)
{
    const char *Q;

    Q = P;
    *Out = (int32_t)atol(Q);
    while ((*Q != '\0') && (*Q != '|') && (*Q != '\r'))
    {
        Q++;
    }
    switch (*Q == '|' ? 1U : 0U)
    {
        case 1U:
            Q++;
            break;
        default:
            break;
    }
    return Q;
}

static uint8_t PackN(const char *Frame, const char *Head, int32_t *Out, uint8_t Need)
{
    const char *P;
    uint8_t i;
    uint8_t Miss;
    uint8_t Ok;

    Ok = 0U;
    Miss = 0U;
    P = strstr(Frame, Head);
    switch (P != RT_NULL ? 1U : 0U)
    {
        case 1U:
            P = P + strlen(Head);
            for (i = 0U; i < Need; i++)
            {
                switch ((*P == '\0') || (*P == '\r') ? 1U : 0U)
                {
                    case 1U:
                        Miss = 1U;
                        break;
                    default:
                        P = NextNum(P, &Out[i]);
                        break;
                }
            }
            switch (Miss == 0U ? 1U : 0U)
            {
                case 1U:
                    Ok = 1U;
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t ApplyFltPack(const int32_t *B)
{
    uint8_t Ok;

    Ok = 0U;
    switch ((B[0] >= 0) && (B[0] <= 100) &&
            (B[2] >= 1) && (B[2] <= 1000) &&
            (B[3] >= 1) && (B[3] <= 1000) &&
            (B[4] >= 1) && (B[4] <= 100) &&
            (B[5] >= 1) && (B[5] <= 20) ? 1U : 0U)
    {
        case 1U:
            g_filter_alpha = (float)B[0] / 100.0f;
            g_filter_median_size = WinOdd((uint16_t)B[1]);
            g_filter_kalman_q = (float)B[2] / 1000.0f;
            g_filter_kalman_r = (float)B[3] / 1000.0f;
            g_filter_stable_thr = (float)B[4] / 10.0f;
            g_filter_stable_cnt = (uint8_t)B[5];
            Ok = 1U;
            FltBump();
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t ApplyLinPack(const int32_t *B)
{
    uint8_t Ok;
    uint8_t i;

    Ok = 1U;
    for (i = 0U; i < 4U; i++)
    {
        switch ((B[i] < -10000000) || (B[i] > 10000000) ? 1U : 0U)
        {
            case 1U:
                Ok = 0U;
                break;
            default:
                break;
        }
    }
    switch (Ok)
    {
        case 1U:
            set_ir_coefficient_X0((float)B[0] / 1000.0f);
            set_ir_coefficient_Y0((float)B[1] / 1000.0f);
            set_ir_coefficient_X1((float)B[2] / 1000.0f);
            set_ir_coefficient_Y1((float)B[3] / 1000.0f);
            LinSync();
            LinBump();
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t ApplyCalPack(const int32_t *B)
{
    uint8_t Ok;
    uint8_t i;

    Ok = 1U;
    for (i = 0U; i < 18U; i++)
    {
        switch ((B[i] < -10000000) || (B[i] > 10000000) ? 1U : 0U)
        {
            case 1U:
                Ok = 0U;
                break;
            default:
                break;
        }
    }
    switch (Ok)
    {
        case 1U:
            for (i = 0U; i < 7U; i++)
            {
                correction_50_ppm_data[i][0] = (float)B[i] / 1000.0f;
                correction_50_ppm_data[i][1] = (float)B[7U + i] / 1000.0f;
            }
            set_ir_coefficient_X0((float)B[14] / 1000.0f);
            set_ir_coefficient_Y0((float)B[15] / 1000.0f);
            set_ir_coefficient_X1((float)B[16] / 1000.0f);
            set_ir_coefficient_Y1((float)B[17] / 1000.0f);
            LinSync();
            set_50ppm_correction_read_sta(0);
            LinBump();
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t ApplyPtPack(const int32_t *B)
{
    uint8_t Ok;
    uint8_t i;

    Ok = 0U;
    i = 0U;
    switch ((B[0] >= 0) && (B[0] <= 6) &&
            (B[1] >= -10000000) && (B[1] <= 10000000) &&
            (B[2] >= -10000000) && (B[2] <= 10000000) ? 1U : 0U)
    {
        case 1U:
            i = (uint8_t)B[0];
            correction_50_ppm_data[i][0] = (float)B[1] / 1000.0f;
            correction_50_ppm_data[i][1] = (float)B[2] / 1000.0f;
            set_50ppm_correction_read_sta(0);
            LinBump();
            Ok = 1U;
            break;
        default:
            break;
    }
    return Ok;
}

static uint8_t ApplyOthPack(const int32_t *B)
{
    uint8_t Ok;

    Ok = 0U;
    switch ((B[0] >= -100000) && (B[0] <= 100000) &&
            (B[1] >= 0) && (B[1] <= 1200) &&
            (B[2] >= 0) && (B[2] <= 5000) &&
            (B[3] >= 0) && (B[3] <= 100) &&
            (B[4] >= 0) && (B[4] <= 800) &&
            (B[5] >= 10) && (B[5] <= 500) &&
            (B[6] >= 10) && (B[6] <= 500) ? 1U : 0U)
    {
        case 1U:
            set_temp_coeffi((float)B[0] / 1000.0f);
            set_cal_gas_50ppm((uint16_t)B[1]);
            set_cal_gas_1000ppm((uint16_t)B[2]);
            set_pump_pwm((uint8_t)B[3]);
            set_temp((float)B[4] / 10.0f);
            set_tec_over_th((float)B[5] / 100.0f);
            set_tec_under_th((float)B[6] / 100.0f);
            Ok = 1U;
            OthBump();
            break;
        default:
            break;
    }
    return Ok;
}

static int32_t FMilli(float V)
{
    int32_t N;

    switch (V >= 0.0f ? 1U : 0U)
    {
        case 1U:
            N = (int32_t)(V * 1000.0f + 0.5f);
            break;
        default:
            N = (int32_t)(V * 1000.0f - 0.5f);
            break;
    }
    return N;
}

static void LinSync(void)
{
    uint8_t On;
    float D;

    On = 0U;
    D = get_ir_coefficient_X1() - get_ir_coefficient_X0();
    switch ((D > 1e-6f) || (D < -1e-6f) ? 1U : 0U)
    {
        case 1U:
            On = 1U;
            break;
        default:
            break;
    }
    set_ir_coefficient_read_sta((int)On);
}

static void IrDirty(void)
{
    IR_Handler_t *Ir;

    Ir = get_ir1_handler();
    switch (Ir != RT_NULL ? 1U : 0U)
    {
        case 1U:
            Ir->Filt.LastRaw = -9999.0f;
            break;
        default:
            break;
    }
}

static void LinBump(void)
{
    IrDirty();
    G_LoraHost.Ui.CalPend = 1U;
}

static void FltBump(void)
{
    IrDirty();
    G_LoraHost.Ui.FltPend = 1U;
}

static void OthBump(void)
{
    IrDirty();
    G_LoraHost.Ui.OthPend = 1U;
}

static void LinSave(void)
{
    float Std[7];
    float Real[7];
    uint8_t i;

    for (i = 0U; i < 7U; i++)
    {
        Std[i] = correction_50_ppm_data[i][0];
        Real[i] = correction_50_ppm_data[i][1];
    }
    (void)Write_Calibration_Config(Std, Real,
                                   get_ir_coefficient_X0(),
                                   get_ir_coefficient_Y0(),
                                   get_ir_coefficient_X1(),
                                   get_ir_coefficient_Y1());
    LinSync();
}

static void OthSave(void)
{
    union_float_t D;
    uint8_t Buf[2];
    uint16_t V;
    uint8_t Pwm;

    D.val = get_temp_coeffi();
    (void)eeprom_i2c_write(COEFFI, D.data, 4);
    V = get_cal_gas_50ppm();
    Buf[0] = (uint8_t)((V >> 8) & 0xFFU);
    Buf[1] = (uint8_t)(V & 0xFFU);
    (void)eeprom_i2c_write(CAL_GAS_50, Buf, 2);
    V = get_cal_gas_1000ppm();
    Buf[0] = (uint8_t)((V >> 8) & 0xFFU);
    Buf[1] = (uint8_t)(V & 0xFFU);
    (void)eeprom_i2c_write(CAL_GAS_1000, Buf, 2);
    Pwm = get_pump_pwm();
    (void)eeprom_i2c_write(PUMP_PWM_ADDR, &Pwm, 1);
    D.val = get_tec_over_th();
    (void)eeprom_i2c_write(TEC_OVER_TH_ADDR, D.data, 4);
    D.val = get_tec_under_th();
    (void)eeprom_i2c_write(TEC_UNDER_TH_ADDR, D.data, 4);
    D.val = get_temp_float();
    (void)eeprom_i2c_write(SET_TEMP, D.data, 4);
}

static void SendPrOk(rt_device_t Dev)
{
    int TxLen;
    uint8_t LinEn;

    LinEn = (get_ir_coefficient_read_sta() != 0) ? 1U : 0U;
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|PR|%d|%u|%d|%d|%d|%u|%d|%u|%u|%u|%d|%d|%d|%d|%d|%u|%d|%d|",
                     (int)(g_filter_alpha * 100.0f + 0.5f),
                     (unsigned int)g_filter_median_size,
                     (int)FMilli(g_filter_kalman_q),
                     (int)FMilli(g_filter_kalman_r),
                     (int)(g_filter_stable_thr * 10.0f + 0.5f),
                     (unsigned int)g_filter_stable_cnt,
                     (int)FMilli(get_temp_coeffi()),
                     (unsigned int)get_cal_gas_50ppm(),
                     (unsigned int)get_cal_gas_1000ppm(),
                     (unsigned int)get_pump_pwm(),
                     (int)(get_temp_float() * 10.0f + 0.5f),
                     (int)FMilli(get_ir_coefficient_X0()),
                     (int)FMilli(get_ir_coefficient_Y0()),
                     (int)FMilli(get_ir_coefficient_X1()),
                     (int)FMilli(get_ir_coefficient_Y1()),
                     (unsigned int)LinEn,
                     (int)(get_tec_over_th() * 100.0f + 0.5f),
                     (int)(get_tec_under_th() * 100.0f + 0.5f));
    {
        uint8_t i;
        for (i = 0U; i < 7U; i++)
        {
            switch (TxLen > 0 ? 1U : 0U)
            {
                case 1U:
                    TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                                      sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                                      "%d|", (int)FMilli(correction_50_ppm_data[i][0]));
                    break;
                default:
                    break;
            }
        }
        for (i = 0U; i < 7U; i++)
        {
            switch (TxLen > 0 ? 1U : 0U)
            {
                case 1U:
                    TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                                      sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                                      "%d|", (int)FMilli(correction_50_ppm_data[i][1]));
                    break;
                default:
                    break;
            }
        }
    }
    CrcSend(Dev, TxLen);
}

static void SendPrbError(rt_device_t Dev, uint8_t IsAck, const char *Reason)
{
    int TxLen;
    const char *Kind;
    const char *Why;

    Kind = (IsAck != 0U) ? "ACK" : "OK";
    Why = ((Reason != RT_NULL) && (Reason[0] != '\0')) ? Reason : "READ";
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|%s|PRB|ERR|%s|", Kind, Why);
    CrcSend(Dev, TxLen);
}

static const char *ProbeReadError(int Rc)
{
    return (Rc == -RT_ETIMEOUT) ? "TIMEOUT" : "READ";
}

static void SendPrbOk(rt_device_t Dev)
{
    IR_Handler_t *Ir50;
    uint16_t Filt50;
    uint16_t Lock50;
    uint8_t Model;
    int Rc;
    int TxLen;

    Ir50 = get_ir1_handler();
    if (Ir50 == RT_NULL)
    {
        rt_kprintf("[PRB] ir1 handler NULL\n");
        SendPrbError(Dev, 0U, "READ");
        return;
    }
    Rc = ir_reg_read_u16(Ir50, REG_ADD_CONC_FILTER, &Filt50);
    if (Rc != RT_EOK) { SendPrbError(Dev, 0U, ProbeReadError(Rc)); return; }
    Rc = ir_reg_read_u16(Ir50, REG_ADD_LOCKIN, &Lock50);
    if (Rc != RT_EOK) { SendPrbError(Dev, 0U, ProbeReadError(Rc)); return; }

    if ((Filt50 > 1U) || (Lock50 < 1U))
    {
        SendPrbError(Dev, 0U, "VERIFY");
        return;
    }
    Model = get_conc_model();
    if (Model > 3U)
    {
        Model = 0U;
    }
    /* H1_V8：第 3 字段 Conc_model（006A），0 Invert / 1 Poly */
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|PRB|%u|%u|%u|",
                     (unsigned int)Filt50, (unsigned int)Lock50,
                     (unsigned int)Model);
    CrcSend(Dev, TxLen);
}

static void SendPrbAck(rt_device_t Dev, uint16_t Filt, uint16_t Lock, uint8_t Model)
{
    int TxLen;

    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|PRB|%u|%u|%u|",
                     (unsigned int)Filt, (unsigned int)Lock,
                     (unsigned int)Model);
    CrcSend(Dev, TxLen);
}

static void HandlePrbSet(rt_device_t Dev, const char *Frame)
{
    int32_t B[3];
    IR_Handler_t *Ir;
    uint16_t VerifyFilt;
    uint16_t VerifyLock;
    uint8_t Model;
    uint8_t HasModel;
    int Rc;

    HasModel = 0U;
    Model = get_conc_model();
    memset(B, 0, sizeof(B));
    if (PackN(Frame, "SET|PRB|", B, 3U) != 0U)
    {
        HasModel = 1U;
    }
    else if (PackN(Frame, "SET|PRB|", B, 2U) == 0U)
    {
        SendPrbError(Dev, 1U, "ARG");
        return;
    }

    if (((B[0] != 0) && (B[0] != 1)) ||
        (B[1] < 1) || (B[1] > 65535))
    {
        SendPrbError(Dev, 1U, "ARG");
        return;
    }
    if (HasModel != 0U)
    {
        if (B[2] > 3)
        {
            SendPrbError(Dev, 1U, "ARG");
            return;
        }
        Model = (uint8_t)B[2];
    }

    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        rt_kprintf("[PRB] set: ir1 handler NULL\n");
        SendPrbError(Dev, 1U, "ARG");
        return;
    }

    Rc = ir_reg_write_u16(Ir, REG_ADD_CONC_FILTER, (uint16_t)B[0]);
    if (Rc != RT_EOK)
    {
        SendPrbError(Dev, 1U, (Rc == -RT_ETIMEOUT) ? "TIMEOUT" : "WRITE");
        return;
    }
    Rc = ir_reg_write_u16(Ir, REG_ADD_LOCKIN, (uint16_t)B[1]);
    if (Rc != RT_EOK)
    {
        SendPrbError(Dev, 1U, (Rc == -RT_ETIMEOUT) ? "TIMEOUT" : "WRITE");
        return;
    }
    Rc = ir_reg_read_u16(Ir, REG_ADD_CONC_FILTER, &VerifyFilt);
    if (Rc != RT_EOK)
    {
        SendPrbError(Dev, 1U, ProbeReadError(Rc));
        return;
    }
    Rc = ir_reg_read_u16(Ir, REG_ADD_LOCKIN, &VerifyLock);
    if (Rc != RT_EOK)
    {
        SendPrbError(Dev, 1U, ProbeReadError(Rc));
        return;
    }
    if ((VerifyFilt != (uint16_t)B[0]) || (VerifyLock != (uint16_t)B[1]))
    {
        SendPrbError(Dev, 1U, "VERIFY");
        return;
    }

    if (HasModel != 0U)
    {
        set_conc_model(Model);
        eeprom_i2c_write(CONC_MODEL_ADDR, &Model, 1);
        ir_probe_reset_span_reg();
        if (ir_probe_sync_conc_model(Ir) != RT_EOK)
        {
            SendPrbError(Dev, 1U, "WRITE");
            return;
        }
        (void)ir_probe_refresh_span(Ir);
    }
    else
    {
        Model = get_conc_model();
        if (Model > 3U)
        {
            Model = 0U;
        }
    }
    SendPrbAck(Dev, VerifyFilt, VerifyLock, Model);
}

static void SendBiasOk(rt_device_t Dev)
{
    IR_Handler_t *Ir;
    int TxLen;
    int16_t Dx100;

    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|BIAS|ERR|READ|");
        CrcSend(Dev, TxLen);
        return;
    }
    if (ir_probe_refresh_zero_bias(Ir) != RT_EOK)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|BIAS|ERR|READ|");
        CrcSend(Dev, TxLen);
        return;
    }
    Dx100 = ir_probe_get_zero_bias_x100();
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|BIAS|%d|", (int)Dx100);
    CrcSend(Dev, TxLen);
}

static void HandleBiasSet(rt_device_t Dev, const char *Frame)
{
    int32_t B[1];
    IR_Handler_t *Ir;
    int TxLen;
    int16_t Dx100;

    memset(B, 0, sizeof(B));
    if (PackN(Frame, "SET|BIAS|", B, 1U) == 0U)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|BIAS|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    if ((B[0] < -32768) || (B[0] > 32767))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|BIAS|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|BIAS|ERR|WRITE|");
        CrcSend(Dev, TxLen);
        return;
    }
    Dx100 = (int16_t)B[0];
    if (ir_probe_write_zero_bias(Ir, Dx100) != RT_EOK)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|BIAS|ERR|WRITE|");
        CrcSend(Dev, TxLen);
        return;
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|BIAS|%d|", (int)Dx100);
    CrcSend(Dev, TxLen);
}

static void SendFloorOk(rt_device_t Dev)
{
    int TxLen;
    uint16_t X100;

    X100 = (uint16_t)(get_disp_floor_ppm() * 100.0f + 0.5f);
    if (X100 > 10000U)
    {
        X100 = 10000U;
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|FLOOR|%u|", (unsigned int)X100);
    CrcSend(Dev, TxLen);
}

static void SendT0Ok(rt_device_t Dev)
{
    IR_Handler_t *Ir;
    int TxLen;
    int16_t T0x100;

    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|T0|ERR|READ|");
        CrcSend(Dev, TxLen);
        return;
    }
    if (ir_probe_refresh_fit_t0(Ir) != RT_EOK)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|T0|ERR|READ|");
        CrcSend(Dev, TxLen);
        return;
    }
    T0x100 = ir_probe_get_fit_t0_x100();
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|T0|%d|", (int)T0x100);
    CrcSend(Dev, TxLen);
}

static void HandleT0Set(rt_device_t Dev, const char *Frame)
{
    int32_t B[1];
    IR_Handler_t *Ir;
    int TxLen;
    int16_t T0x100;

    memset(B, 0, sizeof(B));
    if (PackN(Frame, "SET|T0|", B, 1U) == 0U)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|T0|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    /* ℃×100：-40.00～120.00 */
    if ((B[0] < -4000) || (B[0] > 12000))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|T0|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|T0|ERR|WRITE|");
        CrcSend(Dev, TxLen);
        return;
    }
    T0x100 = (int16_t)B[0];
    if (ir_probe_write_fit_t0(Ir, T0x100) != RT_EOK)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|T0|ERR|WRITE|");
        CrcSend(Dev, TxLen);
        return;
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|T0|%d|", (int)T0x100);
    CrcSend(Dev, TxLen);
}

#define CAL_PTC_ADDR    (0x00D0U)
#define CAL_REF_AMP     (0x0067U)
#define CAL_ACT_AMP     (0x0068U)

static const uint16_t s_cal_regs[] =
{
    0x0054U, 0x0065U, 0x0066U,
    0x006AU, 0x006BU, 0x006CU, 0x006DU, 0x006EU, 0x006FU, 0x0070U, 0x0071U,
    0x0072U, 0x0073U, 0x0074U, 0x0075U,
    0x00E0U, 0x00E1U, 0x00E2U, 0x00E3U,
    0x00E4U, 0x00E5U, 0x00E6U, 0x00E7U, 0x00E8U, 0x00E9U,
    0x00EAU, 0x00EBU, 0x00ECU, 0x00EDU, 0x00EEU, 0x00EFU
};

static uint8_t CalAllowed(uint16_t Addr)
{
    uint8_t i;

    for (i = 0U; i < (uint8_t)(sizeof(s_cal_regs) / sizeof(s_cal_regs[0])); i++)
    {
        if (s_cal_regs[i] == Addr)
        {
            return 1U;
        }
    }
    return 0U;
}

static uint16_t CalClampMs(uint16_t Ask)
{
    uint16_t ms;

    ms = Ask;
    if (ms < 500U)
    {
        ms = 1000U;
    }
    if (ms > 2000U)
    {
        ms = 2000U;
    }
    if (LoraMonitor.lora_config.Air_Speed != 7U)
    {
        if (ms < 2000U)
        {
            ms = 2000U;
        }
    }
    return ms;
}

static int CalReadReg(uint16_t Addr, uint16_t *Val)
{
    IR_Handler_t *Ir;
    int Rc;
    uint8_t Try;

    Ir = get_ir1_handler();
    if ((Ir == RT_NULL) || (Val == RT_NULL))
    {
        return -RT_ERROR;
    }
    Rc = -RT_ERROR;
    for (Try = 0U; (Try < 4U) && (Rc != RT_EOK); Try++)
    {
        Rc = ir_reg_read_u16(Ir, Addr, Val);
        if (Rc != RT_EOK)
        {
            rt_thread_mdelay(60);
        }
    }
    return Rc;
}

static void SendRgPack(rt_device_t Dev, const uint16_t *Addr, const uint16_t *Val,
                       const uint8_t *Miss, uint8_t N)
{
    int TxLen;
    uint8_t i;

    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|OK|RG|%u|", (unsigned int)N);
    for (i = 0U; (i < N) && (TxLen > 0); i++)
    {
        if (Miss[i] != 0U)
        {
            TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                              sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                              "%04X,MISS|", (unsigned int)Addr[i]);
        }
        else
        {
            TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                              sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                              "%04X,%u|", (unsigned int)Addr[i], (unsigned int)Val[i]);
        }
    }
    if (TxLen > 0)
    {
        CrcSend(Dev, TxLen);
    }
}

static void HandleCalCfg(rt_device_t Dev, const char *Frame)
{
    const char *P;
    uint16_t Ms;
    uint8_t Kind;
    int TxLen;
    char Ch;

    P = strstr(Frame, "UP|CAL|");
    if (P == RT_NULL)
    {
        return;
    }
    P += 7;
    if (strncmp(P, "OFF", 3) == 0)
    {
        G_LoraHost.Cal.Kind = 0U;
        G_LoraHost.Cal.PeriodMs = 0U;
        G_LoraHost.Cal.ElapsedMs = 0U;
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|CAL|OFF|");
        CrcSend(Dev, TxLen);
        return;
    }
    Ch = P[0];
    Kind = 0U;
    if (Ch == 'T')
    {
        Kind = 1U;
    }
    else if (Ch == 'A')
    {
        Kind = 2U;
    }
    else if (Ch == 'C')
    {
        Kind = 3U;
    }
    if ((Kind == 0U) || (P[1] != '|'))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|CAL|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    Ms = CalClampMs((uint16_t)atoi(&P[2]));
    G_LoraHost.Cal.Kind = Kind;
    G_LoraHost.Cal.PeriodMs = Ms;
    G_LoraHost.Cal.ElapsedMs = 0U;
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|CAL|%c|%u|", Ch, (unsigned int)Ms);
    CrcSend(Dev, TxLen);
}

static void SendCalFrame(rt_device_t Dev)
{
    IR_Handler_t *Ir;
    uint16_t Reg;
    int TxLen;
    int Ptc;
    int Amp0;
    int Amp1;
    int16_t Act;
    int16_t Tmod;
    float Scaled;
    char Ch;

    Ptc = 0;
    Amp0 = 0;
    Amp1 = 0;
    Tmod = 0;
    Act = (int16_t)(get_current_temp() * 10.0f);
    Ir = get_ir1_handler();
    if (Ir != RT_NULL)
    {
        /* 红外温度按 0.01℃ 上报，与设备温标 0.01 一致 */
        Scaled = Ir->obtained_val.module_Temp * 100.0f;
        if (Scaled >= 0.0f)
        {
            Scaled += 0.5f;
        }
        else
        {
            Scaled -= 0.5f;
        }
        Tmod = (int16_t)Scaled;
    }
    Ch = 'T';
    if (G_LoraHost.Cal.Kind == 2U)
    {
        Ch = 'A';
        if (CalReadReg(CAL_PTC_ADDR, &Reg) == RT_EOK)
        {
            Ptc = (int)Reg;
        }
        else
        {
            Ptc = -1;
        }
    }
    else if ((G_LoraHost.Cal.Kind == 3U) || (G_LoraHost.Cal.Kind == 1U))
    {
        Ch = (G_LoraHost.Cal.Kind == 3U) ? 'C' : 'T';
        if (CalReadReg(CAL_REF_AMP, &Reg) == RT_EOK)
        {
            Amp0 = (int)Reg;
        }
        else
        {
            Amp0 = -1;
        }
        if (CalReadReg(CAL_ACT_AMP, &Reg) == RT_EOK)
        {
            Amp1 = (int)Reg;
        }
        else
        {
            Amp1 = -1;
        }
        if (CalReadReg(CAL_PTC_ADDR, &Reg) == RT_EOK)
        {
            Ptc = (int)Reg;
        }
        else
        {
            Ptc = -1;
        }
    }
    G_LoraHost.Cal.Seq++;
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|UC|%c|%u|%d|%d|%d|%d|%d|%d|%d|",
                     Ch,
                     (unsigned int)G_LoraHost.Cal.Seq,
                     (int)G_LoraHost.Cal.SetX10,
                     (int)Act,
                     (Ch == 'A') ? Ptc : Amp0,
                     (Ch == 'A') ? 0 : Amp1,
                     (int)ConcSensorRawGet(),
                     (int)Tmod,
                     (int)Ptc);
    if (TxLen > 0)
    {
        CrcSend(Dev, TxLen);
    }
}

static void HandleRgRead(rt_device_t Dev, const char *Frame)
{
    const char *P;
    uint16_t Addr[4];
    uint16_t Val[4];
    uint8_t Miss[4];
    uint16_t Start;
    uint16_t Raw;
    uint32_t Sum;
    uint8_t N;
    uint8_t I;
    uint8_t Pack;
    uint8_t MissN;
    int TxLen;
    char *End;

    P = strstr(Frame, "RG|");
    if (P == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|RG|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    P += 3;
    if (strncmp(P, "ALL", 3) == 0)
    {
        /* 读表时停掉标定帧，避免和寄存器抢探头总线 */
        if (G_LoraHost.Cal.Kind != 0U)
        {
            G_LoraHost.Cal.Kind = 0U;
            rt_thread_mdelay(80);
        }
        Sum = 0U;
        MissN = 0U;
        Pack = 0U;
        N = (uint8_t)(sizeof(s_cal_regs) / sizeof(s_cal_regs[0]));
        for (I = 0U; I < N; I++)
        {
            Addr[Pack] = s_cal_regs[I];
            if (CalReadReg(s_cal_regs[I], &Raw) == RT_EOK)
            {
                Val[Pack] = Raw;
                Miss[Pack] = 0U;
                Sum += Raw;
            }
            else
            {
                Val[Pack] = 0U;
                Miss[Pack] = 1U;
                MissN++;
            }
            Pack++;
            if (Pack == 4U)
            {
                SendRgPack(Dev, Addr, Val, Miss, Pack);
                Pack = 0U;
            }
        }
        if (Pack != 0U)
        {
            SendRgPack(Dev, Addr, Val, Miss, Pack);
        }
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|RG|END|%lu|%u|",
                         (unsigned long)Sum, (unsigned int)MissN);
        CrcSend(Dev, TxLen);
        return;
    }
    Start = (uint16_t)strtoul(P, &End, 16);
    if ((End == P) || (*End != '|'))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|RG|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    N = (uint8_t)atoi(End + 1);
    if ((N < 1U) || (N > 4U))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|OK|RG|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    for (I = 0U; I < N; I++)
    {
        Addr[I] = (uint16_t)(Start + I);
        if (CalAllowed(Addr[I]) == 0U)
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|OK|RG|ERR|DENY|");
            CrcSend(Dev, TxLen);
            return;
        }
        if (CalReadReg(Addr[I], &Raw) == RT_EOK)
        {
            Val[I] = Raw;
            Miss[I] = 0U;
        }
        else
        {
            Val[I] = 0U;
            Miss[I] = 1U;
        }
    }
    SendRgPack(Dev, Addr, Val, Miss, N);
}

static uint8_t CalParsePair(const char **P, uint16_t *Addr, int32_t *Val)
{
    char *End;
    unsigned long A;

    if ((P == RT_NULL) || (*P == RT_NULL) || (**P == '\0'))
    {
        return 0U;
    }
    A = strtoul(*P, &End, 16);
    if ((End == *P) || (*End != ','))
    {
        return 0U;
    }
    *Addr = (uint16_t)A;
    *P = End + 1;
    *Val = (int32_t)strtol(*P, &End, 10);
    if (End == *P)
    {
        return 0U;
    }
    if (*End == '|')
    {
        End++;
    }
    *P = End;
    return 1U;
}

static void HandleRgWrite(rt_device_t Dev, const char *Frame)
{
    const char *P;
    uint16_t Addr[4];
    uint16_t Want[4];
    uint16_t GotArr[4];
    uint8_t N;
    uint8_t I;
    uint8_t FailI;
    int32_t Raw;
    int TxLen;
    IR_Handler_t *Ir;
    int Rc;

    P = strstr(Frame, "SET|RG|");
    if (P == RT_NULL)
    {
        return;
    }
    P += 7;
    N = (uint8_t)atoi(P);
    P = strchr(P, '|');
    if ((P == RT_NULL) || (N < 1U) || (N > 4U))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|RG|ERR|0000|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    P++;
    Ir = get_ir1_handler();
    if (Ir == RT_NULL)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|RG|ERR|0000|WRITE|");
        CrcSend(Dev, TxLen);
        return;
    }
    for (I = 0U; I < N; I++)
    {
        if (CalParsePair(&P, &Addr[I], &Raw) == 0U)
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|ACK|RG|ERR|0000|ARG|");
            CrcSend(Dev, TxLen);
            return;
        }
        if ((CalAllowed(Addr[I]) == 0U) || (Raw < -32768) || (Raw > 65535))
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|ACK|RG|ERR|%04X|DENY|", (unsigned int)Addr[I]);
            CrcSend(Dev, TxLen);
            return;
        }
        Want[I] = (uint16_t)Raw;
    }
    /* 寄存器表注4：先高16位再低16位，且中间不能插入测量读 */
    Rc = ir_reg_write_hold(Ir, Addr, Want, GotArr, N, &FailI);
    if (Rc == 1)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|RG|ERR|%04X|WRITE|", (unsigned int)Addr[FailI]);
        CrcSend(Dev, TxLen);
        return;
    }
    if (Rc != 0)
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|RG|ERR|%04X|VERIFY|%04X|",
                         (unsigned int)Addr[FailI], (unsigned int)GotArr[FailI]);
        CrcSend(Dev, TxLen);
        return;
    }
    for (I = 0U; I < N; I++)
    {
        Want[I] = GotArr[I];
    }
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|RG|%u|", (unsigned int)N);
    for (I = 0U; (I < N) && (TxLen > 0); I++)
    {
        TxLen += snprintf(&G_LoraHost.Io.TxBuf[TxLen],
                          sizeof(G_LoraHost.Io.TxBuf) - (size_t)TxLen,
                          "%04X,%u|", (unsigned int)Addr[I], (unsigned int)Want[I]);
    }
    if (TxLen > 0)
    {
        CrcSend(Dev, TxLen);
    }
}

static void HandleTecSet(rt_device_t Dev, const char *Frame)
{
    const char *P;
    int X10;
    int TxLen;

    P = strstr(Frame, "SET|TEC|");
    if (P == RT_NULL)
    {
        return;
    }
    P += 8;
    if (strncmp(P, "OFF", 3) == 0)
    {
        tec_user_set(0U);
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|TEC|OFF|");
        CrcSend(Dev, TxLen);
        return;
    }
    if (strncmp(P, "ON", 2) == 0)
    {
        tec_user_set(1U);
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|TEC|ON|");
        CrcSend(Dev, TxLen);
        return;
    }
    X10 = atoi(P);
    if ((X10 < 0) || (X10 > 600))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|TEC|ERR|ARG|");
        CrcSend(Dev, TxLen);
        return;
    }
    apply_tc1_setpoint((float)X10 / 10.0f);
    G_LoraHost.Cal.SetX10 = (int16_t)X10;
    TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                     "H1|ACK|TEC|%d|", X10);
    CrcSend(Dev, TxLen);
}

static void HandleSet(rt_device_t Dev, const char *Frame)
{
    const char *AckName;
    uint16_t Arg;
    int32_t Iarg;
    float Fv;
    int TxLen;

    AckName = "";
    Arg = 0U;
    Iarg = 0;
    Fv = 0.0f;
    if ((G_LoraHost.Cal.Kind != 0U) && (strstr(Frame, "SET|FLT|") != RT_NULL))
    {
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|FLT|ERR|CAL|");
        CrcSend(Dev, TxLen);
        return;
    }
    if (strstr(Frame, "SET|AIR|") != RT_NULL)
    {
        const char *Ap;
        int Air;
        int Rc;

        Ap = strstr(Frame, "SET|AIR|");
        Air = (Ap != RT_NULL) ? atoi(Ap + 8) : -1;
        if ((Air < 0) || (Air > 3))
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|ACK|AIR|ERR|ARG|");
            CrcSend(Dev, TxLen);
            return;
        }
        Rc = LoraAir_Stage((uint8_t)Air);
        if (Rc == -1)
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|ACK|AIR|ERR|CAL|");
            CrcSend(Dev, TxLen);
            return;
        }
        else if (Rc != 0)
        {
            TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                             "H1|ACK|AIR|ERR|WRITE|");
            CrcSend(Dev, TxLen);
            return;
        }
        TxLen = snprintf(G_LoraHost.Io.TxBuf, sizeof(G_LoraHost.Io.TxBuf),
                         "H1|ACK|AIR|%d|", Air);
        CrcSend(Dev, TxLen);
        LoraAir_Arm();
        return;
    }
    if (strstr(Frame, "SET|TEC|") != RT_NULL)
    {
        HandleTecSet(Dev, Frame);
        return;
    }
    if (strstr(Frame, "SET|RG|") != RT_NULL)
    {
        HandleRgWrite(Dev, Frame);
        return;
    }
    if (strstr(Frame, "SET|PRB|") != RT_NULL)
    {
        HandlePrbSet(Dev, Frame);
        return;
    }
    if (strstr(Frame, "SET|BIAS|") != RT_NULL)
    {
        HandleBiasSet(Dev, Frame);
        return;
    }
    if (strstr(Frame, "SET|T0|") != RT_NULL)
    {
        HandleT0Set(Dev, Frame);
        return;
    }
    {
        int32_t Buf[18];
        switch (PackN(Frame, "SET|FLT|", Buf, 6U) != 0U ? 1U : 0U)
        {
            case 1U:
                switch (ApplyFltPack(Buf) != 0U ? 1U : 0U)
                {
                    case 1U:
                        AckName = "FLT";
                        break;
                    default:
                        break;
                }
                break;
            default:
                break;
        }
        switch ((AckName[0] == '\0') && (PackN(Frame, "SET|PT|", Buf, 3U) != 0U) ? 1U : 0U)
        {
            case 1U:
                switch (ApplyPtPack(Buf) != 0U ? 1U : 0U)
                {
                    case 1U:
                        AckName = "PT";
                        break;
                    default:
                        break;
                }
                break;
            default:
                break;
        }
        switch ((AckName[0] == '\0') && (PackN(Frame, "SET|CAL|", Buf, 18U) != 0U) ? 1U : 0U)
        {
            case 1U:
                switch (ApplyCalPack(Buf) != 0U ? 1U : 0U)
                {
                    case 1U:
                        AckName = "CAL";
                        break;
                    default:
                        break;
                }
                break;
            default:
                break;
        }
        switch ((AckName[0] == '\0') && (PackN(Frame, "SET|LIN|", Buf, 4U) != 0U) ? 1U : 0U)
        {
            case 1U:
                switch (ApplyLinPack(Buf) != 0U ? 1U : 0U)
                {
                    case 1U:
                        AckName = "LIN";
                        break;
                    default:
                        break;
                }
                break;
            default:
                break;
        }
        switch ((AckName[0] == '\0') && (PackN(Frame, "SET|OTH|", Buf, 7U) != 0U) ? 1U : 0U)
        {
            case 1U:
                switch (ApplyOthPack(Buf) != 0U ? 1U : 0U)
                {
                    case 1U:
                        AckName = "OTH";
                        break;
                    default:
                        break;
                }
                break;
            default:
                break;
        }
    }
    switch ((AckName[0] == '\0') && (ParseCmdArg(Frame, "SET|WARN", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 1U) && (Arg <= 1000U) ? 1U : 0U)
            {
                case 1U:
                    set_warning_val(Arg);
                    WarnSave(Arg);
                    AckName = "WARN";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|FLOOR", 0, 10000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_disp_floor_ppm((float)Iarg / 100.0f);
            FloorSave((uint16_t)Iarg);
            AckName = "FLOOR";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|ALPHA", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch (Arg <= 100U ? 1U : 0U)
            {
                case 1U:
                    g_filter_alpha = (float)Arg / 100.0f;
                    AckName = "ALPHA";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|WIN", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            g_filter_median_size = WinOdd(Arg);
            AckName = "WIN";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|KQ", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 1U) && (Arg <= 1000U) ? 1U : 0U)
            {
                case 1U:
                    Fv = (float)Arg / 1000.0f;
                    g_filter_kalman_q = Fv;
                    AckName = "KQ";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|KR", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 1U) && (Arg <= 1000U) ? 1U : 0U)
            {
                case 1U:
                    Fv = (float)Arg / 1000.0f;
                    g_filter_kalman_r = Fv;
                    AckName = "KR";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|THR", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 1U) && (Arg <= 100U) ? 1U : 0U)
            {
                case 1U:
                    Fv = (float)Arg / 10.0f;
                    g_filter_stable_thr = Fv;
                    AckName = "THR";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|STABN", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            switch ((Arg >= 1U) && (Arg <= 20U) ? 1U : 0U)
            {
                case 1U:
                    g_filter_stable_cnt = (uint8_t)Arg;
                    AckName = "STABN";
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|SAVE", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            save_filter_params();
            AckName = "SAVE";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|X0", -10000000, 10000000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_ir_coefficient_X0((float)Iarg / 1000.0f);
            LinSync();
            LinBump();
            AckName = "X0";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|Y0", -10000000, 10000000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_ir_coefficient_Y0((float)Iarg / 1000.0f);
            LinSync();
            LinBump();
            AckName = "Y0";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|X1", -10000000, 10000000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_ir_coefficient_X1((float)Iarg / 1000.0f);
            LinSync();
            LinBump();
            AckName = "X1";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|Y1", -10000000, 10000000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_ir_coefficient_Y1((float)Iarg / 1000.0f);
            LinSync();
            LinBump();
            AckName = "Y1";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|TCO", -100000, 100000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_temp_coeffi((float)Iarg / 1000.0f);
            AckName = "TCO";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|GAS50", 0, 1200, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_cal_gas_50ppm((uint16_t)Iarg);
            AckName = "GAS50";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|GAS1000", 0, 5000, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_cal_gas_1000ppm((uint16_t)Iarg);
            AckName = "GAS1000";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|PWM", 0, 100, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_pump_pwm((uint8_t)Iarg);
            AckName = "PWM";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|SETT", 0, 800, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_temp((float)Iarg / 10.0f);
            AckName = "SETT";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|TOV", 10, 500, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_tec_over_th((float)Iarg / 100.0f);
            AckName = "TOV";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (TakeI32(Frame, "SET|TUN", 10, 500, &Iarg) != 0U) ? 1U : 0U)
    {
        case 1U:
            set_tec_under_th((float)Iarg / 100.0f);
            AckName = "TUN";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|SAVELIN", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            LinSave();
            AckName = "SAVELIN";
            break;
        default:
            break;
    }
    switch ((AckName[0] == '\0') &&
            (ParseCmdArg(Frame, "SET|SAVEOTH", &Arg) != 0U) ? 1U : 0U)
    {
        case 1U:
            OthSave();
            AckName = "SAVEOTH";
            break;
        default:
            break;
    }
    SendAck(Dev, AckName);
}

static void HandleUpCfg(rt_device_t Dev, uint8_t On, uint16_t Ms)
{
    uint16_t Period;

    Period = Ms;
    switch (On)
    {
        case 1U:
            switch ((Period < LORA_HOST_UP_MS_MIN) ? 1U : 0U)
            {
                case 1U:
                    Period = LORA_HOST_UP_MS_MIN;
                    break;
                default:
                    break;
            }
            switch ((Period > LORA_HOST_UP_MS_MAX) ? 1U : 0U)
            {
                case 1U:
                    Period = LORA_HOST_UP_MS_MAX;
                    break;
                default:
                    break;
            }
            G_LoraHost.Up.Enable = 1U;
            G_LoraHost.Up.PeriodMs = Period;
            G_LoraHost.Up.ElapsedMs = 0U;
            SendAck(Dev, "UPON");
            rt_kprintf("[LoraHost] UP ON %u ms\n", (unsigned int)Period);
            break;
        default:
            G_LoraHost.Up.Enable = 0U;
            G_LoraHost.Up.PeriodMs = 0U;
            G_LoraHost.Up.ElapsedMs = 0U;
            SendAck(Dev, "UPOFF");
            rt_kprintf("[LoraHost] UP OFF\n");
            break;
    }
}

static void HostUpTick(rt_device_t Dev, uint16_t StepMs)
{
            switch ((G_LoraHost.Cal.Kind == 0U) &&
                    (G_LoraHost.Up.Enable != 0U) &&
                    (G_LoraHost.Up.PeriodMs > 0U) ? 1U : 0U)
    {
        case 1U:
            G_LoraHost.Up.ElapsedMs =
                (uint16_t)(G_LoraHost.Up.ElapsedMs + StepMs);
            switch ((G_LoraHost.Up.ElapsedMs >= G_LoraHost.Up.PeriodMs) ? 1U : 0U)
            {
                case 1U:
                    G_LoraHost.Up.ElapsedMs = 0U;
                    SendUpFrame(Dev);
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
    switch ((G_LoraHost.Cal.Kind != 0U) && (G_LoraHost.Cal.PeriodMs > 0U) ? 1U : 0U)
    {
        case 1U:
            G_LoraHost.Cal.ElapsedMs =
                (uint16_t)(G_LoraHost.Cal.ElapsedMs + StepMs);
            switch ((G_LoraHost.Cal.ElapsedMs >= G_LoraHost.Cal.PeriodMs) ? 1U : 0U)
            {
                case 1U:
                    G_LoraHost.Cal.ElapsedMs = 0U;
                    SendCalFrame(Dev);
                    break;
                default:
                    break;
            }
            break;
        default:
            break;
    }
}

static void HandleH1(rt_device_t Dev, const char *Frame)
{
    uint8_t Kind;
    uint16_t Seq;
    uint16_t UpMs;

    Kind = ClasH1(Frame, &Seq, &UpMs);
    switch (Kind)
    {
        case 1U:
            SendFullOk(Dev, Seq);
            break;
        case 2U:
            SendFastOk(Dev, Seq);
            break;
        case 3U:
            HandleUpCfg(Dev, 1U, UpMs);
            break;
        case 4U:
            HandleUpCfg(Dev, 0U, 0U);
            break;
        case 5U:
            HandleCmd(Dev, Frame);
            break;
        case 6U:
            SendStOk(Dev);
            break;
        case 7U:
            SendPipeOk(Dev, Seq);
            break;
        case 8U:
            HandleSet(Dev, Frame);
            break;
        case 9U:
            SendPrOk(Dev);
            break;
        case 10U:
            SendPrbOk(Dev);
            break;
        case 11U:
            SendBiasOk(Dev);
            break;
        case 12U:
            SendFloorOk(Dev);
            break;
        case 13U:
            SendT0Ok(Dev);
            break;
        case 14U:
            HandleRgRead(Dev, Frame);
            break;
        case 15U:
            HandleCalCfg(Dev, Frame);
            break;
        default:
            rt_kprintf("[LoraHost] H1 unknown\n");
            break;
    }
}

static void ProcessFrame(rt_device_t Dev, const char *Frame)
{
    char Clean[HOST_RX_BUF_SZ];
    uint16_t I;
    uint16_t J;

    I = 0U;
    J = 0U;
    while ((Frame[I] != '\0') && (J < (HOST_RX_BUF_SZ - 1U)))
    {
        switch ((Frame[I] == '\r') || (Frame[I] == '\n') ? 1U : 0U)
        {
            case 1U:
                break;
            default:
                Clean[J] = Frame[I];
                J++;
                break;
        }
        I++;
    }
    Clean[J] = '\0';

    switch ((strncmp(Clean, "H1|", 3) == 0) ? 1U : 0U)
    {
        case 1U:
            G_LoraHost.Link.LastProto = LORA_HOST_PROTO_H1;
            HostLinkSeen();
            HandleH1(Dev, Clean);
            break;
        default:
            switch ((strncmp(Clean, ":CIEP", 5) == 0) ? 1U : 0U)
            {
                case 1U:
                    (void)is_lora_ready(500U);
                    HostLinkSeen();
                    send_data(Dev, &LoraMonitor);
                    rt_kprintf("[LoraHost] CIEP via STX ok\n");
                    break;
                default:
                    rt_kprintf("[LoraHost] ignore:[%s]\n", Clean);
                    break;
            }
            break;
    }
}
