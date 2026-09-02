#include "parameter.h"
#include "eeprom.h"
#include "rs232_protocol.h"
#include <stdio.h>
#include <string.h>

static  para_val_t dev_para;

void tec_params_init_defaults(void)
{
		dev_para.Tec_over_th = 0.5f;
		dev_para.Tec_under_th = 0.5f;
		dev_para.Tec_sw = 1;
		dev_para.Tec_manual = 0;
		dev_para.Auto_zero_after_warmup = 1;
		dev_para.Ir_temp_correction = 0;
		dev_para.ir_temp_coeffi = 0.0f;
		dev_para.ir_temp_at_zering = 0.0f;
}

void set_tec_over_th(float val)
{
		dev_para.Tec_over_th = val;
}

float get_tec_over_th(void)
{
		return dev_para.Tec_over_th;
}

void set_tec_under_th(float val)
{
		dev_para.Tec_under_th = val;
}

float get_tec_under_th(void)
{
		return dev_para.Tec_under_th;
}

void set_tec_sw(uint8_t on)
{
		dev_para.Tec_sw = (on != 0U) ? 1U : 0U;
}

uint8_t get_tec_sw(void)
{
		return dev_para.Tec_sw;
}

void set_tec_manual(uint8_t on)
{
		/* 手动 TEC 功能已关闭，强制保持自动滞回 */
		(void)on;
		dev_para.Tec_manual = 0U;
}

uint8_t get_tec_manual(void)
{
		return dev_para.Tec_manual;
}

void set_auto_zero_after_warmup(uint8_t on)
{
		dev_para.Auto_zero_after_warmup = (on != 0U) ? 1U : 0U;
}

uint8_t get_auto_zero_after_warmup(void)
{
		return dev_para.Auto_zero_after_warmup;
}

void set_ir_temp_correction(uint8_t on)
{
		dev_para.Ir_temp_correction = (on != 0U) ? 1U : 0U;
}

uint8_t get_ir_temp_correction(void)
{
		return dev_para.Ir_temp_correction;
}

void tec_set_sw(uint8_t on)
{
		uint8_t want;
		int ret;
		const char *val;

		want = (on != 0U) ? 1U : 0U;
		if (want == dev_para.Tec_sw)
		{
				return;
		}
		/* 协议：关=0，开=1 */
		val = (want != 0U) ? "1" : "0";
		ret = rs232_set("TC1", "TCSW", val, 500);
		if (ret == RS232_OK_SET)
		{
				dev_para.Tec_sw = want;
				rt_kprintf("TEC TCSW=%s OK\n", val);
		}
		else
		{
				rt_kprintf("TEC TCSW=%s fail %d\n", val, ret);
		}
}

/* 状态机滞回：开时只判过温关，关时只判欠温开；连续确认防抖 */
#define TEC_HYST_CONFIRM  8U

void tec_hysteresis_update(float act)
{
		float sp;
		float over_th;
		float under_th;
		float off_line;
		float on_line;
		uint8_t sw;
		uint8_t phase;
		static uint8_t confirm_cnt = 0U;

		sp = 0.0f;
		over_th = 0.0f;
		under_th = 0.0f;
		off_line = 0.0f;
		on_line = 0.0f;
		sw = 0U;
		phase = 0U;

		if (dev_para.Tec_manual != 0U)
		{
				confirm_cnt = 0U;
		}
		else
		{
				sp = get_temp_float();
				over_th = get_tec_over_th();
				under_th = get_tec_under_th();
				off_line = sp + over_th;
				on_line = sp - under_th;
				sw = get_tec_sw();

				/* 0=保持 1=请求关 2=请求开 */
				if (sw != 0U)
				{
						if (act >= off_line)
						{
								phase = 1U;
						}
				}
				else
				{
						/* 仅当实际温度 <= 设定-Under 才允许再开 */
						if (act <= on_line)
						{
								phase = 2U;
						}
				}

				switch (phase)
				{
				case 1U:
						confirm_cnt++;
						if (confirm_cnt >= TEC_HYST_CONFIRM)
						{
								rt_kprintf("TEC OFF: act=%.2f sp=%.2f need>=%.2f (over=%.2f)\n",
								           act, sp, off_line, over_th);
								tec_set_sw(0);
								confirm_cnt = 0U;
						}
						break;
				case 2U:
						confirm_cnt++;
						if (confirm_cnt >= TEC_HYST_CONFIRM)
						{
								rt_kprintf("TEC ON: act=%.2f sp=%.2f need<=%.2f (under=%.2f)\n",
								           act, sp, on_line, under_th);
								tec_set_sw(1);
								confirm_cnt = 0U;
						}
						break;
				default:
						confirm_cnt = 0U;
						break;
				}
		}
}

