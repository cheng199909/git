
#include "io_control.h"
#include <rtthread.h>
#include <rtdevice.h>

#define HWTIMER_DEV_NAME   "gpt2"     
 
rt_device_t hw_dev = RT_NULL;  

static rt_thread_t hwtimer_thread;
static rt_bool_t  flag = true;
rt_uint64_t countdown_seconds = 0;

rt_uint64_t get_precise_count()
{
		return countdown_seconds;
}

static rt_err_t timeout_cb(rt_device_t dev, rt_size_t size)
{
		if(flag)
		{
			  flag = !flag;
		   	rt_pin_write(DONE_PIN, PIN_HIGH);
		}	
		else
		{
			  flag = !flag;
				rt_pin_write(DONE_PIN, PIN_LOW);
		}
		countdown_seconds++;
    return 0;
}



static int hwtimer(int argc, char *argv[])
{
    rt_err_t ret = RT_EOK;
    rt_hwtimerval_t timeout_s;      
    rt_hwtimer_mode_t mode;         

    hw_dev = rt_device_find(HWTIMER_DEV_NAME);
    if (hw_dev == RT_NULL)
    {
        rt_kprintf("hwtimer sample run failed! can't find %s device!\n", HWTIMER_DEV_NAME);
        return RT_ERROR;
    }

    ret = rt_device_open(hw_dev, RT_DEVICE_OFLAG_RDWR);
    if (ret != RT_EOK)
    {
        rt_kprintf("open %s device failed!\n", HWTIMER_DEV_NAME);
        return ret;
    }

    rt_device_set_rx_indicate(hw_dev, timeout_cb);

    mode = HWTIMER_MODE_PERIOD;
    ret = rt_device_control(hw_dev, HWTIMER_CTRL_MODE_SET, &mode);
    if (ret != RT_EOK)
    {
        rt_kprintf("set mode failed! ret is :%d\n", ret);
        return ret;
    }

    timeout_s.sec = 1;      
    timeout_s.usec = 0;     

    if (rt_device_write(hw_dev, 0, &timeout_s, sizeof(timeout_s)) != sizeof(timeout_s))
    {
        rt_kprintf("set timeout value failed\n");
        return RT_ERROR;
    }

    //rt_thread_mdelay(3500);

    rt_device_read(hw_dev, 0, &timeout_s, sizeof(timeout_s));
    rt_kprintf("Read: Sec = %d, Usec = %d\n", timeout_s.sec, timeout_s.usec);
    return ret;
}

int hwtimer_init(void)
{
		rt_pin_mode(DONE_PIN, PIN_MODE_OUTPUT);
		//rt_pin_mode(WAKE_PIN,PIN_MODE_INPUT_PULLUP);
		//rt_pin_attach_irq(WAKE_PIN, PIN_IRQ_MODE_RISING, feed_hardware_watchdog, NULL);
		//rt_pin_irq_enable(WAKE_PIN, PIN_IRQ_ENABLE);
		hwtimer_thread = rt_thread_create("hwtimer",(void *)hwtimer,NULL,521,3,20);
		if(hwtimer_thread != RT_NULL)
		{
		    rt_thread_startup(hwtimer_thread);
		}
		else
		{
		    return RT_ERROR;
		}
		return 0;
}

static void stop_hwtimer(void)
{
	if(rt_device_close(hw_dev) == RT_EOK)
	{
			flag = RT_FALSE;
			rt_kprintf("hwtimer was stoped!\n");
	}
	else
	{
			rt_kprintf("please try again!\n");
	}
}
//MSH_CMD_EXPORT(hwtimer, hwtimer);
//MSH_CMD_EXPORT(stop_hwtimer,stop hwtimer);