#ifndef _PARAMETER_H
#define _PARAMETER_H
#include <stdint.h>
#include <rtthread.h>
#include "public.h"

#define USING_1000PPM 1
#define ON  1
#define OFF 0

/* 1=旧控温(开机 env+1 / Auto 跟当前温)；0=新控温(开机40℃，到位+原始有效后定标) */
#ifndef USE_LEGACY_TEMP_CTRL
#define USE_LEGACY_TEMP_CTRL  0
#endif

/* 开机预设温度：到这个温度就结束加热。默认 38℃，允许 20～50℃ */
#define PRESET_TEMP_C_DEFAULT 38.0f
#define PRESET_TEMP_C_MIN     20.0f
#define PRESET_TEMP_C_MAX     50.0f
/* 预热加热秒数；到预设温度或时间到都锁当前温度，Hold 只倒数 */
#define WARMUP_COUNT_SEC      80
#define WARMUP_SOAK_SEC       120

typedef enum measuring_mode{
	QUICK_MODE,
	STANDARD_MODE,
	PRECISIE_MODE
}measuring_mode_t;


typedef struct parameters
{
	  float current_m_val;
	  float real_pipe_pressure;
	  char cur_mval_share[16];
	  char cur_show_unit[8];
	  char project_no[20];
	  char device_id[20];
	  char location[20];
	  char inspector[20];
	  uint8_t temp_control_mode;
	  measuring_mode_t measuring_mode;
	  uint8_t pump_pwm;
	  uint16_t cal_gas_1000ppm;
	  uint16_t cal_gas_50ppm;
	  uint16_t warning_value;
	  /* 高字节 1～9，低字节 0～5 表示指数 -8～-3。默认 0x0103 = 1E-5 */
	  uint16_t warning_cc_x1e7;
	  uint8_t peak_sta;
		uint8_t warning_sta;
	  uint8_t vibration_sta;
	  uint8_t beep_sta;
	  uint8_t lgiht_sta;
	  uint8_t ir_50ppm_addr;
	  uint8_t ir_1000ppm_addr;
		uint8_t lcd_brightness;
	  uint8_t language;
	  uint8_t language_type;
	  uint8_t theme;
	  uint8_t standby_time;
	  uint8_t power_off_time;
		uint8_t gas_type;
	  uint8_t bat_vol;
	  uint8_t bat_val[2];
	  uint8_t lora_set_sta;
	  int8_t  sd_sta;
		uint8_t unit;
		float coeffi;
		float temp_at_zering;
		float ir_temp_coeffi;
		float ir_temp_at_zering;
		float current_temp;
		float ppm_reading_at_zeroing;
		uint8_t low_bat_threshold;
		uint8_t pwm_working_mode;
		uint8_t right_btn_press_sta;
		uint8_t selected_ppm;
		uint8_t selected_ppm_percentage_reading;
		union_float_t set_temp;
		float ir_coeficient_Y0;
		float ir_coeficient_X0;
		float ir_coeficient_Y1;
		float ir_coeficient_X1;
		int _ir_coefficient_data_read_sta;
		int _50ppm_correction_data_read_sta;
	  rt_bool_t standby_sta; 
	  rt_bool_t power_off_sta; 
	  rt_bool_t lcd_touch_lock; 
	  rt_bool_t change_add_sta;
	  rt_bool_t write_sta;
		rt_bool_t low_bat;
		rt_bool_t measuring_sta;
		rt_bool_t record_flag;
		rt_bool_t touch_sta;
		rt_bool_t touch_status;
		rt_bool_t btn_down;
		rt_bool_t scan_mode;
		rt_bool_t clear_bgas;
		/* TEC / warmup auto-zero */
		float Tec_over_th;
		float Tec_under_th;
		uint8_t Tec_sw;
		uint8_t Tec_user; /* 1=允许控温，0=关闭。掉电保存在 TEC_SW_ADDR */
		uint8_t Tec_manual;
		uint8_t Auto_zero_after_warmup;
		/* 复用原 Ir_temp_correction 存储：0=反演(物理) 1=多项式(拟合)，写探头 0x006A */
		uint8_t Conc_model;
		uint8_t Ir_temp_correction; /* 保留字段；设备侧线性温补已停用 */
		/* 显示门限（ppm）：低于此值显示/峰值/报警/Host 上报均按 0；默认 0.2 */
		float Disp_floor_ppm;
		
}para_val_t;


