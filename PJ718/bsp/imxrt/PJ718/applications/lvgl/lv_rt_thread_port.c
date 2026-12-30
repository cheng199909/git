/*
 * Copyright (c) 2006-2021, RT-Thread Development Team
 *
 * SPDX-License-Identifier: MIT
 *
 * Change Logs:
 * Date           Author       Notes
 * 2021-10-18                the first version
 * 2022-05-10                improve rt-thread initialization process
 */
#include "parameter.h" 
#include <lvgl.h>
#include <rtthread.h>
#include <rtdevice.h>
#include "demos/lv_demos.h"
#include <rtdbg.h>
#include "io_control.h"
#include "led.h"
#include "cpuusage.h"
#include "ff.h" 
#include "diskio.h" 
#include "data_process.h"
#include <stdlib.h>
#include <string.h>
#include <stdio.h>


#ifndef PKG_LVGL_THREAD_STACK_SIZE
/* ModeSel + Screen2 建页栈更深，避免 HardFault 后像黑屏关机 */
#define PKG_LVGL_THREAD_STACK_SIZE (8196*4)
#endif /* PKG_LVGL_THREAD_STACK_SIZE */

#ifndef PKG_LVGL_THREAD_PRIO
#define PKG_LVGL_THREAD_PRIO (RT_THREAD_PRIORITY_MAX*2/3)
#endif /* PKG_LVGL_THREAD_PRIO */

extern float  correction_50_ppm_data[8][2];
extern   char* get_year_mon_day(void);
extern void lv_port_disp_init(void);
extern void lv_port_indev_init(void);
extern void lv_user_gui_init(void);
extern void ui_init( void );
static volatile bool s_lvgl_initialized = false;
static struct rt_thread lvgl_thread;
rt_sem_t write_sem;
rt_sem_t correction_write_sem;


ALIGN(RT_ALIGN_SIZE)
static rt_uint8_t lvgl_thread_stack[PKG_LVGL_THREAD_STACK_SIZE];
static void lvgl_thread_entry(void *parameter)
{
	  led_init();
    lv_init();
	  lv_port_disp_init();
    lv_port_indev_init();
    ui_init();
	  s_lvgl_initialized = true;
    /* handle the tasks of LVGL */
    while(1)
    {
			 
				lv_task_handler();
        rt_thread_mdelay(5);
			
    }
}



ALIGN(RT_ALIGN_SIZE)
static char thread4_stack[4096];
static struct rt_thread thread4;

static void RecNoSpace(void)
{
    uint8_t kind;

    kind = 0U;
    if ((UsbMsc_HostOn() != 0U) || (FatFs_IsMounted() == 0U))
    {
        kind = 1U;
    }
    switch (kind)
    {
        case 1U:
            lv_msgbox(_("sd_error"));
            break;
        default:
            lv_msgbox(_("Insufficient_memory"));
            break;
    }
}

static void thread4_entry(void *parameter)
{
    static char file_path[64];
    static FIL  file_obj;
    char buf[64];
    char buff[64];
    char code[8];
    FRESULT err;
    uint8_t step;
    DWORD free_sz;
    extern DWORD space_sd[2];
    extern DWORD get_disk_free_space(DWORD* space_data);

    (void)parameter;
    err = FR_OK;
    while (1)
    {
        if (rt_sem_take(write_sem, RT_WAITING_FOREVER) == RT_EOK)
        {
            rt_kprintf("save record\n");
            rt_memset(file_path, 0, sizeof(file_path));
            rt_memcpy(file_path, get_project_no(), rt_strlen(get_project_no()));
            strncat(file_path, get_device_id(), strlen(get_device_id()));
            strncat(file_path, get_year_mon_day(), strlen(get_year_mon_day()));
            strncat(file_path, ".CSV", strlen(".CSV"));
            rt_memset(buf, 0, sizeof(buf));
            step = 0U;
            free_sz = 0U;
            switch (get_sd_sta() ? 1U : 0U)
            {
                case 0U:
                    step = 1U;
                    break;
                default:
                    switch (UsbMsc_HostOn())
                    {
                        case 0U:
                            free_sz = get_disk_free_space(space_sd);
                            switch ((free_sz > 2048U) ? 1U : 0U)
                            {
                                case 1U:
                                    step = 0U;
                                    break;
                                default:
                                    step = 3U;
                                    break;
                            }
                            break;
                        default:
                            step = 2U;
                            break;
                    }
                    break;
            }
            switch (step)
            {
                case 0U:
                    snprintf(buf, sizeof(buf), "%s,%s,%s,%s,%s,%s,%s,\r\n",
                             get_time_for_data_record(), get_project_no(), get_device_id(),
                             get_location(), get_inpector(), get_cur_mval_share(),
                             get_auto_gas_reading(0, get_unit())->Unit);
                    rt_kprintf("content:\n%s\n", buf);
                    err = Write_Data_to_File(&file_obj, file_path, buf);
                    if (err != FR_OK)
                    {
                        rt_memset(buff, 0, 64);
                        rt_memcpy(buff, _("write_error"), rt_strlen(_("write_error")));
                        strcat(buff, "  ");
                        strcat(buff, _("error_code"));
                        snprintf(code, sizeof(code), ":%d", err);
                        strcat(buff, code);
                        lv_msgbox(buff);
                    }
                    break;
                case 1U:
                    lv_msgbox(_("sd_error"));
                    break;
                case 2U:
                    break;
                default:
                    RecNoSpace();
                    break;
            }
        }
    }
}







/*!
 * @brief RTOS tick hook.
 */
void vApplicationTickHook(void)
{
    if (s_lvgl_initialized)
    {
        lv_tick_inc(1);
    }
}


// ��ȷ�Ļص���������Ӧƥ�� lv_log_print_g_cb_t ����
void lvgl_log_cb( const char * buf) 
{
    rt_kprintf("[LVGL] WARN: %s\n", buf);
}


int lvgl_thread_init(void)
{
    rt_err_t err;
	  rt_kprintf("lvgl_thread_init....\n");
	  //�����ļ�д�ź���
    write_sem = rt_sem_create("write_sem",0,RT_IPC_FLAG_PRIO); 
	  if(write_sem)
		{
				rt_kprintf("write_sem created\n");
		}
   
		//��������д�ź�������
		correction_write_sem = rt_sem_create("correction_write_sem",0,RT_IPC_FLAG_PRIO); 
	  if(correction_write_sem)
		{
				rt_kprintf("correction_write_sem created\n");
		}

		//����LVGL����
    err = rt_thread_init(&lvgl_thread, "LVGL", 
		                                    lvgl_thread_entry, 
		                                    RT_NULL, 
		                                    &lvgl_thread_stack[0], 
		                                    sizeof(lvgl_thread_stack),11,10); 
    if(err != RT_EOK)
    {
        rt_kprintf("Failed to create LVGL thread");
        return -1;
    }
    rt_thread_startup(&lvgl_thread);
    
    //������¼����д����
		err = rt_thread_init(&thread4, 
	                       "thread4", 
	                       thread4_entry, 
	                       RT_NULL, 
	                       &thread4_stack[0],
	                       sizeof(thread4_stack),17,50); 
    if(err != RT_EOK)
    {
        rt_kprintf("Failed to create thread4");
        return -1;
    }
    rt_thread_startup(&thread4);
		

		

    return 0;
}
 

