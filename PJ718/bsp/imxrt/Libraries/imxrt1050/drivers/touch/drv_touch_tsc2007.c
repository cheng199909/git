/*
 * Copyright (c) 2006-2018, RT-Thread Development Team
 *
 * SPDX-License-Identifier: Apache-2.0
 *
 * Change Logs:
 * Date           Author       Notes
 * 2017-08-08     Yang         the first version
 * 2018-10-29     XY
 */

#include <rthw.h>
#include <rtthread.h>
#include <rtdevice.h>
#include "drv_touch.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"
#include "fsl_lpi2c.h"
#include "drv_i2c.h"
//5寸屏GT917S驱动配置
uint8_t CTP_CFG_GT917S[] ={ 
  0x97,0x20,0x03,0xE0,0x01,0x0A,0x35,0x04,0x00,0x69,
  0x09,0x0F,0x50,0x32,0x33,0x11,0x00,0x32,0x11,0x11,
  0x28,0x8C,0xAA,0xDC,0x58,0x04,0x00,0x00,0x1E,0x3C,
  0x00,0x00,0x00,0x31,0x00,0x00,0x00,0x00,0x00,0x40,
  0x32,0x00,0x00,0x50,0x38,0x00,0x8D,0x20,0x16,0x4E,
  0x4C,0x7C,0x05,0x28,0x3E,0x28,0x0D,0x43,0x24,0x00,
  0x01,0x39,0x6B,0xC0,0x94,0x84,0x2D,0x00,0x54,0xB0,
  0x41,0x9D,0x49,0x8D,0x52,0x7F,0x5A,0x75,0x62,0x6C,
  0x42,0x50,0x14,0x00,0x00,0x00,0x00,0xF0,0x50,0x3C,
  0x88,0x88,0x27,0x50,0x3C,0x00,0x00,0x00,0x00,0x00,
  0x00,0x00,0x00,0x00,0x00,0x00,0x50,0x00,0x02,0x78,
  0x0A,0x50,0xFF,0xE4,0x04,0x00,0x00,0x00,0x00,0x00,
  0x00,0x00,0x00,0x3C,0xB0,0x00,0x00,0x00,0x00,0x00,
  0x00,0x00,0x00,0x00,0x00,0x56,0xA2,0x07,0x50,0x1E,
  0x05,0x06,0x07,0x08,0x09,0x0A,0x0B,0x0C,0x0D,0x0E,
  0x0F,0x10,0x12,0x15,0x16,0x17,0x18,0x19,0x1A,0x1B,
  0x1D,0x1F,0xFF,0xFF,0xFF,0xFF,0xFF,0xFF,0xFF,0xFF,
  0xFF,0xFF,0x1F,0x1E,0x1D,0x1C,0x1B,0x1A,0x19,0x18,
  0x17,0x15,0x14,0x13,0x12,0xFF,0xFF,0xFF,0xFF,0xFF,
  0xFF,0xFF,0xFF,0xFF,0x00,0x30,0x7F,0x7F,0x7F,0xFF,
  0x54,0x64,0x00,0x80,0x46,0x07,0x50,0x3C,0x32,0x14,
  0x0A,0x64,0x32,0x00,0x00,0x00,0x00,0x11,0x02,0x62,
  0x32,0x03,0x14,0x50,0x0C,0xE2,0x14,0x50,0x00,0x54,
  0x10,0x00,0x32,0xA2,0x07,0x64,0xA4,0xB6,0x01
};
#define FIRE_5INCH_TOUCH_ADDR 0xBA
#define GTP_ADDR_LENGTH       2
#define GTP_CONFIG_MIN_LENGTH 186
#define GTP_CONFIG_MAX_LENGTH 256
#define CFG_GROUP_LEN(p_cfg_grp)  (sizeof(p_cfg_grp) / sizeof(p_cfg_grp[0]))
#define TP_INT_PIN 54       /* GPIO_AD_B0_11 */  //IOMUXC_GPIO_AD_B0_11_GPIO1_IO11
#define TP_RST_PIN 45       /* GPIO_AD_B0_02 */




