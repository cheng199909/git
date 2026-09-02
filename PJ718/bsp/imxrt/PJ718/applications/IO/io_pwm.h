#ifndef _IO_PWM_H
#define _IO_PWM_H
#include <rtdevice.h>

 
 

void set_sensor_ready_sta(rt_bool_t sta);
rt_bool_t get_sensor_ready_sta(void);
rt_bool_t get_standby_status(void);

#endif
