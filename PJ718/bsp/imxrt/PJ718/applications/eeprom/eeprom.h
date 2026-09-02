#ifndef _EEPROM_H
#define _EEPROM_H
#include <rtthread.h>


/***EEPROM I2C地址***/
#define EEP_ADDR              0xA0    //从设备芯片地址


/**各参数在EEPROM中保存起始位置**/
#define IR50PPM_ADDR 	        0x00
#define IR1000PPM_ADDR        0x08
#define LCD_BRIGHTNESS_ADDR   0x10 
#define SET_FLOWRATE_ADDR     0x18
#define PUMP_PWM_ADDR         0x1B
#define LANGUAGE_ADDR         0x20
#define THEME_ADDR            0x22

#define GAS_TYPE_ADDR         0x28
#define LCD_STANDBY_TIME      0x30
#define LCD_STANDBY_STA       0x38
#define WARNING_STA           0x40
#define WARNING_VAL           0x48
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
#define FILTER_LOCKIN_ADDR        0xF0
#define FILTER_STABLE_THR_ADDR    0xFA
#define FILTER_STABLE_CNT_ADDR    0xFE
#define FILTER_CONC_K_ADDR        0xFC
#define FILTER_TEMP_K_ADDR        0xFF

#define SET_TEMP              0x95
#define MODE_ADDR             0xA6
#define COEFFI                0x83
#define IR_TEMP_CORR_ADDR     0x87
#define IR_TEMP_COEFFI_ADDR   0x89
#define AUTO_ZERO_WARMUP_ADDR 0xF1
#define TEC_OVER_TH_ADDR      0xF2
#define TEC_UNDER_TH_ADDR     0xF6

extern  char model[32];
extern  char sn[32]; 

rt_err_t eeprom_i2c_read(rt_uint8_t read_addr, rt_uint32_t len, rt_uint8_t *buf);
rt_err_t eeprom_i2c_write(rt_uint8_t write_addr, rt_uint8_t *data, rt_uint32_t data_len);
int i2c_eeprom(void);

#endif