void set_cur_show_unit(char*val)
{
		if(val)
		{
			memset(dev_para.cur_show_unit,0,sizeof(dev_para.cur_show_unit));
			rt_memcpy(dev_para.cur_show_unit,val,rt_strlen(val));
		}
}

void set_temp_coeffi(float val)
{
		dev_para.coeffi = val;
}

void set_ir_temp_coeffi(float val)
{
		dev_para.ir_temp_coeffi = val;
}

float get_ir_temp_coeffi(void)
{
		return dev_para.ir_temp_coeffi;
}

void set_temp_at_zering(float val)
{
	  dev_para.temp_at_zering = val;
}

void set_ir_temp_at_zering(float val)
{
	  dev_para.ir_temp_at_zering = val;
}

float get_ir_temp_at_zering(void)
{
	  return dev_para.ir_temp_at_zering;
}

void set_ppm_reading_at_zeroing(float val)
{
		dev_para.ppm_reading_at_zeroing = val;
}

float get_ppm_reading_at_zeroing(void)
{
		return dev_para.ppm_reading_at_zeroing;
}
	

void set_current_temp(float val)
{
		dev_para.current_temp = val;
}

float get_temp_at_zering(void)
{
		return dev_para.temp_at_zering;
}

float get_current_temp(void)
{
		return dev_para.current_temp;
}

 

void set_temp_control_mode(uint8_t mode)
{
		/* 手动调温已关闭，固定自动模式（1） */
		(void)mode;
		dev_para.temp_control_mode = 1U;
}

void set_temp(float temp)
{
		dev_para.set_temp.val = temp;
}

uint8_t*get_temp(void)
{
		return dev_para.set_temp.data;
}

float get_temp_float(void)
{
		return dev_para.set_temp.val;
}


uint8_t get_temp_control_mode(void)
{
		dev_para.temp_control_mode = 1U;
		return 1U;
}

static void filter_printable(const char *src, char *dst, int dst_size)
{
    int j = 0;
    for (int i = 0; src[i] && j < dst_size - 1; i++)
    {
        if ((unsigned char)src[i] >= 0x20 && (unsigned char)src[i] <= 0x7E)
            dst[j++] = src[i];
    }
    dst[j] = '\0';
}

void set_project_no(const  char*project_no)
{
	  if(project_no)
		{
				memset(dev_para.project_no,0,sizeof(dev_para.project_no));
		    filter_printable(project_no, dev_para.project_no, sizeof(dev_para.project_no));
	      rt_kprintf("dev_para.project_no:%s\n",dev_para.project_no);
		}
}
	

void set_device_id(const  char*device_id) 
{
	  if(device_id)
		{
				memset(dev_para.device_id,0,sizeof(dev_para.device_id));
		    filter_printable(device_id, dev_para.device_id, sizeof(dev_para.device_id));
	      rt_kprintf("dev_para.device_id:%s\n",dev_para.device_id);
		}
		
}

void set_ir_coefficient_Y0(float data)
{
		dev_para.ir_coeficient_Y0 = data;
}

void set_selected_ppm(uint8_t val)
{
		dev_para.selected_ppm = val;
}

void set_ir_coefficient_Y1(float data)
{
		dev_para.ir_coeficient_Y1 = data;
}


uint8_t get_selected_ppm_percentage_reading(void)
{
		return dev_para.selected_ppm_percentage_reading;
}
void set_selected_ppm_percentage_reading(uint8_t val)
{
		dev_para.selected_ppm_percentage_reading = val;
}

void set_ir_coefficient_X0(float data)
{
		dev_para.ir_coeficient_X0 = data;
}

void set_ir_coefficient_X1(float data)
{
		dev_para.ir_coeficient_X1 = data;
}

void set_50ppm_correction_read_sta(int sta)
{
		dev_para._50ppm_correction_data_read_sta = sta;
}

int get_50ppm_correction_read_sta(void)
{
		return dev_para._50ppm_correction_data_read_sta;
}

