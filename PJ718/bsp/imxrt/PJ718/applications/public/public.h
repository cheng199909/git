#ifndef _PUBLIC_H
#define _PUBLIC_H

#include "rtc.h"
#include <rtthread.h>
#include <rtdevice.h>
#include "multilanguage.h" 
#include "IR-SF6.h"
#include "ff.h"


/*???*/
typedef struct table_t
{
    unsigned char ch;
    uint8_t hex_val;
} str_to_hex_t;


typedef enum
{
		display_page,
	  language_page,
	  device_page,
	  date_page,
	  lora_page,
}setting_page_index;


enum 
{
			_50ppm_cal,
			_1000ppm_cal,
			_null_specified,
};



extern  const char* measurement_item[][3];


typedef union
{
    uint8_t data[4];
    float  val;
}union_float_t; 



typedef struct scale_data 
{
	float temp[1000];
	float fs_data[15];
	float fac;
	int len;
	float MAX;
	float min;
	float delta;
	int time_cnt;
	int update_time;
}SCALE_DATA_T;

int parse_csv(FIL *fp, float data[][2], int *line);
double calculateAverage(double arr[], int size);
rt_sem_t get_write_file_msg_sem(void);
rt_bool_t get_standby_sec(uint16_t stanby_time,uint8_t val);
void rt_hw_us_delay(rt_uint32_t us);
uint16_t Get_decimal(double dt,uint8_t deci);
set_time_t* get_set_time(void);
void Sort_Float(int* src, uint16_t len);
void sort_float(float* src, uint16_t len);
void set_floatrate(float val);
float get_set_flowrate_point(void);
float get_flow_volt(void);
float flow_from_volt(float volt);
void flow_coeff_get(float *a, float *b, float *c, float *d);
void flow_coeff_set(float a, float b, float c, float d);
void flow_coeff_save(void);
void flow_coeff_load(void);
uint8_t get_flow_cc_x100(void);
void set_flow_cc_x100(uint8_t v);
void flow_cc_save(void);
void flow_cc_load(void);
void flow_cc_on_unit(uint8_t unit);
uint8_t flow_cc_is_hold(void);
uint8_t flow_cc_saved_pwm(void);
void flow_cc_set_saved_pwm(uint8_t pwm);
double safe_strtod(const char *input, double default_value);
int safe_atoi(const char *str, uint8_t *result,uint16_t* res);
uint32_t strhex_to_Dec(const char *str);
uint32_t strHex_to_Dec(const char *str);
uint8_t dec_hex(uint8_t n);
void hex_ascii(char*src, char* des, uint8_t len);
void ascii_hex(const char*src, char* des, size_t des_size);
void dec_strhex(uint16_t val, char*buff);
void dec_strdec(uint16_t val, char* buff);
uint32_t strhex_to_dec(const char *str);
void Device_type_strhex_to_str(const char *src, char *des,int size);
void unique_id_transfer(const char*src, char*des,int size);
void version_strhex_to_str(const char *src, char *des,int size);
void get_ascii_reading_data_based_on_sensor_fraction(struct IR_tag * ir_obj,char* buff);	
void get_ascii_reading_data_based_on_sensor_fraction2(struct IR_tag * ir_obj,char* compensated,char* original);

