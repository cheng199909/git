#ifndef _PID_BOARD_H
#define _PID_BOARD_H
#include <rthw.h>
#include <rtthread.h>

void set_heater_sta(uint16_t dev,uint8_t val);
float get_pressure(void);
float get_airflowrate(void);
char* get_pressure_ch(void);
char* get_flowrate_ch(void);
#endif
