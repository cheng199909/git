#ifndef _EEPROM_H
#define _EEPROM_H
#include <rtthread.h>


/***EEPROM I2C地址***/
#define EEP_ADDR              0xA0    //从设备芯片地址


/**各参数在EEPROM中保存起始位置**/
#define IR50PPM_ADDR 	        0x00
#define IR1000PPM_ADDR        0x08
/* 0x0A magic, 0x0B 1000ppm conc scale index, 0x0C 1000ppm temp scale index */
#define IR2_SCALE_ADDR        0x0A
#define IR2_SCALE_MAGIC       0xA8
/* 0x0D magic, 0x0E 50ppm probe PWM half period (reg 0x0064) in ticks */
#define IR1_PWM_ADDR          0x0D
#define IR1_PWM_MAGIC         0xA9
/* 0x12 magic, 0x13 enable, 0x14..0x16 lock-in and 0x17..0x19 PWM tick
 * for Quick, Std and Prec. */
#define MODE_REG_ADDR         0x12
#define MODE_REG_MAGIC        0xAA
#define LCD_BRIGHTNESS_ADDR   0x10 
#define SET_FLOWRATE_ADDR     0x18
#define PUMP_PWM_ADDR         0x1B
#define LANGUAGE_ADDR         0x20
#define THEME_ADDR            0x22

#define GAS_TYPE_ADDR         0x28
/* 流量计三次式，int16×10000。0x29 起 a、b，0x31 起 c、d，0x35=0xA7 表示已保存 */
#define FLOW_AB_ADDR          0x29
#define FLOW_CD_ADDR          0x31
#define FLOW_MAGIC_ADDR       0x35
#define FLOW_MAGIC            0xA7
/* cc/s 目标流量：0.01 L/min，空白或非法时按 10 = 0.10 L/min */
#define FLOW_CC_ADDR          0x36
#define LCD_STANDBY_TIME      0x30
#define LCD_STANDBY_STA       0x38
#define WARNING_STA           0x40
#define WARNING_VAL           0x48
/* 漏率报警：uint16，cc/s × 1e7。空白按 100 = 1E-5 cc/s */
#define WARNING_CC_VAL        0x4A
#define VIBRATION_STA         0x50
#define MODIFIED_FLAG         0x55
#define BEEP_STA              0x58

#define LIGHT_STA             0x60
#define CAL_GAS_50            0x68
#define CAL_GAS_1000          0x70
#define BAT_ACR               0x78
#define DEV_POWER_OFF_TIME    0x7F
#define DEV_POWER_OFF_STA     0x80
#define PEAK_SW               0x88
#define BAT_VOL               0x8f
#define LORA_WRITE_FLAG       0x90
#define LORA_CONFIG_ADDR      0xa0
#define LOW_BAT_THRESHOLD     0xb0
#define SC_TC_TYPE            0xb4
#define SN_ADDR               0xd0
#define MODEL_ADDR            0xc0
#define MODEL_SN_FLAG         0xe0

/* 滤波参数区，与 public.h 中 FILTER_*_ADDR 保持一致 */
#define FILTER_ALPHA_ADDR         0xE4
#define FILTER_MEDIAN_ADDR        0xE8
#define FILTER_KALMAN_Q_ADDR      0xE9
#define FILTER_KALMAN_R_ADDR      0xED
/* 0xEE 魔数 0xA5，0xEF：1=上次 Host 开，0=关。开机按此恢复，勿再写 Kalman R */
#define LORA_HOST_MODE_ADDR       0xEE
#define FILTER_LOCKIN_ADDR        0xF0
#define FILTER_STABLE_THR_ADDR    0xFA
#define FILTER_STABLE_CNT_ADDR    0xFE
#define FILTER_CONC_K_ADDR        0xFC
#define FILTER_TEMP_K_ADDR        0xFF
#define FILTER_DZ_EN_ADDR         0xE1
#define FILTER_DZ_THR_ADDR        0xE2
#define FILTER_DZ_JUMP_ADDR       0xBA
#define FILTER_DZ_BAND_ADDR       0xBC
#define FILTER_DZ_N_ADDR          0xBE

#define SET_TEMP              0x95
#define MODE_ADDR             0xA6
#define COEFFI                0x83
#define IR_TEMP_CORR_ADDR     0x87  /* 现作 Conc_model：0反演 1拟合 */
#define CONC_MODEL_ADDR       IR_TEMP_CORR_ADDR
#define IR_TEMP_COEFFI_ADDR   0x89
#define AUTO_ZERO_WARMUP_ADDR 0xF1
#define TEC_OVER_TH_ADDR      0xF2
#define TEC_UNDER_TH_ADDR     0xF6
/* 显示门限：uint16，ppm×100；默认 20=0.2ppm；低于此值屏幕/峰值/报警/上报按 0 */
#define DISP_FLOOR_ADDR       0xB8
/* TEC 用户开关：1 开，0 关。空白(0xFF)按关，避免一开机就加热 */
#define TEC_SW_ADDR           0xB6
/* 无线地址组 0..3。空白按第 1 组 16/16 */
#define AIR_GROUP_ADDR        0xB7

extern  char model[32];
extern  char sn[32]; 

rt_err_t eeprom_i2c_read(rt_uint8_t read_addr, rt_uint32_t len, rt_uint8_t *buf);
rt_err_t eeprom_i2c_write(rt_uint8_t write_addr, rt_uint8_t *data, rt_uint32_t data_len);
int i2c_eeprom(void);
#define MODEL_SN_MAX_LEN      15
rt_err_t eeprom_save_model_sn(const char *new_model, const char *new_sn);

#endif
