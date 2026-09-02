/*
 * Copyright (c) 2006-2018,forlinx
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-01     zhang        first version
 */
//#include "MainTask.h"
#include <rtdevice.h>
//#include "lcd_emwin_app.h"
//#include "emwin_support.h"
//#include "GUI.h"
//#include "BUTTON.h"
//#include "CHECKBOX.h"
//#include "SLIDER.h"
//#include "DROPDOWN.h"
//#include "RADIO.h"
//#include "MULTIPAGE.h"
#include "drv_touch.h"
#include "led.h"
//#include "modbus.h"
//#include "mcp3425.h" 
//#include "bsp_adc.h" 
//#include "data_process.h"
#include "public.h"
#include "io_control.h"
#include "spi-lcd.h"
#include "parameter.h"
//#include "msg_box.h"
//#include "cpuusage.h"
#include <stdio.h>
/*******************************************************************************
 * Definitions
 ******************************************************************************/

//#ifndef GUI_NORMAL_FONT
//#define GUI_NORMAL_FONT (&GUI_Font16_ASCII)
//#endif

//#ifndef GUI_LARGE_FONT
//#define GUI_LARGE_FONT (&GUI_Font16B_ASCII)
//#endif

//#ifndef GUI_SCALE_FACTOR
//#define GUI_SCALE_FACTOR 1
//#endif

//#ifndef GUI_SCALE_FACTOR_X
//#define GUI_SCALE_FACTOR_X GUI_SCALE_FACTOR
//#endif

//#ifndef GUI_SCALE_FACTOR_Y
//#define GUI_SCALE_FACTOR_Y GUI_SCALE_FACTOR
//#endif

//#define GUI_SCALE(a) ((int)((a) * (GUI_SCALE_FACTOR)))
//#define GUI_SCALE_X(x) ((int)((x) * (GUI_SCALE_FACTOR_X)))
//#define GUI_SCALE_Y(y) ((int)((y) * (GUI_SCALE_FACTOR_Y)))
//#define GUI_SCALE_COORDS(x, y) GUI_SCALE_X(x), GUI_SCALE_Y(y)
//#define GUI_SCALE_RECT(x0, y0, xs, ys) GUI_SCALE_X(x0), GUI_SCALE_Y(y0), GUI_SCALE_X(xs), GUI_SCALE_Y(ys)

//#define GUI_ID_DRAWAREA    (GUI_ID_USER + 0)
//#define GUI_ID_PAGEWIN1    (GUI_ID_USER + 1)
//#define GUI_ID_PAGEWIN2    (GUI_ID_USER + 2)
//#define ID_BUTTON_0_START  (GUI_ID_USER + 4)
//#define ID_BUTTON_2        (GUI_ID_USER + 6)
//#define ID_FLOWRATE        (GUI_ID_USER + 8)

//#define ID_FLOWRATE_UNIT   (GUI_ID_USER + 9)
//#define ID_FLOWRATE_INDI   (GUI_ID_USER + 10)
//#define ID_FLOWRATE_TARGET (GUI_ID_USER + 11)
//#define ID_KEYBOARD_00     (GUI_ID_USER + 12)

rt_sem_t beep_sem; 
//extern const unsigned char _acCIEP[68981UL + 1]; 
static uint8_t touch_sta1  = 0; 
static uint8_t touch_sta2  = 0;
//static uint8_t cur_page = main_page;
//static char cpu_usage[10]={0};

//char* get_cpu_usage(void)
//{
//	  return cpu_usage;
//}


//uint8_t get_cur_page(void)
//{
//		return cur_page;
//}

//void set_cur_page(uint8_t val)
//{
//		cur_page = val;
//}

//uint8_t get_touch_status(void)
//{
//		return touch_sta2;
//}

//void set_touch_status(uint8_t val)
//{
//		touch_sta2 = val;
//}


//uint8_t get_touch_sta(void)
//{
//		return touch_sta1;
//}

//void set_touch_sta(uint8_t val)
//{
//		touch_sta1 = val;
//}




