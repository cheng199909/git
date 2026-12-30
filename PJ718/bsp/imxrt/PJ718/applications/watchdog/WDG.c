
#include "io_control.h"
#include <rtthread.h>
#include <rtdevice.h>

#define WDT_DEVICE_NAME    "wdog3"   

static rt_device_t wdg_dev;   
static rt_thread_t wdg_feed_thread;

static void feed_dog(void *parameter)
{
    while(1)
		{
			rt_device_control(wdg_dev, RT_DEVICE_CTRL_WDT_KEEPALIVE, NULL);
			rt_thread_mdelay(100);
		}
}


//看门狗任务
int wdt_task()
{
    rt_err_t ret = RT_EOK;
    /* 开机 ui_init 建多屏较慢；2s 过紧易在黑屏阶段复位。喂狗仍 100ms 一次 */
    uint16_t timeout = 8000;
    char device_name[RT_NAME_MAX];   
    rt_strncpy(device_name, WDT_DEVICE_NAME, RT_NAME_MAX);
    rt_kprintf("wdt_task init....\n");
    wdg_dev = rt_device_find(device_name);
    if (!wdg_dev)
    {
        rt_kprintf("find %s failed!\n", device_name);
        return RT_ERROR;
    }
  
    ret = rt_device_init(wdg_dev);
    if (ret != RT_EOK)
    {
        rt_kprintf("initialize %s failed!\n", device_name);
        return RT_ERROR;
    }

    ret = rt_device_control(wdg_dev, RT_DEVICE_CTRL_WDT_SET_TIMEOUT, &timeout);
    if (ret != RT_EOK)
    {
        rt_kprintf("set %s timeout failed!\n", device_name);
        return RT_ERROR;
    }

	  ret = rt_device_control(wdg_dev, RT_DEVICE_CTRL_WDT_START, RT_NULL);
		
		if (ret != RT_EOK)
    {

        rt_kprintf("start %s failed!\n", device_name);
        return -RT_ERROR;
    }
    

		
		wdg_feed_thread = rt_thread_create("feed-dog-task",feed_dog,NULL,512,31,10);
		if (wdg_feed_thread != RT_NULL)
		{
			  rt_thread_startup(wdg_feed_thread);
			  rt_kprintf("watch dog startup\n");
		}
		else
		{
			return -1;
		}
	  return ret;
}


static void stop_feed_dog(void)
{
	  if(wdg_feed_thread != NULL)
		{
		   rt_thread_delete(wdg_feed_thread);
	  }
}


 