void set_ir_coefficient_read_sta(int sta)
{
		dev_para._ir_coefficient_data_read_sta = sta;
}

int get_ir_coefficient_read_sta(void)
{
		return dev_para._ir_coefficient_data_read_sta;
}


void set_right_key_press_sta(uint8_t sta)
{
		dev_para.right_btn_press_sta = sta;
}

uint8_t get_right_key_press_sta(void)
{
		return dev_para.right_btn_press_sta ;
}

uint8_t get_selected_ppm(void)
{
		return dev_para.selected_ppm;
}

void set_pwm_working_mode(uint8_t sta)
{
		dev_para.pwm_working_mode = sta;
}

uint8_t get_pwm_working_mode(void)
{
		return dev_para.pwm_working_mode;
}


void set_scan_mode(rt_bool_t val)
{
    dev_para.scan_mode = val;
}
	
void set_measuring_mode(measuring_mode_t val)
{
    dev_para.measuring_mode = val;
}

measuring_mode_t get_measuring_mode(void)
{
    return dev_para.measuring_mode ;
}

void set_unit(uint8_t val) 
{
		dev_para.unit = val;
}

void set_pump_pwm(uint8_t val)
{
		dev_para.pump_pwm = val;
}

void set_peak_sta(uint8_t val) 
{
		dev_para.peak_sta = val;
}

uint8_t get_peak_sta(void)
{
		return dev_para.peak_sta;
}

uint8_t get_pump_pwm(void)
{
		return dev_para.pump_pwm;
}

void set_clear_bgas(rt_bool_t val)
{
	  dev_para.clear_bgas = val;
}

void set_cur_mval_share(char*mval)
{
	  rt_memset(dev_para.cur_mval_share,0,sizeof(dev_para.cur_mval_share));
    rt_memcpy(dev_para.cur_mval_share,mval,rt_strlen(mval));
}

void set_current_m_val(float val)
{
    dev_para.current_m_val = val;
}
	
rt_bool_t get_touch_sta(void)
{
		return dev_para.touch_sta;
}


void set_low_bat_threshold(uint8_t val)
{
			dev_para.low_bat_threshold = val; 
}


uint8_t get_low_bat_threshold(void)
{
			return dev_para.low_bat_threshold; 
}


void set_touch_sta(rt_bool_t val)
{
		dev_para.touch_sta = val;
}

void set_btn_down(rt_bool_t val)
{
		dev_para.btn_down = val;
}

void set_lcd_touch_lock(rt_bool_t sta)
{
		dev_para.lcd_touch_lock = sta;
}


rt_bool_t get_btn_down(void)
{
   return dev_para.btn_down;
}

rt_bool_t get_touch_status(void)
{
		return dev_para.touch_status;
}

void set_touch_status(rt_bool_t val)
{
		dev_para.touch_status = val;
}

void set_real_pipe_pressure(float val)
{
   dev_para.real_pipe_pressure = val;
}

void set_bat_val(uint8_t *data)
{
		dev_para.bat_val[0] = data[0];
	  dev_para.bat_val[1] = data[1];
}

void set_sd_sta(int8_t val) 
{
   dev_para.sd_sta = val;
}

void set_lora_sta(uint8_t val) 
{
		dev_para.lora_set_sta = val;
}

void set_low_bat(rt_bool_t val)
{
	  dev_para.low_bat = val;
}


void set_location(const char*location) 
{
	  if(location)
		{
				 memset(dev_para.location, 0, sizeof(dev_para.location));
		     filter_printable(location, dev_para.location, sizeof(dev_para.location));
	       rt_kprintf("dev_para.location:%s\n",dev_para.location);
		}
}


void set_inspector(const char*inspector) 
{
	  if(inspector)
		{
				memset(dev_para.inspector, 0, sizeof(dev_para.inspector));
				filter_printable(inspector, dev_para.inspector, sizeof(dev_para.inspector));
				rt_kprintf("dev_para.inspector:%s\n",dev_para.inspector);
		}
}

void set_measuring_sta(rt_bool_t val)
{
	 dev_para.measuring_sta = val; 
}


void set_record_flag(rt_bool_t val)
{
   dev_para.record_flag = val;
}

void set_theme(uint8_t val)
{
		dev_para.theme = val;
}

void set_bat_vol(uint8_t val)
{
		dev_para.bat_vol = val;
}