// ==================== Filter params (global) ====================
extern float g_filter_alpha;            /* 1st order LPF alpha (0.00~1.00) */
extern uint8_t g_filter_median_size;    /* median window size (3~11) */
extern float g_filter_kalman_q;         /* Kalman Q */
extern float g_filter_kalman_r;         /* Kalman R */
extern float g_filter_stable_thr;       /* |快-滤| 单阈值：>Thr快跟，连续N拍<=Thr回滤波 */
extern uint8_t g_filter_stable_cnt;     /* StableN: 连续低于阈值拍数，默认3 */
extern float g_filter_conc_k;           /* 浓度 dec×K，默认0.01 */
extern float g_filter_temp_k;           /* 红外温 dec×K，默认0.1 */
extern uint8_t g_filter_lockin;          /* 50ppm 锁相周期，1~6 */
/* 精准档：1=死区锁定；0=一阶+快跟 */
extern uint8_t g_filter_dz_en;
extern float g_filter_dz_thr;           /* 精准档累积和门槛 h，ppm，默认 0.45 */
extern float g_filter_dz_jump;          /* 差大于此值立刻跟随，ppm，默认 1.0 */
extern float g_filter_dz_band;          /* 差小于此值进中值窗，ppm，默认 0.3 */
extern uint8_t g_filter_dz_n;           /* 精准档滑动窗长度，默认 11，范围 3~21 */
extern uint8_t g_filter_dz_need;        /* 进锁/解锁连续拍数，默认 2 */
extern uint8_t g_mode_sel_sec;          /* 模式页自动进入秒，5~120，默认 30 */
extern uint8_t g_warmup_sec;            /* 预热加热秒，10~180，默认 80 */
extern uint8_t g_soak_sec;              /* 预热结束后静默等待秒，5~180，默认 120 */

// ==================== Filter params EEPROM addr ====================
/* Avoid LIGHT_STA(0x60); use 0xE4.. */
#define FILTER_ALPHA_ADDR           0xE4    /* 4-byte float */
#define FILTER_MEDIAN_ADDR          0xE8    /* 1-byte uint8_t */
#define FILTER_KALMAN_Q_ADDR        0xE9    /* 4-byte float */
#define FILTER_KALMAN_R_ADDR        0xED    /* 4-byte float */
#define FILTER_LOCKIN_ADDR          0xF0    /* 1-byte uint8 */
#define FILTER_STABLE_THR_ADDR      0xFA    /* 2-byte uint16 x100 */
#define FILTER_STABLE_CNT_ADDR      0xFE    /* 1-byte uint8_t */
#define FILTER_CONC_K_ADDR          0xFC    /* 2-byte uint16 x10000 */
#define FILTER_TEMP_K_ADDR          0xFF    /* 1-byte uint8 x100 */
#define FILTER_DZ_EN_ADDR           0xE1    /* 1-byte：精准档死区试验开关 */
#define FILTER_DZ_THR_ADDR          0xE2    /* 2-byte uint16，ppm×100 */
#define FILTER_DZ_JUMP_ADDR         0xBA    /* 2-byte uint16，跳变门槛 ppm×100 */
#define FILTER_DZ_BAND_ADDR         0xBC    /* 2-byte uint16，稳定门槛 ppm×100 */
#define FILTER_DZ_N_ADDR            0xBE    /* 1-byte：滑动中值窗长度 */

// ==================== Filter load/save ====================
void load_filter_params(void);
void save_filter_params(void);
void save_timing_secs(void);

/* 1000ppm probe scaling. Index order matches the Scale page dropdowns. */
#define IR2_CONC_SCALE_0001     0U
#define IR2_CONC_SCALE_001      1U
#define IR2_CONC_SCALE_01       2U
#define IR2_CONC_SCALE_1        3U
#define IR2_CONC_SCALE_AUTO     4U
#define IR2_TEMP_SCALE_001      0U
#define IR2_TEMP_SCALE_01       1U
uint8_t ir2_conc_scale_get(void);
uint8_t ir2_temp_scale_get(void);
rt_err_t ir2_scale_save(uint8_t conc_idx, uint8_t temp_idx);
float ir2_conc_scale_value(uint8_t idx, float reported);
const char *ir2_conc_scale_fmt(uint8_t idx);
float ir2_temp_scale_value(uint8_t idx);

/* 50ppm probe PWM half period. 0 means never configured. */
#define IR1_PWM_TICK_MIN        12U
#define IR1_PWM_TICK_MAX        100U
uint8_t ir1_pwm_tick_get(void);
rt_err_t ir1_pwm_tick_save(uint8_t tick);

/* Per-mode probe settings: 0 Quick, 1 Std, 2 Prec. */
#define MODE_REG_CNT            3U
uint8_t mode_reg_en_get(void);
uint8_t mode_reg_lockin_get(uint8_t mode);
uint8_t mode_reg_pwm_get(uint8_t mode);
rt_err_t mode_reg_save(uint8_t en, const uint8_t *lockin, const uint8_t *pwm);
#endif
