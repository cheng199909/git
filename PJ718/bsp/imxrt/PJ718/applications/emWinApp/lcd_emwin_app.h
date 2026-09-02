/*
 * Copyright (c) 2006-2018,forlinx
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-01     zhang        first version
 */
 
#include "DIALOG.h"
#include "GUI.h"
#include <rtdevice.h>


enum{
			main_page,
			setting_page,
			history_page,
		};

typedef struct msg_mq_data
{
	GUI_HWIN WIN_ID;
	char msg[256];
}msg_mq_data_t;
		
struct rt_messagequeue* get_msg_mq(void);		
uint8_t get_cur_page(void);		
void set_cur_page(uint8_t val);		
void emwin_app(void);
rt_thread_t get_data_draw_thread(void);
