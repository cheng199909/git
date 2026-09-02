/*
 * Copyright 2021, 2023 NXP
 * All rights reserved.
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */
#ifndef LVGL_SUPPORT_H
#define LVGL_SUPPORT_H
#include <stdint.h>
#include <rthw.h>
#include <rtthread.h>
/*******************************************************************************
 * Definitions
 ******************************************************************************/
/* @TEST_ANCHOR */



#define LCD_WIDTH  480
#define LCD_HEIGHT 480
 
#define SDK_OS_FREE_RTOS 

/*******************************************************************************
 * API
 ******************************************************************************/



#ifdef __cplusplus
extern "C" {
#endif

void lv_port_pre_init(void);
void lv_port_disp_init(void);
void lv_port_indev_init(void);

#if defined(__cplusplus)
}
#endif


#endif /*LVGL_SUPPORT_H */