void set_write_sta(rt_bool_t val)
{
		dev_para.write_sta = val;
}

void set_change_add_sta(rt_bool_t val)
{
		dev_para.change_add_sta = val;
}



rt_bool_t get_lcd_touch_lock(void)
{
		return dev_para.lcd_touch_lock;
}

void set_warning_sta(uint8_t sta)
{
		 dev_para.warning_sta = sta;
}

void set_warning_val(uint16_t val)
{
	   dev_para.warning_value = val;
}

void set_cal_gas_50ppm(uint16_t val) 
{
		 dev_para.cal_gas_50ppm  = val;
      
}

void set_cal_gas_1000ppm(uint16_t val) 
{
		 dev_para.cal_gas_1000ppm = val;
}



void set_ir_50ppm_addr(uint8_t addr)
{
		 dev_para.ir_50ppm_addr = addr;	
}


void set_ir_1000ppm_addr(uint8_t addr)
{
		 dev_para.ir_1000ppm_addr = addr;
}


void set_lcd_brightness(uint8_t brightness_val)
{
		 dev_para.lcd_brightness = brightness_val;
}


void set_Language(uint8_t language) 
{
		dev_para.language=language;
}

void set_Language_type(uint8_t lan_type) 
{
		dev_para.language_type =lan_type;
}

void set_standby_time(uint8_t time)
{
		dev_para.standby_time = time;
}

void set_power_off_time(uint8_t time)
{
		dev_para.power_off_time = time;
}



void set_standby_sta(uint8_t sta)
{
		dev_para.standby_sta = sta;
}

void set_power_off_sta(uint8_t sta)
{
		dev_para.power_off_sta = sta;
}


void set_gas_type(uint8_t val)
{
		dev_para.gas_type = val;
}

void set_vibration_sta(uint8_t val)
{
		dev_para.vibration_sta = val;
}	

void set_beep_sta(uint8_t val)
{
		dev_para.beep_sta = val;
}	

void set_light_sta(uint8_t val)
{
		dev_para.lgiht_sta = val;
}	


char* get_cur_mval_share(void)
{
		return dev_para.cur_mval_share;
}

uint8_t* get_bat_val(void)
{
		return dev_para.bat_val;
}

uint8_t get_vibration_sta(void)
{
		return dev_para.vibration_sta;
}

uint8_t get_bat_vol(void)
{
		return dev_para.bat_vol;
}

uint8_t get_beep_sta(void)
{
    return dev_para.beep_sta;
}	

uint8_t get_light_sta(void)
{
    return dev_para.lgiht_sta;
}	

uint8_t get_warning_sta(void)
{
		return dev_para.warning_sta;
}


uint16_t get_cal_gas_50ppm(void) 
{
		 return dev_para.cal_gas_50ppm;
}

uint16_t get_cal_gas_1000ppm(void) 
{
		 return dev_para.cal_gas_1000ppm;
}

uint16_t get_warning_val(void)
{
		return dev_para.warning_value;
}

rt_bool_t get_change_add_sta(void)
{
		return dev_para.change_add_sta;
}

uint8_t get_ir_50ppm_addr(void)
{
		return dev_para.ir_50ppm_addr;
}

float get_temp_coeffi(void)
{
		return dev_para.coeffi;
}


uint8_t get_ir_1000ppm_addr(void)
{
		return dev_para.ir_1000ppm_addr;
}	

uint8_t get_lcd_brightness(void)
{
		return dev_para.lcd_brightness;
}

uint8_t get_Language(void)
{
		return dev_para.language;
}

uint8_t get_Language_type(void) 
{
		return dev_para.language_type;
}


uint8_t get_standby_time(void)
{
		return dev_para.standby_time;
}


uint8_t get_power_off_time(void)
{
		 return dev_para.power_off_time;
}

uint8_t get_power_off_sta(void)
{
		return dev_para.power_off_sta;
}


uint8_t get_standby_sta(void)
{
		return dev_para.standby_sta;
}


uint8_t get_gas_type(void)
{
		return dev_para.gas_type;
}


uint8_t get_theme(void)
{
		return dev_para.theme;
}

rt_bool_t get_write_sta(void)
{
    return dev_para.write_sta;
}


uint8_t get_lora_sta(void)
{
    return dev_para.lora_set_sta;
}


rt_bool_t get_low_bat(void)
{
		return dev_para.low_bat;
}

