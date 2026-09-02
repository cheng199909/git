/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2018-02-08     Zhangyihong  the first version
 * 2018-10-29     XY
 */
#include "drv_touch.h"
#include "io_control.h"
#include "parameter.h"  
#include "board.h"
#define TOUCH_I2C_NAME  "i2c1"
#ifndef TOUCH_SAMPLE_HZ
#define TOUCH_SAMPLE_HZ (100)
#endif
#ifndef TOUCH_I2C_NAME
#error "Please define touch i2c name!"
#endif
#ifdef PKG_USING_GUIENGINE
#endif
#if 0
#define TPDEBUG     rt_kprintf
#else
#define TPDEBUG(...)
#endif


static rt_slist_t _driver_list;
static struct rt_i2c_bus_device *i2c_bus = RT_NULL;
struct rt_messagequeue *mq = RT_NULL;
rt_uint8_t mq_init_flag = 0;



static void post_down_event(rt_uint16_t x, rt_uint16_t y, rt_uint32_t id)
{
#ifdef PKG_USING_GUIENGINE

    struct rt_event_touch emouse;//rtgui_event_touch
    emouse.event = kTouch_Down;
    emouse.x = x;
    emouse.y = y;
    emouse.ts = rt_tick_get();
    emouse.id = id;
    if(mq_init_flag)
    rt_mq_send(mq, &emouse, sizeof(struct rt_event_touch));
    TPDEBUG("[TP] touch down [%d, %d]\n", emouse.x, emouse.y);
#endif
}

static void post_motion_event(rt_uint16_t x, rt_uint16_t y, rt_uint32_t id)
{
#ifdef PKG_USING_GUIENGINE
	struct rt_event_touch emouse;
	  emouse.event = kTouch_Contact;
    emouse.x = x;
    emouse.y = y;
    emouse.ts = rt_tick_get();
    emouse.id = id;
	  if(mq_init_flag)
	     rt_mq_send(mq, &emouse, sizeof(struct rt_event_touch));
    TPDEBUG("[TP] touch motion [%d, %d]\n", emouse.x, emouse.y);
#endif
}

static void post_up_event(rt_uint16_t x, rt_uint16_t y, rt_uint32_t id)
{
#ifdef PKG_USING_GUIENGINE
 	  struct rt_event_touch emouse;
	  emouse.event = kTouch_Up;
    emouse.x = x;
    emouse.y = y;
    emouse.ts = rt_tick_get();
    emouse.id = id;
		if(mq_init_flag)
		rt_mq_send(mq, &emouse, sizeof(struct rt_event_touch));

    TPDEBUG("[TP] touch up [%d, %d]\n", emouse.x, emouse.y);
#endif
}

void touch_run(void* parameter)
{   
    rt_tick_t emouse_id = 0;
    struct touch_message msg;
    rt_slist_t *driver_list = NULL;
    struct touch_driver *current_driver = RT_NULL;
    i2c_bus = rt_i2c_bus_device_find(TOUCH_I2C_NAME);
    RT_ASSERT(i2c_bus);
	  
    if( rt_device_open(&i2c_bus->parent, RT_DEVICE_OFLAG_RDWR) == RT_EOK)
    {
			  rt_kprintf("[TP] device open ok \n");
    }
    else
		{
				rt_kprintf("[TP] device open failed .\n");
			  return;
		}
    rt_slist_for_each(driver_list, &_driver_list)
    {
        current_driver = (struct touch_driver *)driver_list;
			  rt_kprintf("probe\n");
        if(current_driver->probe(i2c_bus) == RT_TRUE)
        {
					  rt_kprintf("[TP]  touch pad or driver find.\n");
            break;
        }
        current_driver = RT_NULL;
    }
    if(current_driver == RT_NULL)
    {
        rt_kprintf("[TP] No touch pad or driver.\n");
        rt_device_close((rt_device_t)i2c_bus);
        return;
    }
    rt_kprintf("ready to init touch pad.\n");
    current_driver->ops->init(i2c_bus);
    msg.flag = 0;
    while (1)
    {
							if(current_driver->ops->read_point(&msg) == RT_EOK)
							{
									post_motion_event(msg.x, msg.y, emouse_id);
							}
					    rt_thread_mdelay(20);
    }
}

rt_err_t rt_touch_drivers_register(touch_driver_t drv)
{
    RT_ASSERT(drv != RT_NULL);
    RT_ASSERT(drv->ops   != RT_NULL);
    RT_ASSERT(drv->probe != RT_NULL);
    rt_slist_append(&_driver_list, &drv->list);
    return RT_EOK;
}

static int rt_touch_list_init(void)
{
    rt_slist_init(&_driver_list);
    return RT_EOK;
}
INIT_BOARD_EXPORT(rt_touch_list_init);

int rt_touch_init(void)
{
    rt_thread_t thread = RT_NULL;
    thread = rt_thread_create("touch", touch_run, RT_NULL, 1024,0,5);
    if(thread)
    {
        return rt_thread_startup(thread);
    }
    return RT_ERROR;
}
//INIT_APP_EXPORT(rt_touch_init);

int rt_touch_mq_init(struct rt_messagequeue *touch_mq, struct rt_event_touch *touch_msg_pool,rt_uint32_t pool_size)
{
	   rt_err_t result;	
	   mq = touch_mq;
	   result = rt_mq_init(mq,
                        "mqt",
                        touch_msg_pool,             
                        sizeof(struct rt_event_touch),                  
                        pool_size,        
                        RT_IPC_FLAG_FIFO); 

    if (result != RT_EOK)
    {
        rt_kprintf("message queue init failed.\n");
        return -1;
    }	
	  mq_init_flag = 1;	
		return 0;
}

int rt_touch_mq_deinit(void)
{
	mq_init_flag = 0;
	rt_mq_detach(mq);
	return 0;
}

int rt_touch_read(rt_uint16_t addr, void *cmd_buf, size_t cmd_len, void *data_buf, size_t data_len)
{
    struct rt_i2c_msg msgs[2];
    rt_size_t size;
    msgs[0].addr  = addr;
    msgs[0].flags = RT_I2C_WR;
    msgs[0].buf   = cmd_buf;
    msgs[0].len   = cmd_len;
    msgs[1].addr  = addr;
    msgs[1].flags = RT_I2C_RD;
    msgs[1].buf   = data_buf;
    msgs[1].len   = data_len;
	  size = rt_i2c_transfer(i2c_bus, msgs, 2);
    if (size == 2)
        return 0;
    else
        return -1;
}

int rt_touch_write(rt_uint16_t addr, void *data_buf, size_t data_len)
{
    struct rt_i2c_msg msgs[1];
    msgs[0].addr  = addr;
    msgs[0].flags = RT_I2C_WR;
    msgs[0].buf   = data_buf;
    msgs[0].len   = data_len;
    if (rt_i2c_transfer(i2c_bus, msgs, 1) == 1)
        return 0;
    else
        return -1;
}