enum{
	PPM = 0,
	GMPERYR = 1,
	CCPERS = 2,
};

void set_temp_control_mode(uint8_t mode);
void set_temp(float temp);
uint8_t get_selected_ppm_percentage_reading(void);
void set_selected_ppm_percentage_reading(uint8_t val);
void set_selected_ppm(uint8_t val);
void set_low_bat_threshold(uint8_t val);
void set_clear_bgas(rt_bool_t val);
void set_location(const  char*location);
void set_inspector(const  char*inspector);
void set_project_no(const  char*project_no);
void set_device_id(const  char*device_id);
void set_cur_show_unit(char*val);
void set_unit(uint8_t val);
void set_cur_mval_share(char*mval);
void set_btn_down(rt_bool_t val);
void set_touch_sta(rt_bool_t val);
void set_touch_status(rt_bool_t val);
void set_current_m_val(float val);
void set_record_flag(rt_bool_t val);
void set_measuring_sta(rt_bool_t val);
void set_lora_sta(uint8_t val);
void set_low_bat(rt_bool_t val);
void set_theme(uint8_t val);
void set_write_sta(rt_bool_t val);
void set_bat_val(uint8_t *data);
void set_bat_vol(uint8_t val);
void set_power_off_time(uint8_t time);
void set_power_off_sta(uint8_t sta);
void set_warning_sta(uint8_t sta);
void set_warning_val(uint16_t val);
void set_warning_cc(uint16_t val);
uint16_t get_warning_cc(void);
float get_warning_cc_float(void);
uint8_t warning_cc_mant(void);
uint8_t warning_cc_exp_index(void);
void set_ir_50ppm_addr(uint8_t addr);
void set_ir_1000ppm_addr(uint8_t addr);
void set_lcd_brightness(uint8_t brightness_val);
void set_Language(uint8_t language);
void set_standby_time(uint8_t time);
void set_standby_sta(uint8_t sta);
void set_gas_type(uint8_t val);
void set_vibration_sta(uint8_t val);
void set_beep_sta(uint8_t val);
void set_light_sta(uint8_t val);
void set_cal_gas_50ppm(uint16_t val);
void set_cal_gas_1000ppm(uint16_t val);
void set_lcd_touch_lock(rt_bool_t sta);
void set_change_add_sta(rt_bool_t val);
void set_sd_sta(int8_t val);
extern rt_mutex_t sd_access_mutex;
uint8_t UsbMsc_IsOn(void);
uint8_t UsbMsc_HostOn(void);
uint8_t FatFs_IsCtl(void);
uint8_t FatFs_IsMounted(void);
void FatFs_Hold(void);
void FatFs_GiveUsb(void);
void FatFs_GiveFs(void);
void FatFs_NeedFs(void);
void set_real_pipe_pressure(float val);
void set_scan_mode(rt_bool_t val);
void set_Language_type(uint8_t lan_type); 
rt_bool_t get_scan_mode(void);
uint8_t get_unit(void);
float get_temp_coeffi(void);
void set_temp_coeffi(float val);
float get_ir_temp_coeffi(void);
void set_ir_temp_coeffi(float val);
char*get_cur_show_unit(void);
char* get_cur_mval_share(void);
rt_bool_t get_touch_sta(void);
rt_bool_t get_btn_down(void);
rt_bool_t get_touch_status(void);
rt_bool_t get_record_flag(void);
rt_bool_t get_measuring_sta(void);
rt_bool_t get_low_bat(void);
rt_bool_t get_change_add_sta(void);
rt_bool_t get_write_sta(void);
uint8_t* get_bat_val(void);
rt_bool_t get_lcd_touch_lock(void);
uint16_t get_cal_gas_50ppm(void);
uint16_t get_cal_gas_1000ppm(void);
uint8_t get_vibration_sta(void);
uint8_t get_beep_sta(void);
uint8_t get_light_sta(void);
uint8_t get_warning_sta(void);
uint16_t get_warning_val(void);
uint16_t get_cal_gas_50ppm(void);
uint16_t get_cal_gas_1000ppm(void);
uint8_t get_ir_50ppm_addr(void);
uint8_t get_ir_1000ppm_addr(void);
uint8_t get_lcd_brightness(void);
uint8_t get_Language(void);
uint8_t get_standby_time(void);
uint8_t get_power_off_time(void);
uint8_t get_power_off_sta(void);
uint8_t get_standby_sta(void);
uint8_t get_gas_type(void);
uint8_t get_bat_vol(void);
uint8_t get_theme(void);
uint8_t get_lora_sta(void);
int8_t get_sd_sta(void);
char*get_location(void);
char*get_inpector(void);
uint8_t get_temp_control_mode(void);
char*get_project_no(void);
char*get_device_id(void);
float get_real_pipe_pressure(void);
float get_current_m_val(void);
rt_bool_t get_bgas_sta(); 
uint8_t get_low_bat_threshold(void);
uint8_t get_Language_type(void);
uint8_t get_pump_pwm(void);
void set_pump_pwm(uint8_t val);
uint8_t get_peak_sta(void);
void set_peak_sta(uint8_t val);
measuring_mode_t get_measuring_mode(void);
void set_measuring_mode(measuring_mode_t val);
int get_50ppm_correction_read_sta(void);
void set_50ppm_correction_read_sta(int sta);
void set_pwm_working_mode(uint8_t sta);
uint8_t get_pwm_working_mode(void);
float get_ir_coefficient_Y0(void);
float get_ir_coefficient_Y1(void);
float get_ir_coefficient_X0(void);
float get_ir_coefficient_X1(void);
uint8_t get_selected_ppm(void);
void set_ir_coefficient_Y0(float data);
void set_ir_coefficient_Y1(float data);
void set_ir_coefficient_X0(float data);
void set_ir_coefficient_X1(float data);
int get_ir_coefficient_read_sta(void);
void set_ir_coefficient_read_sta(int sta);
uint8_t get_right_key_press_sta(void);
void set_right_key_press_sta(uint8_t sta);
uint8_t*get_temp(void);
float get_temp_float(void);
float get_preset_temp(void);
void set_preset_temp(float val);
float get_current_temp(void);
float get_temp_at_zering(void);
void set_current_temp(float val);
void set_temp_at_zering(float val);
float get_ir_temp_at_zering(void);
void set_ir_temp_at_zering(float val);
void set_ppm_reading_at_zeroing(float val);
float get_ppm_reading_at_zeroing(void);
void set_tec_over_th(float val);
float get_tec_over_th(void);
void set_tec_under_th(float val);
float get_tec_under_th(void);
void set_tec_sw(uint8_t on);
uint8_t get_tec_sw(void);
void set_tec_manual(uint8_t on);
uint8_t get_tec_manual(void);
void set_auto_zero_after_warmup(uint8_t on);
uint8_t get_auto_zero_after_warmup(void);
void set_ir_temp_correction(uint8_t on);
uint8_t get_ir_temp_correction(void);
void set_conc_model(uint8_t model);
uint8_t get_conc_model(void);
void set_disp_floor_ppm(float ppm);
float get_disp_floor_ppm(void);
/* 低于显示门限则返回 0（门限≤0 时关闭） */
float apply_disp_floor(float conc_ppm);
void tec_set_sw(uint8_t on);
void tec_force_sw(uint8_t on);
void tec_user_set(uint8_t on);
void set_tec_user(uint8_t on);
uint8_t get_tec_user(void);
void tec_hysteresis_update(float act);
void tec_params_init_defaults(void);
#endif