ALIGN(RT_ALIGN_SIZE)
static char thread1_stack[10240] SECTION("NonCacheable");
static struct rt_thread thread1;
static void thread1_entry(void *parameter)
{
	  
    struct rt_device *lcd_device;
		lcd_device = rt_device_find("lcd");
		if(lcd_device)
		{
			rt_device_init(lcd_device);
			rt_device_control(lcd_device, RTGRAPHIC_CTRL_POWERON, RT_NULL);
//			GUI_X_set_device(lcd_device);
//			GUI_Init();
//			while(GUI_JPEG_Draw(_acCIEP, sizeof(_acCIEP), 0, 0)!=0)
//			{
//				;
//      }
//			GUI_Delay(1000);
		}
//    MainTask();
    while (1)
    {
			   rt_thread_mdelay(20);
//				#ifdef GUI_BUFFERS
//               GUI_MULTIBUF_Begin();
//        #endif
//               GUI_Exec();
//        #ifdef GUI_BUFFERS
//               GUI_MULTIBUF_End();
//        #endif
//			         GUI_Delay(100);
    }
}


ALIGN(RT_ALIGN_SIZE)
static char thread2_stack[2048];
static struct rt_thread thread2;
static void thread2_entry(void *parameter)
{
//		extern WM_HWIN win0;
//    extern WM_HWIN win1;
//    extern WM_HWIN win2;
		struct rt_event_touch emouse;
		struct rt_messagequeue t_mq;
		struct rt_event_touch msg_pool[5];
//	  GUI_PID_STATE pid_state;
	  beep_msg msg;
		rt_touch_mq_init(&t_mq,msg_pool,sizeof(msg_pool));	
	  IO_init(BEEP_PIN,PIN_MODE_OUTPUT);
    while (1)
    {
						if (rt_mq_recv(&t_mq, &emouse, sizeof(struct rt_event_touch), RT_WAITING_FOREVER) == RT_EOK)
						{
							    if(!get_lcd_touch_lock())
									{
//									     pid_state.x = 0;					     
//											 pid_state.y = 0;
//											 pid_state.Pressed = emouse.event;
//											 pid_state.Layer = 0;
//										   set_touch_sta(0);
									}
									else
									{
										  //rt_kprintf("press event:%d\n",emouse.event);
//											pid_state.x = abs(LCD_WIDTH -emouse.x);
//											pid_state.y = abs(LCD_HEIGHT-emouse.y);
//											pid_state.Pressed = emouse.event;
//											pid_state.Layer = 0;
//											GUI_TOUCH_StoreStateEx(&pid_state);
											if(emouse.event==TOUCH_EVENT_UP)
											{
//												  set_touch_sta(1);
//										      set_touch_status(1);
												  msg.id = TOUCH;
												  msg.user_data = 3;
													rt_mq_send(get_beep_sem(),&msg,sizeof(beep_msg));
											}
									}
						}
    }
}



ALIGN(RT_ALIGN_SIZE)
static char thread3_stack[512];
static struct rt_thread thread3;
static rt_thread_t get_cpu_use_thread = RT_NULL;
static void thread3_entry(void *parameter)
{
	  rt_uint8_t major,minor;
		led_init();
//	  cpu_usage_init();
    while (1)
    {
       led_on();
       rt_thread_mdelay(20);
			 led_off();
       rt_thread_mdelay(1500);
//			 cpu_usage_get(&major,&minor);
//		   //rt_kprintf("CPU usage = %d.%d%%\r\n",major,minor);
//			 sprintf(cpu_usage,"%d.%d%%",major,minor);
    }
}



void emwin_app(void)
{
//	  set_lcd_touch_lock(RT_TRUE);
//    GUI_X_InitOS();
    rt_thread_init(&thread1,
                   "GUI",
                   thread1_entry,
                   RT_NULL,
                   &thread1_stack[0],
                   sizeof(thread1_stack),9,10);
    rt_thread_startup(&thread1);
	
    rt_thread_init(&thread2,
                   "emouse",
                   thread2_entry,
                   RT_NULL,
                   &thread2_stack[0],
                   sizeof(thread2_stack),0, 5);
    rt_thread_startup(&thread2);
	  
		rt_thread_init(&thread3,
                   "led",
                   thread3_entry,
                   RT_NULL,
                   &thread3_stack[0],
                   sizeof(thread3_stack), 30, 10);
    rt_thread_startup(&thread3);

}