//typedef enum TSC2007_CMD_12BIT          //
//{
 //  SteupCMD = 0xB0U,         /* 启动命令*/
  #define  Measure_X  0xC4U       /*测量X_position */
  #define  Measure_Y  0xD4U      /*测量Y_position  */
  #define  Measure_Z1 0xE4U     /*测量Z1_position */
	#define  Measure_Z2  0XF4U    /*测量Z2_position */
//}TSC2007_CMD_12BIT_t;


#if 0
#define TPDEBUG     rt_kprintf
#else
#define TPDEBUG(...)
#endif

static struct touch_driver GT917S_driver;


typedef struct _touch_point
{
    touch_event_t TOUCH_EVENT;  /*!< Indicates the state or event of the touch point. */
    uint8_t TOUCH_ID;           /*!< Id of the touch point. This numeric value stays constant between down and up event. */
    uint16_t TOUCH_X;           /*!< X coordinate of the touch point */
    uint16_t TOUCH_Y;           /*!< Y coordinate of the touch point */
} touch_point_t;



//#define TOUCH_POINT_GET_EVENT(T)    ((touch_event_t)((T).XH >> 6))
//#define TOUCH_POINT_GET_ID(T)       ((T).YH >> 4)
//#define TOUCH_POINT_GET_X(T)        ((((T).XH & 0x0f) << 8) | (T).XL)
//#define TOUCH_POINT_GET_Y(T)        ((((T).YH & 0x0f) << 8) | (T).YL)






static void GT917S_isr_enable(rt_bool_t enable)
{
    if(enable == RT_TRUE)
    {
        rt_pin_irq_enable(TP_INT_PIN, PIN_IRQ_ENABLE);
    }
    else
    {
        rt_pin_irq_enable(TP_INT_PIN, PIN_IRQ_DISABLE);
    }
}

static int GT917S_read_touch(touch_point_t *dp)
{
    rt_uint8_t cmd = Measure_X;//
    rt_uint8_t  touch_data[2];
	  uint32_t  X_VAL = 0; 
	  uint32_t  Y_VAL = 0;
	  uint32_t  Z1_VAL = 0;
//	  uint32_t  Z2_VAL = 0;
	
	  cmd = Measure_X;
    if (rt_touch_read(FIRE_5INCH_TOUCH_ADDR, &cmd, 1, &touch_data, 2) != 0)//sizeof(ft5406_touch_data_t)
			  
        return -1;		
    X_VAL = ((uint16_t)(touch_data[0])<<4)|(touch_data[1]>>4);
		cmd = Measure_Y;
    if (rt_touch_read(FIRE_5INCH_TOUCH_ADDR, &cmd, 1, &touch_data, 2) != 0)//sizeof(ft5406_touch_data_t)
        return -1;
		Y_VAL = ((uint16_t)(touch_data[0])<<4)|(touch_data[1]>>4);
		cmd = Measure_Z1;
    if (rt_touch_read(FIRE_5INCH_TOUCH_ADDR, &cmd, 1, &touch_data, 2) != 0)//sizeof(ft5406_touch_data_t)
        return -1;
		Z1_VAL = ((uint16_t)(touch_data[0])<<4)|(touch_data[1]>>4);
//		cmd = Measure_Z2;
//    if (rt_touch_read(FT5x06_TS_ADDR, &cmd, 1, &touch_data, 2) != 0)//sizeof(ft5406_touch_data_t)
//        return -1;
//		Z2_VAL = ((uint16_t)(touch_data[0])<<4)|(touch_data[1]>>4);
		
		//rt_thread_delay(10);
		cmd=0x00;
			if(rt_touch_write(FIRE_5INCH_TOUCH_ADDR,&cmd,1)!=0)
		  {
			  rt_kprintf("[TP] TSC2007 rt_touch_write faild  \n");
		  }

		//rt_kprintf("[TP] TSC2007 touch_data X =  %d , Y = %d ,Z1 = %d ,Z2 = %d , \n",X_VAL,Y_VAL,Z1_VAL,Z2_VAL);
			//rt_thread_mdelay(1);
			rt_thread_delay(1);

	  dp->TOUCH_X     = X_VAL;
    dp->TOUCH_Y     = Y_VAL;
		if(Z1_VAL>100)
		{
      dp->TOUCH_EVENT = kTouch_Down;
		}
		else
		{
			dp->TOUCH_EVENT = kTouch_Up;
		}

	//	  rt_thread_delay(5);
	//		ft5x06_isr_enable(RT_TRUE);
		
		
   // dp->TOUCH_ID    = TOUCH_POINT_GET_ID(touch_data.TOUCH);	
		
//    dp->TOUCH_X     = TOUCH_POINT_GET_Y(touch_data.TOUCH);
//    dp->TOUCH_Y     = TOUCH_POINT_GET_X(touch_data.TOUCH);
//    dp->TOUCH_EVENT = TOUCH_POINT_GET_EVENT(touch_data.TOUCH);
//    dp->TOUCH_ID    = TOUCH_POINT_GET_ID(touch_data.TOUCH);

//    if (dp->TOUCH_EVENT == 3) return -1;

//    if (touch_data.TD_STATUS != 0)
        return 0;
//    else
//        return -1;
}



