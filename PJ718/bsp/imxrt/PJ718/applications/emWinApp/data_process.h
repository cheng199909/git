#ifndef _DATA_PROCESS_H
#define _DATA_PROCESS_H
#include "../ui.h" 
#include "ff.h" 
typedef struct record_{
	char num[5];
	char time[20];
	char dewT[6];
	char dewTat[6];
	char H2O[6];
	char flowrate[5];
	char pressure[5];
	char temperature[5];
}record_t;


typedef struct _Record{
	char time[32];
	char project_no[32];
	char Device_id[32];
	char location[20];
	char inspector[20]; 
	char result[20];
	char unit[20];
}record_SF6_t;


extern rt_bool_t get_ocotp_val(void);
extern void rtc_task(void);
extern int IR_task(void);
extern void lcd_pwm(void);
extern int fatfs_init(void);
extern void usb_msc(void);
extern void IO_TASK(void);
extern void vibration_task(void);
extern void warning_task(void);
extern void i2c_devices_task(void);
extern int wdt_task(void);
extern void pid_board_task(void);
extern void lora_module_task(void);
extern int btn_task(void);
extern void ADC_task(void);
extern int lvgl_thread_init(void);
extern void led_task(void);
extern void pump_pwm_task(void);

uint16_t calculate_crc16(const uint8_t* data, size_t length); 
int read_location_inspector(FIL* file_obj ,const char*path,char*buffer);
FRESULT save_location_inspector(FIL* file_obj ,char*path,char*data_to_wrtie);
void scan_file(lv_obj_t * table ,const char* path);
int read_data_from_file(FIL* file_obj ,const char*path,lv_obj_t * table,int graph);
FRESULT Write_Data_to_File(FIL* file_obj_t, char*path,char*data_to_wrtie);
float measurement_correction(float reading_data);
FRESULT wirte_data_to_file(FIL* file_obj ,char*path,char*data_to_wrtie);
void format_scientific_notation(double value, char *buffer, size_t buffer_size);
int read_50ppm_correction_data(void);
int read_ir_coefficient_data(FIL* file_obj ,const char*path,char*buffer);
int log_file_open(const char *path);
int log_file_write(const char *data);
void log_file_close(void);
#endif
