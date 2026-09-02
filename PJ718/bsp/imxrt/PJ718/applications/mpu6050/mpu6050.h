#ifndef __MPU6050_H
#define __MPU6050_H

#include <rthw.h>
#include <rtthread.h>
#include <rtdevice.h>
#include "public.h"


#define DEV_MOVING  1
#define DEV_STATIC  2

void set_motion_status(uint8_t val);
uint8_t get_motioin_status(void);
uint8_t _get_motioin_status(float data0,float data1,float data2);
#endif