rt_bool_t get_measuring_sta(void)
{
		return dev_para.measuring_sta;
}

rt_bool_t get_bgas_sta()
{
		return dev_para.clear_bgas;
}

int8_t get_sd_sta(void)
{
		return dev_para.sd_sta;
}

float get_real_pipe_pressure(void)
{
		return dev_para.real_pipe_pressure;
}

float get_current_m_val(void)
{
    return dev_para.current_m_val;
}

rt_bool_t get_record_flag(void)
{
   return dev_para.record_flag;
}

uint8_t get_unit(void)
{
	 return dev_para.unit;
}
char*get_cur_show_unit(void)
{
	 return dev_para.cur_show_unit;
}


rt_bool_t get_scan_mode(void)
{
     return dev_para.scan_mode;
}


char*get_location(void)
{
		if(rt_strlen(dev_para.location)<1)
			return "1111";
		else
		return dev_para.location;
}


char*get_inpector(void) 
{
	  if(rt_strlen(dev_para.inspector)<1)
			return "007";
		else
		return dev_para.inspector;
}

char*get_project_no(void)
{
	  if(rt_strlen(dev_para.project_no)<1)
			return "#001";
		else
		return dev_para.project_no;
}


char*get_device_id(void) 
{
		if(rt_strlen(dev_para.device_id )<1)
			return "001";
		else
		return dev_para.device_id;
}

float get_ir_coefficient_Y0(void)
{
		return dev_para.ir_coeficient_Y0;
}

float get_ir_coefficient_Y1(void)
{
		return dev_para.ir_coeficient_Y1;
}

float get_ir_coefficient_X0(void)
{
		return dev_para.ir_coeficient_X0;
}

float get_ir_coefficient_X1(void)
{
		return dev_para.ir_coeficient_X1;
}
// ============================================================
// ?????filter_params.c???????? parameter.c??
// ?????????????????????? + EEPROM ???
// ============================================================

#include "public.h"
#include "eeprom.h"
#include <string.h>

// ==================== ???????????????? ====================
float g_filter_alpha = 0.7f;
uint8_t g_filter_median_size = 7;
float g_filter_kalman_q = 0.01f;
float g_filter_kalman_r = 0.02f;
float g_filter_stable_thr = 0.5f;
uint8_t g_filter_stable_cnt = 3U;
float g_filter_conc_k = 0.01f;
float g_filter_temp_k = 0.1f;
uint8_t g_filter_lockin = 2U;

void load_filter_params(void)
{
    union_float_t data;
    uint16_t thr_u16;
    float thr_f;

    if (eeprom_i2c_read(FILTER_ALPHA_ADDR, 4, (uint8_t*)&data) == RT_EOK) {
        if (data.val >= 0.0f && data.val <= 1.0f)
            g_filter_alpha = data.val;
    }

    if (eeprom_i2c_read(FILTER_MEDIAN_ADDR, 1, (uint8_t*)&g_filter_median_size) == RT_EOK) {
        if (g_filter_median_size < 3 || g_filter_median_size > 15)
            g_filter_median_size = 7;
    }

    if (eeprom_i2c_read(FILTER_KALMAN_Q_ADDR, 4, (uint8_t*)&data) == RT_EOK) {
        if (data.val > 0.0f && data.val <= 1.0f)
            g_filter_kalman_q = data.val;
        else
            g_filter_kalman_q = 0.01f;
    } else {
        g_filter_kalman_q = 0.01f;
    }

    if (eeprom_i2c_read(FILTER_KALMAN_R_ADDR, 4, (uint8_t*)&data) == RT_EOK) {
        if (data.val > 0.0f)
            g_filter_kalman_r = data.val;
    }

    /* 单阈值：EEPROM 存 value*100 的 uint16（沿用原 0xFA） */
    if (eeprom_i2c_read(FILTER_STABLE_THR_ADDR, 2, (uint8_t*)&thr_u16) == RT_EOK) {
        thr_f = (float)thr_u16 / 100.0f;
        if ((thr_f >= 0.1f) && (thr_f <= 10.0f))
            g_filter_stable_thr = thr_f;
    }

    if (eeprom_i2c_read(FILTER_STABLE_CNT_ADDR, 1, &g_filter_stable_cnt) == RT_EOK) {
        if ((g_filter_stable_cnt < 1U) || (g_filter_stable_cnt > 20U))
            g_filter_stable_cnt = 3U;
    } else {
        g_filter_stable_cnt = 3U;
    }

    {
        uint16_t ck_u16;
        uint8_t tk_u8;
        ck_u16 = 0U;
        tk_u8 = 0U;
        if (eeprom_i2c_read(FILTER_CONC_K_ADDR, 2, (uint8_t*)&ck_u16) == RT_EOK) {
            if ((ck_u16 >= 1U) && (ck_u16 <= 10000U))
                g_filter_conc_k = (float)ck_u16 / 10000.0f;
        }
        if (eeprom_i2c_read(FILTER_TEMP_K_ADDR, 1, &tk_u8) == RT_EOK) {
            if (tk_u8 == 1U)
                g_filter_temp_k = 0.01f;
            else if (tk_u8 == 10U)
                g_filter_temp_k = 0.1f;
        }
        if (eeprom_i2c_read(FILTER_LOCKIN_ADDR, 1, &g_filter_lockin) == RT_EOK) {
            if ((g_filter_lockin < 1U) || (g_filter_lockin > 6U))
                g_filter_lockin = 2U;
        }
    }

    rt_kprintf("[Filter] loaded: A=%.2f M=%d Q=%.3f R=%.3f Thr=%.2f StableN=%d ConcK=%.4f TempK=%.2f Lockin=%u\n",
               g_filter_alpha, g_filter_median_size, g_filter_kalman_q, g_filter_kalman_r,
               g_filter_stable_thr, g_filter_stable_cnt, g_filter_conc_k, g_filter_temp_k,
               (unsigned int)g_filter_lockin);
}

