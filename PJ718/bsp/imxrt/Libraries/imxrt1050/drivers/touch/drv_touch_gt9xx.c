/*
 * Copyright (c) 2006-2018, RAYGE INSTRUMENT
 *
 *
 * Change Logs:
 * Date           Author       Notes
 * 2023-02-08     WANGHONGYE  the first version
 */
 
#include <rthw.h>
#include <rtthread.h>
#include "drv_touch.h"
#include "string.h"
#include "drv_pin.h"
#include "fsl_iomuxc.h"
#include "fsl_gpio.h"
#include "pad_config.h"
#include "board.h"
#include "./delay/core_delay.h"  
 
#ifndef IIC_RETRY_NUM
#define IIC_RETRY_NUM 2
#endif

#define GT9xx_TS_ADDR               (0x5D<<1)
#define gt9xx_READ_XY_REG           (0x814E)    /* 坐标寄存器       */
#define gt9xx_CLEARBUF_REG          (0x814E)    /* 清除坐标寄存器   */
#define gt9xx_CONFIG_REG            (0x8047)    /* 配置参数寄存器   */
#define gt9xx_COMMAND_REG           (0x8040)    /* 实时命令         */
#define gt9xx_PRODUCT_ID_REG        (0x8140)    /* 产品ID           */
#define gt9xx_VENDOR_ID_REG         (0x814A)    /* 当前模组选项信息 */
#define gt9xx_CONFIG_VERSION_REG    (0x8047)    /* 配置文件版本号   */
#define gt9xx_CONFIG_CHECKSUM_REG   (0x80FF)    /* 配置文件校验码   */
#define gt9xx_FIRMWARE_VERSION_REG  (0x8140)    /* 固件版本号       */

#if 1
#define TPDEBUG     rt_kprintf
#else
#define TPDEBUG(...)
#endif

static struct touch_driver gt9xx_driver;
#define TP_INI_PIN                  (GET_PIN(2,21))   //D12
#define TP_RST_PIN                  (GET_PIN(3,26))   //A7


#if 1
/*定义触摸芯片的复位引脚*/
#define TOUCH_PAD_RST_GPIO 	      GPIO3
#define TOUCH_PAD_RST_GPIO_PIN 	  (26U)
#define TOUCH_PAD_RST_IOMUXC	    IOMUXC_GPIO_EMC_40_GPIO3_IO26

/*定义芯片的中断输出引脚*/
#define TOUCH_PAD_INT_GPIO 	      GPIO2
#define TOUCH_PAD_INT_GPIO_PIN 	  (21U)
#define TOUCH_PAD_INT_IOMUXC	    IOMUXC_GPIO_B1_05_GPIO2_IO21

#define GTP_RST_INT_PAD_CONFIG_DATA     (SRE_0_SLOW_SLEW_RATE| \
																				DSE_6_R0_6| \
																				SPEED_1_MEDIUM_100MHz| \
																				ODE_0_OPEN_DRAIN_DISABLED| \
																				PKE_1_PULL_KEEPER_ENABLED| \
																				PUE_0_KEEPER_SELECTED| \
																				PUS_2_100K_OHM_PULL_UP| \
																				HYS_0_HYSTERESIS_DISABLED)   
    /* 配置说明 : */
    /* 转换速率: 转换速率慢
        驱动强度: R0/6 
        带宽配置 : medium(100MHz)
        开漏配置: 关闭 
        拉/保持器配置: 使能
        拉/保持器选择: 保持器
        上拉/下拉选择: 100K欧姆上拉(选择了保持器此配置无效)
        滞回器配置: 禁止 */ 
#endif 



void gt9xx_isr_enable(rt_bool_t enable)
{
    if(enable == RT_TRUE)
    {
        rt_pin_irq_enable(TP_INI_PIN, PIN_IRQ_ENABLE);
    }
    else
    {
        rt_pin_irq_enable(TP_INI_PIN, PIN_IRQ_DISABLE);
    }
}

//static void gt9xx_soft_reset(struct rt_i2c_bus_device *i2c_bus)
//{
//    rt_uint8_t buf[3];
//    buf[0] = (rt_uint8_t)((gt9xx_COMMAND_REG >> 8) & 0xFF);
//    buf[1] = (rt_uint8_t)(gt9xx_COMMAND_REG & 0xFF);
//    buf[2] = 0x02;
//    if(rt_touch_write(GT9xx_TS_ADDR, buf, 3)!=0)
//		{
//				rt_kprintf("soft reset failed!\n");
//		}
//}


static void gt9xx_touch_isr(void *parameter)
{
	 
    
    gt9xx_isr_enable(RT_FALSE);
		rt_sem_release(gt9xx_driver.isr_sem);
   
}



