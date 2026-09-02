#ifndef _IR_APP_H
#define _IR_APP_H
#include "IR-SF6.h"
void IR_compensate_gas_reading(IR_Handler_t * ir_obj,float pressure_mbar);
void ir_time_out_process(IR_Handler_t* obj,uint8_t* MSG,uint16_t time_out);
void get_sensor_status(IR_Handler_t * ir_obj);
void get_module_temp(IR_Handler_t * ir_obj);
void get_sensor_id(IR_Handler_t * ir_obj);
void get_sensor_sofeware_version(IR_Handler_t * ir_obj);
void get_sensor_type(IR_Handler_t * ir_obj);
void get_sensor_fraction_unit(IR_Handler_t * ir_obj);
void get_gas_concentration(IR_Handler_t * ir_obj);
void get_device_info(IR_Handler_t * ir_obj);
void get_modbus_addr(struct IR_tag * ir_obj,uint8_t*add);
void set_modbus_addr(struct IR_tag * ir_obj,uint8_t* addr);
void zero_gas_strength_reading(IR_Handler_t * ir_obj);
void zero_gas_reading(IR_Handler_t * ir_obj);
void span_gas_reading(IR_Handler_t * ir_obj);
void zero_point_calibrating_confirm(IR_Handler_t * ir_obj,char *val);
void span_gas_calibrating_confirm(IR_Handler_t * ir_obj,char *val);
void fac_zero_point_read(struct IR_tag * ir_obj,char *val);
void fac_span_point_read(struct IR_tag * ir_obj,char *val);
void Span_point_reset(struct IR_tag * ir_obj,char *val);
void Zero_point_reset(struct IR_tag * ir_obj,char *val);
void factory_reset_50_plus(struct IR_tag * ir_obj,char *val);
#endif
