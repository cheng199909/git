/*
 * Copyright (c) 2006-2018,forlinx
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2019-03-01     zhang        first version
 */
 
#include <rtdevice.h>
#include "led.h"
#include "io_control.h"
#include "i2c_devices.h"

int led_init()
{
    /* 初始化系统LED*/
    rt_pin_mode(LED_PIN, PIN_MODE_OUTPUT);
	
	  
    return 0;
}

int led_on(rt_base_t pin)
{
	rt_pin_write(pin, PIN_HIGH);
  return 0;
}
int led_off(rt_base_t pin)
{
	rt_pin_write(pin, PIN_LOW);
  return 0;
}


int led_toggle(rt_base_t pin)
{
	  rt_pin_write(pin, !rt_pin_read(pin));
    return 0;
}


typedef enum 
{
    LED_OFF,
    LED_ON,
	  LED_TOGGLE
} LEDState;

typedef struct 
{
	  rt_base_t pin;
    LEDState state;
    unsigned int on_duration;   // in milliseconds
    unsigned int off_duration;  // in milliseconds
    unsigned int counter;       // in milliseconds
} LEDControl;

void updateLEDState(volatile LEDControl* led) 
{
    if (led->state == LED_ON) 
		{
        if (led->counter >= led->on_duration) 
				{
            led->state = LED_OFF;
            led->counter = 0;
					  rt_pin_write(led->pin, PIN_LOW);
        }
				if(led->off_duration ==-1 || led->on_duration == -1)
				{
							rt_pin_write(led->pin, PIN_HIGH);
				}
    } 
		else if(led->state == LED_OFF)
		{
        if (led->counter >= led->off_duration) 
				{
            led->state = LED_ON;
            led->counter = 0;
					  rt_pin_write(led->pin, PIN_HIGH);
        }
				if(led->off_duration == -1 || led->on_duration == -1)
				{
							rt_pin_write(led->pin, PIN_LOW);
				}
    }
		else if(led->state == LED_TOGGLE)
		{
			  if (led->counter >= led->off_duration) 
				{
            led->counter = 0;
					  rt_pin_write(led->pin, !rt_pin_read(led->pin));
        }
		}
}


void led_sta_update(volatile LEDControl* led) 
{
    led->counter++;
    updateLEDState(led);
}


ALIGN(RT_ALIGN_SIZE)
static char thread3_stack[512];
static struct rt_thread thread3;
static rt_thread_t get_cpu_use_thread = RT_NULL;
static void thread3_entry(void *parameter)
{
	  led_init();
		volatile LEDControl sys_led      = {LED_PIN,   LED_OFF, 1,  300, 0 };
   
    while(1)
    {
			 
			 led_sta_update(&sys_led);

       rt_thread_mdelay(50);  
       
		}
}


void led_task(void)
{
	  rt_kprintf("led_task init....\n");
		//创建系统工作状态指示灯任务
		rt_thread_init(&thread3,
                   "led",
                   thread3_entry,
                   RT_NULL,
                   &thread3_stack[0],
                   sizeof(thread3_stack), 22, 50);
    rt_thread_startup(&thread3);
		
}