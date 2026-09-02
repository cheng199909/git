#include "rtc.h"
#include <rthw.h>
#include <rtthread.h>
#include "DIALOG.h"
#include "public.h"

//不用
#if 0
real_time_t real_time_data;


char* get_time(void)
{
		return real_time_data.real_time;
}
 
char* get_time_01(void)
{
		return real_time_data.real_time_01;
}

char* get_year(void)
{
		return real_time_data.year;
}

char* get_month(void)
{
		return real_time_data.month;
}


char* get_day(void)
{
		return real_time_data.day;
}

char* get_week(void)
{
		return real_time_data.week;
}

char* get_hour(void)
{
		return real_time_data.hour;
}

char* get_min(void)
{
		return real_time_data.min;
}

 

uint8_t get_min_dec(void)
{
		return atoi(real_time_data.min);
}


uint8_t get_sec_dec(void)
{
		return atoi(real_time_data.sec);
}

ALIGN(RT_ALIGN_SIZE)
static char thread_rtc_entry_stack[1024];
static struct rt_thread thread_rtc;
static void thread_rtc_entry(void *parameter)
{
    struct rt_device *rtc_device;
	  rtc_device = rt_device_find("rtc");
	  set_time_t* set_time;
	  set_time = get_set_time();
	  if(RT_NULL != rtc_device)
	  {
			  rt_kprintf("rtc device found!\n");
	  }
		else
		{
				 rt_kprintf("rtc device not found!\n");
		}
    while (1)
    {
			 //如果时间被更改，将新的时间写入IC
			 if(set_time->time_changed_sta)
			 {
				    set_time->time_changed_sta = RT_FALSE;
				    rt_enter_critical();
						rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_SET_TIME, (set_time_t*)set_time);
				    rt_exit_critical();
			 }
 		   rtc_device->control(rtc_device,RT_DEVICE_CTRL_RTC_GET_TIME, (real_time_t*)&real_time_data);
       rt_thread_mdelay(500);
    }
}

void rtc_task(void)
{
		rt_thread_init(&thread_rtc,
									 "rtc",
									 thread_rtc_entry,
									 RT_NULL,
									 &thread_rtc_entry_stack[0],
									 sizeof(thread_rtc_entry_stack),4,100);
    rt_thread_startup(&thread_rtc);
}
#endif