void save_filter_params(void)
{
    uint16_t thr_u16;

    eeprom_i2c_write(FILTER_ALPHA_ADDR, (uint8_t*)&g_filter_alpha, 4);
    eeprom_i2c_write(FILTER_MEDIAN_ADDR, &g_filter_median_size, 1);
    eeprom_i2c_write(FILTER_KALMAN_Q_ADDR, (uint8_t*)&g_filter_kalman_q, 4);
    eeprom_i2c_write(FILTER_KALMAN_R_ADDR, (uint8_t*)&g_filter_kalman_r, 4);

    if (g_filter_stable_thr < 0.1f)
        g_filter_stable_thr = 0.1f;
    if (g_filter_stable_thr > 10.0f)
        g_filter_stable_thr = 10.0f;
    thr_u16 = (uint16_t)(g_filter_stable_thr * 100.0f + 0.5f);
    eeprom_i2c_write(FILTER_STABLE_THR_ADDR, (uint8_t*)&thr_u16, 2);

    if ((g_filter_stable_cnt < 1U) || (g_filter_stable_cnt > 20U))
        g_filter_stable_cnt = 3U;
    eeprom_i2c_write(FILTER_STABLE_CNT_ADDR, &g_filter_stable_cnt, 1);

    {
        uint16_t ck_u16;
        uint8_t tk_u8;
        if (g_filter_conc_k < 0.0001f)
            g_filter_conc_k = 0.0001f;
        if (g_filter_conc_k > 1.0f)
            g_filter_conc_k = 1.0f;
        g_filter_temp_k = (g_filter_temp_k < 0.05f) ? 0.01f : 0.1f;
        ck_u16 = (uint16_t)(g_filter_conc_k * 10000.0f + 0.5f);
        tk_u8 = (uint8_t)(g_filter_temp_k * 100.0f + 0.5f);
        eeprom_i2c_write(FILTER_CONC_K_ADDR, (uint8_t*)&ck_u16, 2);
        eeprom_i2c_write(FILTER_TEMP_K_ADDR, &tk_u8, 1);
    }

    if ((g_filter_lockin < 1U) || (g_filter_lockin > 6U))
        g_filter_lockin = 2U;
    eeprom_i2c_write(FILTER_LOCKIN_ADDR, &g_filter_lockin, 1);

    rt_kprintf("[Filter] saved: A=%.2f M=%d Q=%.3f R=%.3f Thr=%.2f StableN=%d ConcK=%.4f TempK=%.2f Lockin=%u\n",
               g_filter_alpha, g_filter_median_size, g_filter_kalman_q, g_filter_kalman_r,
               g_filter_stable_thr, g_filter_stable_cnt, g_filter_conc_k, g_filter_temp_k,
               (unsigned int)g_filter_lockin);
}
