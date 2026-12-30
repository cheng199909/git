/*
 * Change Logs:
 * Date           Author       Notes
 * 2026-08-06     agent      LoRa host link — H1 快照协议
 * 2026-08-07     agent      H1_V4: 快读/序号/主动上报
 * 2026-08-12     agent      H1_V5: ST/LOCK/GOTO/PEAK/MODE/BRIGHT
 * 2026-08-13     agent      LastScr 跟随本地切页；GOTO 由常驻 UI 定时器处理
 * 2026-08-20     agent      H1_V6: SET 打包 FLT/LIN/CAL/OTH；PR 带 7 点
 * 2026-08-31     agent      H1_V7: 50ppm 探头 0065/0066 读取、写入和回读校验
 */

#ifndef LORA_HOST_LINK_H
#define LORA_HOST_LINK_H

#include <stdint.h>
#include <rtthread.h>

#ifdef __cplusplus
extern "C" {
#endif

/* ==================== 区域：类型定义 ==================== */

typedef enum
{
    LORA_LINK_LEGACY = 0,
    LORA_LINK_HOST   = 1
} t_LoraLinkMode;

typedef enum
{
    LORA_HOST_PROTO_NONE = 0,
    LORA_HOST_PROTO_H1   = 1
} t_LoraHostProto;

/*
 * H1_V7 主机协议（STX 外壳同 CIEP）
 *
 * 全量读:
 *   请求: H1|RD  或  H1|RD|F|<seq>
 *   应答: H1|OK|F|<seq>|v0..v16|<CRC16>
 *
 * 快读:
 *   请求: H1|RD|C  或  H1|RD|C|<seq>
 *   应答: H1|OK|C|<seq>|raw|disp|peak|temp|bat|warn|<CRC16>
 *
 * 数据链路:
 *   请求: H1|RD|P  或  H1|RD|P|<seq>
 *   应答: H1|OK|P|<seq>|hex|dec|fu*10000|phys*100|lin*100|med*100|iir*100|kal*100|disp*100|
 *         mode|alpha*100|win|stab|n|lin[n]|med[n]|sort[n]|<CRC16>
 *         lin=线性灌窗(旧→新) med=中值历史 sort=本拍排序窗
 * 状态:
 *   请求: H1|ST
 *   应答: H1|OK|ST|scr|tab|meas|range|warn|bat|lock|bright|peak|mode|warnVal|alpha*100|win|<CRC16>
 *
 * 主动上报:
 *   开启: H1|UP|ON|<period_ms>
 *   关闭: H1|UP|OFF
 *
 * 控制:
 *   H1|CMD|ZERO|M1|M0|CLRP|R50|R1000
 *   H1|CMD|LOCK|<0|1>
 *   H1|CMD|GOTO|<2..6>
 *   H1|CMD|PEAK|<0|1>
 *   H1|CMD|MODE|<0|1|2>
 *   H1|CMD|BRIGHT|<0..100>
 *
 * 改参:
 *   H1|SET|FLT|α*100|win|Q*1000|R*1000|thr*10|N
 *   H1|SET|LIN|X0*1000|Y0*1000|X1*1000|Y1*1000
 *   H1|SET|PT|i|std*1000|real*1000   (i=0..6，短包七点)
 *   H1|SET|CAL|std0..6*1000|real0..6*1000|X0|Y0|X1|Y1  (长包，易被 LoRa 截断)
 *   H1|SET|OTH|TCO*1000|GAS50|GAS1000|PWM|SETT*10|TOV*100|TUN*100
 *   旧单键 SET|WARN|ALPHA|... 仍可用
 *
 * 参数读:
 *   请求: H1|PR
 *   应答: H1|OK|PR|a100|win|kq*1000|kr*1000|thr*10|stabn|tco*1000|g50|g1000|pwm|sett*10|
 *         x0*1000|y0*1000|x1*1000|y1*1000|linEn|tecO*100|tecU*100|std0..6*1000|real0..6*1000|<CRC16>
 *
 * 探头参数:
 *   请求: H1|PRB
 *   应答: H1|OK|PRB|filt50|lock50|<CRC16>
 *   写入: H1|SET|PRB|<filt:0|1>|<lock:1..65535>
 *   应答: H1|ACK|PRB|filt|lock|<CRC16>
 *
 * CRC = 前面整段(含末尾|)的字节累加 Sum16，4位大写HEX
 *
 * 无线标定（探头已装在机内）:
 *   H1|UP|CAL|T|A|C|<ms>  周期采样，应答 H1|ACK|CAL|<T|A|C>|<ms>|
 *   H1|UP|CAL|OFF
 *   上报 H1|UC|<T|A|C>|<seq>|<set×10>|<act×10>|<a>|<b>|<raw×100>|<tmod×100>|
 *     T: a=b=0；A: a=PTC 00D0（失败 -1）；C: a=0067 b=0068（失败 -1）
 *   H1|RG|<addr>|<n>  n=1..4，白名单且连续
 *   H1|RG|ALL         31 个标定寄存器，每包最多 4 个，末帧 H1|OK|RG|END|<sum>|<miss>|
 *   H1|SET|RG|<n>|<addr>,<val>|...  写后回读，应答 H1|ACK|RG|<n>|... 或 ERR|addr|WRITE|VERIFY|DENY
 *   H1|SET|TEC|<℃×10>  0..600，只改设定温度
 *   H1|SET|TEC|ON|OFF  控温开关，掉电记住。OFF 时不加热
 * 标定上报打开时忽略 H1|SET|FLT，且不再发普通 H1|UP。
 */

#define LORA_HOST_CMD_ZERO             (0x0001U)
#define LORA_HOST_CMD_MEAS_ON          (0x0002U)
#define LORA_HOST_CMD_MEAS_OFF         (0x0003U)
#define LORA_HOST_CMD_CLR_PEAK         (0x0004U)
#define LORA_HOST_CMD_RANGE_50         (0x0005U)
#define LORA_HOST_CMD_RANGE_1000       (0x0006U)
#define LORA_HOST_CMD_LOCK             (0x0007U)
#define LORA_HOST_CMD_GOTO             (0x0008U)
#define LORA_HOST_CMD_PEAK             (0x0009U)
#define LORA_HOST_CMD_MODE             (0x000AU)
#define LORA_HOST_CMD_BRIGHT           (0x000BU)

#define LORA_HOST_SNAP_CNT             (17U)
#define LORA_HOST_FAST_CNT             (6U)
#define LORA_HOST_UP_MS_MIN            (200U)
#define LORA_HOST_UP_MS_MAX            (10000U)

/* ==================== 区域：外部接口 ==================== */

void LoraHost_Enter(void);
void LoraHost_Exit(void);
/* LoRa 配置完成后、任务启动前调用：按 EEPROM 恢复上次 Host/Legacy */
void LoraHost_Restore(void);
/* 0..3：16/16、17/17、18/18、19/19。标定采样中返回 -1 */
int LoraAir_Apply(uint8_t idx);
int LoraAir_Stage(uint8_t idx);
void LoraAir_Arm(void);
uint8_t LoraAir_Get(void);
void LoraAir_LoadRam(void);
t_LoraLinkMode LoraHost_GetMode(void);
/* 1=正在改 A39 寄存器，LoRa 任务勿读 uart6 */
uint8_t LoraHost_CfgBusy(void);
void LoraHost_Poll(void);

/* UI 线程调用：取出挂起的切屏请求，1=有请求 */
uint8_t LoraHost_PopGoto(uint8_t *Scr);

/* UI 线程调用：远程改标定后刷新 Screen4 文本框，1=需要刷新 */
uint8_t LoraHost_PopCal(void);

/* UI 线程：刷新 Filter 页数字 */
uint8_t LoraHost_PopFlt(void);

/* UI 线程：刷新其它参数并下发设定温 */
uint8_t LoraHost_PopOth(void);

/* UI 线程调用：同步当前页面到 ST.scr（1..7） */
void LoraHost_SetScr(uint8_t Scr);

#ifdef __cplusplus
}
#endif

#endif /* LORA_HOST_LINK_H */
