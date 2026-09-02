#ifndef _I2C_DEVICES_H_
#define _I2C_DEVICES_H_
#include <rtdevice.h>

enum charging_sta{
	 CHARGING_COMPLETED,
	 CHARGING_ON,
	 CHARGING_OFF,
};
 
typedef struct 
{
    rt_uint16_t id;
    rt_uint16_t data;
}_cal_msg;
char* get_time(void);
float get_pipe_pressure(void);
char* get_cur_atmP_ch(void); 
float get_cur_atm_pressure(void);
char* get_time_01(void);
char* get_time_for_data_record(void);
char* get_year_mon_day(void);
float get_battery_capacity(void);
float get_battery_voltage(void);
float get_battery_current(void);
float get_battery_temp(void);
uint8_t* get_current_acr(void);
uint8_t get_bat_percentage(void);
uint8_t get_charge_sta(void);
uint8_t get_power_adpter_sta(void);
void set_ACR(uint8_t* val);
void bat_gas_gauge_init(void);
rt_err_t bat_gas_guage_write(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *data, rt_uint32_t data_len);
rt_err_t bat_gas_guage_read(struct rt_i2c_bus_device *bus,rt_uint8_t reg_addr, rt_uint8_t *buf, rt_uint32_t len);
rt_err_t bat_gas_guage_i2c_write(rt_uint8_t write_addr, rt_uint8_t *data, rt_uint32_t data_len);
rt_err_t bat_gas_guage_i2c_read(rt_uint8_t read_addr, rt_uint32_t len, rt_uint8_t *buf);
#endif