static void gt9xx_hw_reset(rt_uint8_t address)
{	
    if(address == GT9xx_TS_ADDR)
    {
			    rt_kprintf("gt9xx hw reset\n");
    		  //* RST和INT引脚 */
			    rt_pin_mode(TP_INI_PIN,PIN_MODE_OUTPUT);
			    rt_pin_mode(TP_RST_PIN,PIN_MODE_OUTPUT);
					/*把gt911的设备地址被配置为0x14：
					1.RST、INT低电平
					2.至少延时100us
					3.RST切换为高电平
					4.至少延时5ms
					5.INT切换为浮空输入*/
					/*复位为低电平，为初始化做准备*/
					rt_pin_write(TP_RST_PIN,PIN_LOW);
					rt_pin_write(TP_INI_PIN,PIN_LOW);
					CPU_TS_Tmr_Delay_US(500);
					/*拉高一段时间，进行初始化*/
					rt_pin_write(TP_RST_PIN,PIN_HIGH);
					CPU_TS_Tmr_Delay_MS(10);
					//INT配置成中断输入
					rt_pin_mode(TP_INI_PIN,PIN_MODE_INPUT);
					CPU_TS_Tmr_Delay_MS(500);
    }
}

static void gt9xx_init(struct rt_i2c_bus_device *i2c_bus)
{
    rt_uint8_t buf = 0;
    rt_uint8_t cmd[2];
	  rt_uint8_t buff[8] = {0};
    rt_kprintf("gt9xx_init\n");
	  rt_pin_irq_enable(TP_INI_PIN, PIN_IRQ_DISABLE);
    gt9xx_driver.isr_sem = rt_sem_create("gt9xx",0, RT_IPC_FLAG_FIFO);
    RT_ASSERT(gt9xx_driver.isr_sem);

    cmd[0] = (rt_uint8_t)((gt9xx_CONFIG_VERSION_REG >> 8) & 0xFF);
    cmd[1] = (rt_uint8_t)(gt9xx_CONFIG_VERSION_REG & 0xFF);
    rt_touch_read(GT9xx_TS_ADDR, &cmd, 2, &buf, 1);
    rt_kprintf("[TP] GT9xx Config version: 0x%02X\n", buf);
    
    cmd[0] = (rt_uint8_t)((gt9xx_VENDOR_ID_REG >> 8) & 0xFF);
    cmd[1] = (rt_uint8_t)(gt9xx_VENDOR_ID_REG & 0xFF);
    rt_touch_read(GT9xx_TS_ADDR, &cmd, 2, &buf, 1);
    rt_kprintf("[TP] GT9xx Sensor id: 0x%X\n", buf);
	
	  buff[0] = ((gt9xx_CLEARBUF_REG >> 8) & 0xFF);
		buff[1] = (gt9xx_CLEARBUF_REG & 0xFF);
		buff[2] = 0x00;
		rt_touch_write(GT9xx_TS_ADDR, buff, 3); 
		
    rt_pin_mode(TP_INI_PIN,PIN_MODE_INPUT_PULLUP);
    rt_pin_attach_irq(TP_INI_PIN, PIN_IRQ_MODE_FALLING, gt9xx_touch_isr, &gt9xx_driver);
    rt_pin_irq_enable(TP_INI_PIN, PIN_IRQ_ENABLE);
}

static void gt9xx_deinit(void)
{
    rt_sem_delete(gt9xx_driver.isr_sem);
}

// 优化读取函数，减少中断上下文中的操作
static rt_err_t gt9xx_read_point(touch_message_t msg)
{
    rt_uint8_t cmd[2];
    rt_uint8_t buf[8] = {0};
    rt_uint8_t touch_status;
    
    if(gt9xx_driver.isr_sem && 
       (rt_sem_take(gt9xx_driver.isr_sem, RT_WAITING_FOREVER) == RT_EOK))
    {
        // 短暂延时确保数据稳定
        CPU_TS_Tmr_Delay_US(200);
        
        cmd[0] = (rt_uint8_t)((gt9xx_READ_XY_REG >> 8) & 0xFF);
        cmd[1] = (rt_uint8_t)(gt9xx_READ_XY_REG & 0xFF);
        
        if(rt_touch_read(GT9xx_TS_ADDR, cmd, 2, buf, 8) == RT_EOK)
        {
            touch_status = buf[0] & 0x01;
            
            if(touch_status)  // 有触摸事件
            {
                msg->x = (((rt_uint16_t)buf[3] << 8) | buf[2]);    
                msg->y = (((rt_uint16_t)buf[5] << 8) | buf[4]);
//                rt_kprintf("TP data : x=%d, y=%d\n", msg->x, msg->y);
                // 数据校验[2](@ref)
                if(msg->x > 480 || msg->y > 480)  // 根据实际屏幕分辨率调整
                {
                    rt_kprintf("TP data error: x=%d, y=%d\n", msg->x, msg->y);
                    // 清除错误数据
                    msg->x = 0;
                    msg->y = 0;
                }
            }
            
            // 清除缓冲区
            buf[0] = ((gt9xx_CLEARBUF_REG >> 8) & 0xFF);
            buf[1] = (gt9xx_CLEARBUF_REG & 0xFF);
            buf[2] = 0x00;
            rt_touch_write(GT9xx_TS_ADDR, buf, 3);
        }
        
        // 重新使能中断
        rt_pin_irq_enable(TP_INI_PIN, PIN_IRQ_ENABLE);
        return RT_EOK;
    }
    return RT_ERROR;
}

