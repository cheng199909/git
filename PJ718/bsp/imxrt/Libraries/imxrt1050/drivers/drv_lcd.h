/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2018-04-05     Liuguang     the first version.
 */
 
#ifndef __DRV_LCD_H__
#define __DRV_LCD_H__

#include <rtthread.h> 
#include <rtdevice.h> 
#include "fsl_common.h"
#include "pad_config.h"
#include "drv_pin.h"


/* Select lcd driver */
/***************LCD 480 x 480********************/
#define RT_USING_LCD
#define LCD_WIDTH 480
#define LCD_HEIGHT 480
#define LCD_BITS_PER_PIXEL 16
#define LCD_HSW 8
#define LCD_HFP 20
#define LCD_HBP 56

#define LCD_VSW 10
#define LCD_VFP 40 //40
#define LCD_VBP 60 //60
 
 


 
/*
dotclock = (480 + HSW + HFP + HBP) *(480 + VSW + VFP + VBP) * 60 = 16.5Mhz 
564*590*60=19.9Mhz 
*/


#define GTP_RST_INT_PAD_CONFIG_DATA     (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED)  
#endif