static void GT917S_touch_isr(void *parameter)
{
    TPDEBUG("[TP] GT917S_touch_isr\n");
    GT917S_isr_enable(RT_FALSE);
    rt_sem_release(GT917S_driver.isr_sem);
}

static rt_err_t GT917S_read_point(touch_message_t msg) 
{
    touch_point_t dp;
    if (GT917S_read_touch(&dp) != 0)
    {
        msg->event = TOUCH_EVENT_UP;
    }
    else
    {
        if (dp.TOUCH_EVENT == kTouch_Up)
        {
            msg->event = TOUCH_EVENT_UP;
        }
        else if (dp.TOUCH_EVENT == kTouch_Down)
        {
					  if(msg->flag)
						{
							msg->event = TOUCH_EVENT_MOVE;
						}
						else
						{
              msg->event = TOUCH_EVENT_DOWN;
						}
        }
        else
        {
            msg->event = TOUCH_EVENT_UP;
        }
    }

//    msg->x = dp.TOUCH_X;
//    msg->y = dp.TOUCH_Y;
		
	//	rt_kprintf(" TSC2007 rt_touch \n");

    TPDEBUG("[TP] [%d, %d] %s\n", msg->x, msg->y,
            msg->event == TOUCH_EVENT_DOWN ? "DOWN" : (msg->event == TOUCH_EVENT_MOVE ? "MOVE" : (msg->event == TOUCH_EVENT_UP ? "UP" : "NONE")));
		

    if (msg->event != TOUCH_EVENT_UP)
    {
			  msg->flag = 1;
			  msg->x = dp.TOUCH_X;
        msg->y = dp.TOUCH_Y;
        rt_sem_release(GT917S_driver.isr_sem);
    }
    else
    {
			msg->flag = 0;
			GT917S_isr_enable(RT_TRUE);
    }
    return RT_EOK;
}