#if 0
static rt_err_t gt9xx_read_point(touch_message_t msg)
{
    rt_uint8_t cmd[2];
    rt_uint8_t buf[8] = {0};
    static rt_uint8_t s_tp_down = 0;
		if(gt9xx_driver.isr_sem && (rt_sem_take(gt9xx_driver.isr_sem,RT_WAITING_FOREVER)==RT_EOK))
		{
			    gt9xx_isr_enable(PIN_IRQ_DISABLE);
			    CPU_TS_Tmr_Delay_US(1000);
			    //rt_thread_mdelay(1);
		      cmd[0] = (rt_uint8_t)((gt9xx_READ_XY_REG >> 8) & 0xFF);
					cmd[1] = (rt_uint8_t)(gt9xx_READ_XY_REG & 0xFF);
					if(rt_touch_read(GT9xx_TS_ADDR,cmd, 2, buf,8)!=0) return RT_ERROR;
					if((buf[0] & 0x01) == 0)
					{
							;
					}
					else
					{
							msg->x =  (((rt_uint16_t)buf[3] << 8) | buf[2]);    
							msg->y =  (((rt_uint16_t)buf[5] << 8) | buf[4]);   
					}
					buf[0] = ((gt9xx_CLEARBUF_REG >> 8) & 0xFF);
					buf[1] = (gt9xx_CLEARBUF_REG & 0xFF);
					buf[2] = 0x00;
					rt_touch_write(GT9xx_TS_ADDR, buf, 3);
					gt9xx_isr_enable(RT_TRUE);
					return RT_EOK;
		}
    else
		{
					return RT_ERROR;
		}
}

#endif




static rt_bool_t gt9xx_probe(struct rt_i2c_bus_device *i2c_bus)
{
    rt_uint8_t cmd[2];
    rt_uint8_t buffer[5] = {0};
		gt9xx_hw_reset(GT9xx_TS_ADDR);
    cmd[0] = (rt_uint8_t)((gt9xx_PRODUCT_ID_REG >> 8) & 0xFF);
    cmd[1] = (rt_uint8_t)(gt9xx_PRODUCT_ID_REG & 0xFF);
		rt_kprintf("touch read gt9xx_PRODUCT_ID_REG\n");
    if (rt_touch_read(GT9xx_TS_ADDR, &cmd, 2, buffer, 3) != 0)
		{
					rt_kprintf("touch read error\n");
			    return RT_FALSE;
		}
    buffer[4] = '\0';
    rt_kprintf("[TP]:%#X %#X %#X \n", buffer[0], buffer[1], buffer[2]);

    if(!rt_strcmp((const char*)buffer, "911"))
    {
        rt_kprintf("[TP] Found chip gt911\r\n");
        return RT_TRUE;
    }
    else if(!rt_strcmp((const char*)buffer, "9147"))
    {
        rt_kprintf("[TP] Found chip gt9147\r\n");
        return RT_TRUE;
    }
    else if(!rt_strcmp((const char*)buffer, "9157"))
    {
        rt_kprintf("[TP] Found chip gt9157\r\n");
        return RT_TRUE;
    }
		else if(!rt_strcmp((const char*)buffer, "917"))
    {
        rt_kprintf("[TP] Found chip gt917S\r\n");
        return RT_TRUE;
    }
    else
    {
        TPDEBUG("[TP] Uknow chip gt9xx device: [%s]\r\n", buffer);
    }
    return RT_FALSE;
}


struct touch_ops gt9xx_ops =
{
    .init       = gt9xx_init,
    .deinit     = gt9xx_deinit,
    .read_point = gt9xx_read_point,
};

static int gt9xx_driver_register(void)
{
    gt9xx_driver.probe     = gt9xx_probe;
    gt9xx_driver.ops       = &gt9xx_ops;
    gt9xx_driver.user_data = RT_NULL;
    rt_touch_drivers_register(&gt9xx_driver);
    return RT_EOK;
}
INIT_DEVICE_EXPORT(gt9xx_driver_register);