static void GT917S_init(struct rt_i2c_bus_device *i2c_bus)
{
	  struct rt_i2c_msg msgs;
    msgs.addr = FIRE_5INCH_TOUCH_ADDR;
    msgs.flags = RT_I2C_WR;
    
	  rt_device_t i2c_dev = rt_device_find("i2c1");
	  if (i2c_dev == RT_NULL)
    {
        rt_kprintf("search i2c device faild\n");
        return  ;
    }
	  int32_t i = 0;
	  int32_t ret = -1;
	  int32_t retry = 0;
    uint16_t check_sum = 0;
	  const uint8_t* cfg_info;
  	uint8_t* config;
	  uint8_t cfg_info_len;
	  uint8_t cfg_num =0 ;		//需要配置的寄存器个数
    GT917S_driver.isr_sem = rt_sem_create("GT917S", 0, RT_IPC_FLAG_FIFO);
    RT_ASSERT(GT917S_driver.isr_sem);
	  rt_pin_mode(TP_INT_PIN, PIN_MODE_OUTPUT);
	  rt_pin_mode(TP_RST_PIN, PIN_LOW);
	  rt_pin_write(TP_RST_PIN, PIN_LOW);
	  rt_pin_write(TP_INT_PIN, PIN_LOW);
	  rt_thread_delay(RT_TICK_PER_SECOND / 50);
	  rt_pin_write(TP_RST_PIN, PIN_HIGH);
	  rt_thread_delay(RT_TICK_PER_SECOND / 50);
    rt_pin_attach_irq(TP_INT_PIN, PIN_IRQ_MODE_LOW_LEVEL, GT917S_touch_isr, &GT917S_driver);//PIN_IRQ_MODE_FALLING
    rt_pin_irq_enable(TP_INT_PIN, PIN_IRQ_ENABLE);
    rt_thread_delay(RT_TICK_PER_SECOND / 5);
	  cfg_info =  CTP_CFG_GT917S; //指向寄存器配置
    cfg_info_len = CFG_GROUP_LEN(CTP_CFG_GT917S);//计算配置表的大小  
	  memset(&config[GTP_ADDR_LENGTH], 0, GTP_CONFIG_MAX_LENGTH);
    memcpy(&config[GTP_ADDR_LENGTH], cfg_info, cfg_info_len);
    cfg_num = cfg_info_len;
	  /*根据LCD的扫描方向设置分辨率*/
		config[GTP_ADDR_LENGTH+1] = 800 & 0xFF;
		config[GTP_ADDR_LENGTH+2] = 800 >> 8;
		config[GTP_ADDR_LENGTH+3] = 480 & 0xFF;
		config[GTP_ADDR_LENGTH+4] = 480 >> 8;
		for (i = GTP_ADDR_LENGTH; i < (cfg_num+GTP_ADDR_LENGTH -3); i += 2) 
    {
      check_sum += (config[i] << 8) + config[i + 1];
    }
    
    check_sum = 0 - check_sum;
     
    //更新checksum
    config[(cfg_num+GTP_ADDR_LENGTH -3)] = (check_sum >> 8) & 0xFF;
    config[(cfg_num+GTP_ADDR_LENGTH -2)] = check_sum & 0xFF;
    config[(cfg_num+GTP_ADDR_LENGTH -1)] = 0x01;
		//写入配置信息
	  msgs.buf = config;
    msgs.len = cfg_num + GTP_ADDR_LENGTH+2;	 
		for (retry = 0; retry < 5; retry++)
		{
			rt_i2c_transfer((struct rt_i2c_bus_device *)i2c_dev, &msgs, 1);
			if (ret > 0)
			{
				break;
			}
		}
		rt_thread_delay(RT_TICK_PER_SECOND / 5);		//延迟等待芯片更新
  
}

static void GT917S_deinit(void)
{
    if (GT917S_driver.isr_sem)
    {
        rt_sem_delete(GT917S_driver.isr_sem);
        GT917S_driver.isr_sem = RT_NULL;
    }
}

struct touch_ops GT917S_ops =
{
    GT917S_init,
    GT917S_deinit,
    GT917S_read_point,
};

static void GT917S_hw_reset(void)
{
	  return;
}

static rt_bool_t GT917S_probe(struct rt_i2c_bus_device *i2c_bus)
{
    rt_uint16_t cmd = 0xB0;

    GT917S_hw_reset();

		if(rt_touch_write(FIRE_5INCH_TOUCH_ADDR,&cmd,1)== 0)
		{
		    rt_kprintf("[TP] tsc2007 Touch sucess \n");
		}
		cmd = 0X00;
		if(rt_touch_write(FIRE_5INCH_TOUCH_ADDR,&cmd,1)== 0)
		{
			  rt_kprintf("[TP] tsc2007 Touch sucess \n");
		}
    return RT_TRUE;
}

int GT917S_driver_register(void)
{
    GT917S_driver.probe = GT917S_probe;
    GT917S_driver.ops = &GT917S_ops;
    GT917S_driver.user_data = RT_NULL;
    rt_touch_drivers_register(&GT917S_driver);
    return 0;
}
INIT_ENV_EXPORT(GT917S_driver_register);
